using System.Collections;
using UnityEngine;

namespace Timberfall
{
    // Marrow's processing machine at the end of the sell conveyor. It swallows each piece,
    // grades it, rings its bell and drops coins into the tray. The only place wood is sold.
    public class TallyMill : MonoBehaviour
    {
        Conveyor belt;
        Transform gear, bell, body;
        float bellT, busyT;

        public static TallyMill Build(Transform parent, Vector3 localPos, Conveyor belt, float beltWidth)
        {
            var root = new GameObject("Tally Mill").transform;
            root.SetParent(parent, false);
            root.localPosition = localPos;
            var m = root.gameObject.AddComponent<TallyMill>();
            m.belt = belt;
            m.body = new GameObject("Body").transform;
            m.body.SetParent(root, false);
            var b = m.body;
            var steel = Shapes.Mat("#2E3236", 0.5f, 0.35f);
            Shapes.Box(b, new Vector3(5.2f, 3.6f, 4.4f), Shapes.Mat("#B5503A"), new Vector3(0, 1.8f, 0), Vector3.zero, true);
            Shapes.Box(b, new Vector3(5.5f, 0.3f, 4.7f), Shapes.Mat("#5A3A24"), new Vector3(0, 3.65f, 0));
            Shapes.Box(b, new Vector3(beltWidth + 0.6f, 1.5f, 0.3f), Shapes.Mat("#2A1F18"), new Vector3(0, 1.35f, -2.2f));
            for (int i = 0; i < 6; i++) Shapes.Box(b, new Vector3(0.42f, 1.2f, 0.06f), Shapes.Mat("#3B3B3B"), new Vector3(-1.1f + i * 0.44f, 1.45f, -2.4f));
            Shapes.Box(b, new Vector3(beltWidth + 1f, 0.3f, 0.4f), steel, new Vector3(0, 2.25f, -2.3f));
            Shapes.Sign(b, "TALLY MILL", new Vector3(0, 2.95f, -2.3f), 0, 3.6f, 0.8f, "#F2C14E", "#3B2E24");
            Shapes.Box(b, new Vector3(0.7f, 1.6f, 0.7f), steel, new Vector3(1.6f, 4.5f, 1f));
            m.gear = new GameObject("Gear").transform; m.gear.SetParent(b, false); m.gear.localPosition = new Vector3(2.7f, 2f, 0);
            var gold = Shapes.Mat("#C9A13B", 0.5f, 0.4f);
            Shapes.Cyl(m.gear, 1f, 0.2f, gold, Vector3.zero, new Vector3(0, 0, 90));
            for (int k = 0; k < 8; k++)
            {
                float a = k / 8f * Mathf.PI * 2f;
                Shapes.Box(m.gear, new Vector3(0.24f, 0.3f, 0.3f), gold, new Vector3(0, Mathf.Cos(a) * 1.1f, Mathf.Sin(a) * 1.1f), new Vector3(-a * Mathf.Rad2Deg, 0, 0), false);
            }
            // coin chute and tray on the side
            var plate = Shapes.Mat("#B8BDC2", 0.5f, 0.4f);
            Shapes.Box(b, new Vector3(0.9f, 0.12f, 1.2f), plate, new Vector3(-2.95f, 1.45f, -1.2f), new Vector3(0, 0, 30), false);
            var wood = Shapes.Mat("#7A4E2D");
            Shapes.Box(b, new Vector3(1.6f, 0.3f, 1.6f), wood, new Vector3(-3.9f, 0.6f, -1.2f), Vector3.zero, true);
            Shapes.Box(b, new Vector3(1.6f, 0.5f, 0.1f), wood, new Vector3(-3.9f, 0.9f, -2f));
            Shapes.Box(b, new Vector3(1.6f, 0.5f, 0.1f), wood, new Vector3(-3.9f, 0.9f, -0.4f));
            Shapes.Box(b, new Vector3(0.12f, 0.8f, 0.12f), steel, new Vector3(-1.5f, 4.1f, -1.6f));
            m.bell = new GameObject("Bell").transform; m.bell.SetParent(b, false); m.bell.localPosition = new Vector3(-1.5f, 4.55f, -1.6f);
            Shapes.Box(m.bell, new Vector3(0.55f, 0.5f, 0.55f), Shapes.Mat("#E0A23B", 0.4f, 0.5f), new Vector3(0, -0.1f, 0), new Vector3(0, 45, 0), false);
            // intake trigger just in front of the mouth
            var intake = new GameObject("Intake");
            intake.transform.SetParent(root, false);
            var tc = intake.AddComponent<BoxCollider>();
            tc.isTrigger = true; tc.center = new Vector3(0, 1.3f, -2.75f); tc.size = new Vector3(beltWidth + 0.6f, 2.2f, 1.1f);
            intake.AddComponent<TallyIntake>().mill = m;
            return m;
        }

        public void Take(WoodPiece p)
        {
            if (p == null || p.busy || p.strappedTo != null) return;
            if (Player.I != null && Player.I.Held == p) Player.I.Drop();
            p.busy = true;
            StartCoroutine(Eat(p));
        }

        IEnumerator Eat(WoodPiece p)
        {
            p.rb.isKinematic = true;
            foreach (var c in p.GetComponentsInChildren<Collider>()) c.enabled = false;
            float t = 0;
            var s0 = p.transform.localScale;
            while (t < 0.7f)
            {
                t += Time.deltaTime;
                p.transform.position += belt.Dir * 1.8f * Time.deltaTime;
                p.transform.localScale = s0 * Mathf.Max(0.05f, 1f - t * 1.2f);
                yield return null;
            }
            GameState.I.Do(Cmd.Sell(p));
            int pay = GameState.I.lastPay;
            Destroy(p.gameObject);
            bellT = 1f; busyT = 0.6f;
            FX.Chips(transform.TransformPoint(0, 1.5f, -2.3f), Shapes.Mat("#E8C79A"), 8, 4f);
            int n = Mathf.Min(8, 2 + pay / 15);
            for (int k = 0; k < n; k++)
            {
                var from = body.TransformPoint(-3.1f, 1.7f, -1.2f);
                var vel = (body.TransformPoint(-3.9f, 0, -1.2f) - body.TransformPoint(-3.1f, 0, -1.2f)) * 1.5f + Vector3.up * 3f + Random.insideUnitSphere * 0.4f;
                FX.Coin(from, vel, body.TransformPoint(0, 0.8f, 0).y);
                Sfx.Play("coin");
                yield return new WaitForSeconds(0.09f);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            busyT = Mathf.Max(0, busyT - dt);
            bellT = Mathf.Max(0, bellT - dt);
            gear.Rotate((busyT > 0 ? 360f : 60f) * dt, 0, 0, Space.Self);
            bell.localEulerAngles = new Vector3(0, 0, Mathf.Sin(Time.time * 22f) * bellT * 28f);
            body.localPosition = busyT > 0 ? new Vector3(Mathf.Sin(Time.time * 50f) * 0.04f, 0, 0) : Vector3.zero;
            if (Random.value < dt * (busyT > 0 ? 8f : 1.2f)) FX.Puff(body.TransformPoint(1.6f, 5.4f, 1f), "#DCD6CC");
        }
    }

}
