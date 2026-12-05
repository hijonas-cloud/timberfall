using UnityEngine;

namespace Timberfall
{
    // Turns the game clock into a sky: the sun swings across, dusk goes orange, night goes deep blue,
    // and the hooded lantern (if you own one) lights up around you after dark.
    public class DayNight : MonoBehaviour
    {
        public static DayNight I;
        Light sun, lantern;
        Color daySky = Shapes.Hex("#F4D6A6"), duskSky = Shapes.Hex("#E39A6B"), nightSky = Shapes.Hex("#3A5078");

        void Awake() { I = this; }

        // 0 at full night, 1 in full day
        public float Daylight
        {
            get
            {
                if (GameState.I == null) return 1f;
                float h = (GameState.I.clockMinutes / 60f) % 24f;
                return Mathf.Clamp01(Mathf.Min((h - 4.5f) / 1.5f, (21.5f - h) / 1.5f));
            }
        }
        public bool Night { get { return Daylight < 0.35f; } }
        // Night is a soft moonlit blue, never pitch dark: the game should stay readable and cozy.

        void Start() { sun = RenderSettings.sun; }

        void Update()
        {
            var gs = GameState.I;
            if (gs == null || sun == null) return;
            float h = (gs.clockMinutes / 60f) % 24f;
            float d = Daylight;
            float dusk = Mathf.Clamp01(1f - Mathf.Abs(d - 0.5f) * 2f);   // peaks at sunrise and sunset
            // sun angle: rises in the east at 6, overhead at 13, sets in the west at 20
            float a = Mathf.Lerp(-10f, 190f, Mathf.InverseLerp(5f, 21.5f, h));
            sun.transform.rotation = Quaternion.Euler(Mathf.Max(8f, Mathf.Sin(a * Mathf.Deg2Rad) * 60f), a - 90f, 0);
            sun.intensity = Mathf.Lerp(0.45f, 1.15f, d);
            sun.color = Color.Lerp(Shapes.Hex("#8FA8D8"), Color.Lerp(Shapes.Hex("#FFD39A"), Shapes.Hex("#FF9A5A"), dusk * 0.7f), d);
            var sky = Color.Lerp(Color.Lerp(nightSky, duskSky, dusk), daySky, d * (1f - dusk * 0.6f));
            RenderSettings.fogColor = sky;
            RenderSettings.ambientSkyColor = Color.Lerp(Shapes.Hex("#8FA6D0") * 0.75f, Shapes.Hex("#FBE7B5") * 0.85f, d);
            RenderSettings.ambientEquatorColor = Color.Lerp(Shapes.Hex("#6E82A8") * 0.65f, Shapes.Hex("#E8D3A8") * 0.7f, d);
            RenderSettings.ambientGroundColor = Color.Lerp(Shapes.Hex("#4A5A6E") * 0.6f, Shapes.Hex("#6E8F5E") * 0.6f, d);
            var p = Player.I;
            if (p != null && p.cam != null) p.cam.backgroundColor = sky;
            // the lantern
            if (p != null && gs.Has("lantern"))
            {
                if (lantern == null)
                {
                    var g = new GameObject("Hooded lantern");
                    g.transform.SetParent(p.transform, false);
                    g.transform.localPosition = new Vector3(0.45f, 1.3f, 0.3f);
                    Shapes.Box(g.transform, new Vector3(0.18f, 0.24f, 0.18f), Shapes.Glow("#F7C66B", 2f), Vector3.zero);
                    Shapes.Box(g.transform, new Vector3(0.24f, 0.06f, 0.24f), Shapes.Mat("#2E3236", 0.5f, 0.3f), new Vector3(0, 0.15f, 0));
                    lantern = g.AddComponent<Light>();
                    lantern.type = LightType.Point;
                    lantern.color = Shapes.Hex("#FFC77A");
                    lantern.range = 16f;
                    lantern.shadows = LightShadows.None;
                }
                // on your belt it glows softly; held up (tool 6) it lights much further
                bool up = p.LanternHeld;
                lantern.range = up ? 26f : 13f;
                lantern.intensity = Mathf.Lerp(up ? 3f : 1.8f, 0f, d * 1.4f);
                lantern.transform.localPosition = up ? new Vector3(0.5f, 2.2f, 0.6f) : new Vector3(0.45f, 1.3f, 0.3f);
                foreach (var r in lantern.GetComponentsInChildren<MeshRenderer>()) r.enabled = !up;
                lantern.enabled = lantern.intensity > 0.05f;
            }
        }

        public string Clock
        {
            get
            {
                var gs = GameState.I;
                int total = Mathf.FloorToInt(gs.clockMinutes);
                int day = total / (24 * 60) + 1;
                int mins = total % (24 * 60);
                int hh = mins / 60, mm = mins % 60;
                return "Autumn · Day " + day + " · " + ((hh + 11) % 12 + 1) + ":" + mm.ToString("00") + (hh < 12 ? " AM" : " PM") + (Night ? " · night" : "");
            }
        }
    }
}
