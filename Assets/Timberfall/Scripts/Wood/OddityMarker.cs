using System.Collections.Generic;
using UnityEngine;

namespace Timberfall
{
    // Sits on an oddity tree: notices when you come close enough to log it in the Woodbook, and gives
    // the tree a little life (gold sparkles, fireflies round the lantern willow, a blinking squirrel).
    public class OddityMarker : MonoBehaviour
    {
        TreeRoot tree;
        Oddities.Odd odd;
        float checkT, fxT;
        readonly List<Transform> flies = new List<Transform>();
        Transform eyes;

        public void Init(TreeRoot t, Oddities.Odd o)
        {
            tree = t; odd = o;
            checkT = Random.Range(0f, 0.5f);
            if (o.id == 5)
            {
                var glow = Shapes.Glow("#FFF6B0", 3f);
                for (int i = 0; i < 7; i++)
                {
                    var f = Shapes.Box(transform, Vector3.one * 0.09f, glow, Vector3.zero).transform;
                    f.name = "Firefly";
                    flies.Add(f);
                }
            }
            if (o.id == 4 && t.trunk != null) eyes = t.trunk.transform.Find("Squirrel hole");
        }

        void Update()
        {
            if (tree == null || odd == null) return;
            if (tree.felled)
            {
                foreach (var f in flies) if (f != null) Destroy(f.gameObject);
                flies.Clear();
                Destroy(this);
                return;
            }
            var gs = GameState.I;
            checkT -= Time.deltaTime;
            if (checkT <= 0 && gs != null && Player.I != null && tree.Grown && Hud.Started)
            {
                checkT = 0.5f;
                var d = Player.I.transform.position - transform.position; d.y = 0;
                if (d.magnitude < 11f) Oddities.Found(gs, odd);
            }
            float t = Time.time;
            // fireflies drift in slow loops round the crown
            for (int i = 0; i < flies.Count; i++)
            {
                float a = t * (0.4f + i * 0.07f) + i * 0.9f, r = 1.6f + Mathf.Sin(t * 0.7f + i) * 0.6f;
                flies[i].localPosition = new Vector3(Mathf.Cos(a) * r, 2.2f + i * 0.35f + Mathf.Sin(t * 1.3f + i * 2f) * 0.4f, Mathf.Sin(a) * r);
                flies[i].localScale = Vector3.one * (0.06f + 0.04f * Mathf.Abs(Mathf.Sin(t * 3f + i)));
            }
            // gold leaf sparkles
            if (odd.id == 2 || odd.id == 1)
            {
                fxT -= Time.deltaTime;
                if (fxT <= 0 && tree.trunk != null)
                {
                    fxT = odd.id == 2 ? 0.35f : 1.2f;
                    var top = tree.trunk.transform.TransformPoint(Random.Range(-1.4f, 1.4f), tree.trunk.L + Random.Range(-0.3f, 1.4f), Random.Range(-1.4f, 1.4f));
                    FX.Leaves(top, Shapes.Glow(odd.id == 2 ? "#FBD86A" : "#F4FAFF", 1.6f), 1, 0.2f);
                }
            }
            // the squirrel blinks now and then
            if (eyes != null)
            {
                bool shut = Mathf.Repeat(t + transform.position.x, 4f) < 0.15f;
                for (int i = 1; i < eyes.childCount; i++) eyes.GetChild(i).localScale = new Vector3(0.06f, shut ? 0.01f : 0.06f, 0.04f);
            }
        }
    }
}
