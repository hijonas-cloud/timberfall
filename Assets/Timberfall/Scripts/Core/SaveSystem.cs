using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Timberfall
{
    // Saves your progress, machines, vehicles and every loose piece of wood to a JSON file.
    // Nothing you own is lost between sessions (logs too, not just planks).
    public static class SaveSystem
    {
        public const int Version = 3;   // 3: v0.17's longer rank ladder
        public static string FilePath { get { return Path.Combine(Application.persistentDataPath, "timberfall-save.json"); } }
        public static bool HasSave { get { return File.Exists(FilePath); } }

        [Serializable] public class SegData { public int parent; public float L, W, bonus; public int kind, odd, trait; public bool branch; public Vector3 lp; public Quaternion lr; }
        [Serializable] public class PieceData { public int netId; public bool plank, good; public int recipe; public int kind; public float plankValue, plankBonus, scale = 1f; public Vector3 pos; public Quaternion rot; public List<SegData> segs = new List<SegData>(); }
        [Serializable] public class MachineData { public int netId; public int kind, tier, recipe, loadKind; public float loadBonus; public List<float> loaded = new List<float>(); public Vector3 pos; public float yaw; }
        [Serializable] public class TreeData { public int kind; public float grow; public Vector3 pos; }
        [Serializable] public class VehicleData { public int netId; public bool wagon, trailer, hitched; public int ride, towRide; public Vector3 pos; public Quaternion rot; }

        [Serializable]
        public class Data
        {
            public int version = Version;
            public int coins, rep, orderIndex, orderCount, axeTier;
            public bool strapTool;
            public float clock;
            public float dull;   // axe wear (v0.23); 0 in older saves, which means a sharp axe
            public Vector3 playerPos; public float playerYaw;
            public List<MachineData> machines = new List<MachineData>();
            public List<VehicleData> vehicles = new List<VehicleData>();
            public List<PieceData> pieces = new List<PieceData>();
            public List<Vector3> stumps = new List<Vector3>();
            public List<TreeData> planted = new List<TreeData>();
            public List<MachineData> windbreaks = new List<MachineData>();
            public List<MachineData> conveyors = new List<MachineData>();
            public List<MachineData> mats = new List<MachineData>();
            public List<int> seeds = new List<int>();
            public List<Commission> commissions = new List<Commission>();
            public List<string> flags = new List<string>();
            public List<int> book = new List<int>();
            public List<int> tally = new List<int>();   // v0.20: the goals ledger's lifetime counts
            public string pin = "";
            public int job = -1, jobCount;
            public string savedAt;
        }

        public static Data Capture()
        {
            var gs = GameState.I;
            var d = new Data
            {
                coins = gs.coins, rep = gs.rep, orderIndex = gs.orderIndex, orderCount = gs.orderCount, axeTier = gs.axeTier,
                strapTool = gs.strapTool, clock = gs.clockMinutes, dull = gs.dull, savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                flags = new List<string>(gs.flags),
                book = new List<int>(gs.book),
                tally = new List<int>(gs.tally), pin = gs.ledgerPin,
                job = Deliveries.I != null ? Deliveries.I.current : -1,
                jobCount = Deliveries.I != null ? Deliveries.I.count : 0,
                seeds = new List<int>(gs.seeds),
                commissions = new List<Commission>(gs.commissions),
            };
            if (Player.I != null)
            {
                d.playerPos = Player.I.transform.position; d.playerYaw = Player.I.Yaw;
                d.coins += Player.I.PlacePrice;   // a machine bought but not placed yet goes back to the shop
            }
            foreach (var m in new[] { gs.densifier, gs.mill, gs.workbench })
                if (m != null) d.machines.Add(new MachineData { netId = NetId.Of(m), kind = (int)m.kind, tier = m.tier, recipe = m.recipe, loadKind = (int)m.loadKind, loadBonus = m.loadBonus, loaded = new List<float>(m.loaded), pos = m.transform.position, yaw = m.transform.eulerAngles.y });
            foreach (var w in gs.windbreaks)
                if (w != null) d.windbreaks.Add(new MachineData { kind = (int)Machine.Kind.Windbreak, pos = w.transform.position, yaw = w.transform.eulerAngles.y });
            foreach (var v in gs.Vehicles)
                d.vehicles.Add(new VehicleData { netId = NetId.Of(v), wagon = v.isWagon, trailer = v.isTrailer, ride = (int)v.ride, hitched = v.towedBy != null, towRide = v.towedBy != null ? (int)v.towedBy.ride : 0, pos = v.transform.position, rot = v.transform.rotation });
            foreach (var m in gs.mats)
                if (m != null) d.mats.Add(new MachineData { kind = (int)Machine.Kind.Mat, pos = m.transform.position, yaw = m.transform.eulerAngles.y });
            foreach (var c in gs.conveyors)
                if (c != null) d.conveyors.Add(new MachineData { kind = (int)Machine.Kind.Conveyor, pos = c.transform.position, yaw = c.transform.eulerAngles.y });
            foreach (var p in gs.pieces)
            {
                if (p == null || p.busy) continue;
                d.pieces.Add(Pack(p, p.transform.position, p.transform.rotation));
            }
            // wood still inside a machine is saved as if it had just come out of the chute, unprocessed
            foreach (var m in new[] { gs.densifier, gs.mill })
            {
                if (m == null) continue;
                int n = 0;
                foreach (var p in m.Waiting) d.pieces.Add(Pack(p, m.OutPoint + Vector3.up * (0.4f + 0.9f * n++), m.transform.rotation));
            }
            foreach (var t in UnityEngine.Object.FindObjectsByType<TreeRoot>(FindObjectsSortMode.None))
            {
                if (t.planted) { if (!t.felled) d.planted.Add(new TreeData { kind = (int)t.kind, grow = t.grow, pos = t.transform.position }); else d.planted.Add(new TreeData { kind = (int)t.kind, grow = 0.15f, pos = t.transform.position }); }
                else if (t.felled || !t.Grown) d.stumps.Add(t.transform.position);
            }
            return d;
        }

        static PieceData Pack(WoodPiece p, Vector3 pos, Quaternion rot)
        {
            var pd = new PieceData { netId = NetId.Of(p), plank = p.plank, good = p.good, recipe = p.recipe, kind = (int)p.plankKind, plankValue = p.plankValue, plankBonus = p.plankBonus, pos = pos, rot = rot, scale = p.transform.lossyScale.x };
            if (!p.plank && !p.good)
            {
                // includeInactive: a log waiting inside a machine is switched off
                var segs = new List<WoodSegment>(p.GetComponentsInChildren<WoodSegment>(true));
                foreach (var s in segs)
                {
                    var parentSeg = s.transform.parent != null ? s.transform.parent.GetComponent<WoodSegment>() : null;
                    pd.segs.Add(new SegData { parent = parentSeg != null ? segs.IndexOf(parentSeg) : -1, L = s.L, W = s.W, bonus = s.bonus, kind = (int)s.kind, odd = s.odd, trait = s.trait, branch = s.branch, lp = s.transform.localPosition, lr = s.transform.localRotation });
                }
            }
            return pd;
        }

        public static void Save()
        {
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(Capture(), true));
                GameState.I.Toast("Game saved");
            }
            catch (Exception e) { Debug.LogWarning("Timberfall: save failed: " + e.Message); }
        }

        public static void Delete() { if (HasSave) File.Delete(FilePath); }

        public static bool Load()
        {
            if (!HasSave) return false;
            Data d;
            try { d = JsonUtility.FromJson<Data>(File.ReadAllText(FilePath)); }
            catch (Exception e) { Debug.LogWarning("Timberfall: could not read save: " + e.Message); return false; }
            if (d == null) return false;
            Apply(d);
            return true;
        }

        static void Apply(Data d)
        {
            var gs = GameState.I;
            gs.coins = d.coins; gs.rep = d.rep; gs.orderIndex = d.orderIndex; gs.orderCount = d.orderCount;
            // saves from before v0.17 counted rep on the old, shorter ladder (100 and 300): scale it so you keep your rank
            if (d.version < 3) gs.rep = Mathf.RoundToInt(d.rep * 1.5f);
            gs.axeTier = d.axeTier; gs.strapTool = d.strapTool; gs.clockMinutes = d.clock; gs.dull = Mathf.Clamp01(d.dull);
            gs.flags.Clear(); if (d.flags != null) gs.flags.AddRange(d.flags);
            gs.book = new int[Oddities.BookSize];
            if (d.book != null) for (int i = 0; i < d.book.Count && i < gs.book.Length; i++) gs.book[i] = d.book[i];
            gs.tally = new int[Ledger.TallySize];
            if (d.tally != null) for (int i = 0; i < d.tally.Count && i < gs.tally.Length; i++) gs.tally[i] = Mathf.Max(0, d.tally[i]);
            gs.ledgerPin = d.pin ?? "";
            if (Deliveries.I != null && d.job >= 0 && d.job < Deliveries.I.jobs.Length) { Deliveries.I.current = d.job; Deliveries.I.count = d.jobCount; }
            gs.SyncRank();

            foreach (var p in new List<WoodPiece>(gs.pieces)) if (p != null) UnityEngine.Object.Destroy(p.gameObject);
            gs.pieces.Clear();

            if (d.seeds != null) for (int i = 0; i < Mathf.Min(gs.seeds.Length, d.seeds.Count); i++) gs.seeds[i] = d.seeds[i];
            gs.commissions.Clear();
            if (d.commissions != null) foreach (var c in d.commissions) if (c != null && c.recipe >= 0 && c.recipe < Crafting.Recipes.Length) gs.commissions.Add(c);
            gs.FillCommissions();

            if (d.windbreaks != null) foreach (var w in d.windbreaks) Windbreak.Create(w.pos, w.yaw);
            foreach (var m in d.machines)
            {
                var mc = Machine.Create((Machine.Kind)m.kind, m.tier, m.pos, m.yaw);
                if (m.netId > 0) NetId.Assign(mc.gameObject, m.netId);
                if (mc.kind == Machine.Kind.Workbench) mc.LoadBench(m.recipe, m.loadKind, m.loadBonus, m.loaded);
            }
            if (gs.truck != null) gs.truck.engine.SetBroken(!gs.Has("clementine"));
            foreach (var v in d.vehicles)
            {
                var r = (Vehicle.Ride)v.ride;
                if (v.wagon || r == Vehicle.Ride.Wagon)
                {
                    if (gs.wagon == null) gs.wagon = Vehicle.Create(true, v.pos, 0);
                    gs.wagon.Place(v.pos, v.rot);
                }
                else if (v.trailer || r == Vehicle.Ride.Trailer) { }   // placed below, once whatever tows it exists
                else if (r == Vehicle.Ride.Pickup) { if (gs.truck != null) gs.truck.Place(v.pos, v.rot); }
                else if (r == Vehicle.Ride.Flatbed)
                {
                    if (gs.flatbed == null) gs.flatbed = Engine.Create(Engine.Model.Flatbed, v.pos, 0);
                    gs.flatbed.Place(v.pos, v.rot);
                }
                else if (r == Vehicle.Ride.Tractor)
                {
                    if (gs.tractor == null) gs.tractor = Engine.Create(Engine.Model.Tractor, v.pos, 0);
                    gs.tractor.Place(v.pos, v.rot);
                }
                else if (gs.cart != null) gs.cart.Place(v.pos, v.rot);
            }
            foreach (var v in d.vehicles)
            {
                if (!(v.trailer || (Vehicle.Ride)v.ride == Vehicle.Ride.Trailer)) continue;
                if (gs.trailer == null) gs.trailer = Vehicle.Create(false, v.pos, 0, true);
                gs.trailer.Place(v.pos, v.rot);
                if (!v.hitched) continue;
                var tr = (Vehicle.Ride)v.towRide;
                var tow = tr == Vehicle.Ride.Pickup ? gs.truck : tr == Vehicle.Ride.Flatbed ? gs.flatbed : tr == Vehicle.Ride.Tractor ? gs.tractor : gs.wagon;
                if (tow != null) gs.trailer.Hitch(tow);
            }
            if (d.conveyors != null) foreach (var c in d.conveyors) Conveyor.PlaceSection(c.pos, c.yaw);
            if (d.mats != null) foreach (var m in d.mats) PlankMat.Create(m.pos, m.yaw);
            if (Player.I != null) Player.I.RefreshOutfit();

            foreach (var pd in d.pieces)
            {
                int before = gs.pieces.Count;
                MakePiece(pd);
                if (pd.netId > 0 && gs.pieces.Count > before) NetId.Assign(gs.pieces[gs.pieces.Count - 1].gameObject, pd.netId);
            }

            var trees = UnityEngine.Object.FindObjectsByType<TreeRoot>(FindObjectsSortMode.None);
            foreach (var s in d.stumps)
                foreach (var t in trees)
                    if (t != null && Vector3.Distance(t.transform.position, s) < 0.5f) { t.ReplaceWithSapling(0.3f); break; }

            if (d.planted != null)
                foreach (var pt in d.planted) TreeRoot.Plant(null, pt.pos, (WoodKind)pt.kind, Mathf.Clamp(pt.grow, 0.12f, 1f), true);

            if (Player.I != null && d.playerPos != Vector3.zero) Player.I.SetPose(d.playerPos + Vector3.up * 0.2f, d.playerYaw);
        }

        static void MakePiece(PieceData pd)
        {
            if (pd.good)
            {
                var gd = Crafting.MakeGood(pd.pos, pd.rot, Mathf.Clamp(pd.recipe, 0, Crafting.Recipes.Length - 1), (WoodKind)pd.kind, pd.plankValue, pd.plankBonus);
                gd.transform.localScale = Vector3.one * pd.scale;
                return;
            }
            if (pd.plank)
            {
                var pk = WoodPiece.MakePlanks(pd.pos, pd.rot, (WoodKind)pd.kind, pd.plankValue, pd.plankBonus);
                pk.transform.localScale = Vector3.one * pd.scale;
                return;
            }
            if (pd.segs == null || pd.segs.Count == 0) return;
            var made = new List<WoodSegment>();
            foreach (var s in pd.segs)
            {
                Transform parent = s.parent >= 0 && s.parent < made.Count ? made[s.parent].transform : null;
                var seg = parent == null
                    ? WoodSegment.Create(null, pd.pos, pd.rot, s.L, s.W, (WoodKind)s.kind, s.branch, s.bonus)
                    : WoodSegment.Create(parent, s.lp, s.lr, s.L, s.W, (WoodKind)s.kind, s.branch, s.bonus);
                if (parent == null) seg.transform.localScale = Vector3.one * pd.scale;
                if (s.odd != 0) { seg.odd = s.odd; seg.Build(); }
                seg.trait = s.trait;
                made.Add(seg);
            }
            made[0].gameObject.AddComponent<WoodPiece>().Init();
        }
    }

    // Player options, kept between sessions.
    public static class Settings
    {
        public static float Sensitivity { get { return PlayerPrefs.GetFloat("tf_sens", 1f); } set { PlayerPrefs.SetFloat("tf_sens", value); } }
        public static float Fov { get { return PlayerPrefs.GetFloat("tf_fov", 70f); } set { PlayerPrefs.SetFloat("tf_fov", value); } }
        public static float Volume { get { return PlayerPrefs.GetFloat("tf_vol", 0.8f); } set { PlayerPrefs.SetFloat("tf_vol", value); AudioListener.volume = value; } }
        public static bool InvertY { get { return PlayerPrefs.GetInt("tf_inv", 0) == 1; } set { PlayerPrefs.SetInt("tf_inv", value ? 1 : 0); } }
    }
}
