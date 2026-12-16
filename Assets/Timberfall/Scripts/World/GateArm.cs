using UnityEngine;

namespace Timberfall
{
    public class GateArm : MonoBehaviour
    {
        public bool bog;   // the Mirelight gate also needs a hooded lantern
        public bool cinder;   // Cinder Pass opens at Rank 3 (v0.18)
        public int north;     // v0.21: 1 the Puffcap gap (Rank 1), 2 the Frostpine line (Rank 3)

        public static bool BogOpen { get { var gs = GameState.I; return gs != null && gs.Rank >= 2 && gs.Has("lantern"); } }

        void Update()
        {
            var gs = GameState.I;
            bool open = north == 1 ? Terra.PuffOpen : north == 2 ? Terra.FrostOpen : bog ? BogOpen : cinder ? Terra.CinderOpen : gs != null && gs.Rank >= 1;
            float want = open ? -80f : 0f;
            var e = transform.localEulerAngles;
            float x = Mathf.DeltaAngle(0, e.x);
            transform.localEulerAngles = new Vector3(Mathf.Lerp(x, want, Time.deltaTime * 2f), e.y, e.z);
        }
    }
}
