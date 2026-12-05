using UnityEngine;

namespace Timberfall
{
    public class GateArm : MonoBehaviour
    {
        public bool bog;   // the Mirelight gate also needs a hooded lantern

        public static bool BogOpen { get { var gs = GameState.I; return gs != null && gs.Rank >= 2 && gs.Has("lantern"); } }

        void Update()
        {
            var gs = GameState.I;
            bool open = bog ? BogOpen : gs != null && gs.Rank >= 1;
            float want = open ? -80f : 0f;
            var e = transform.localEulerAngles;
            float x = Mathf.DeltaAngle(0, e.x);
            transform.localEulerAngles = new Vector3(Mathf.Lerp(x, want, Time.deltaTime * 2f), e.y, e.z);
        }
    }
}
