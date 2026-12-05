using UnityEngine;

namespace Timberfall
{
    public class GateArm : MonoBehaviour
    {
        void Update()
        {
            var gs = GameState.I;
            float want = gs != null && gs.Rank >= 1 ? -80f : 0f;
            var e = transform.localEulerAngles;
            float x = Mathf.DeltaAngle(0, e.x);
            transform.localEulerAngles = new Vector3(Mathf.Lerp(x, want, Time.deltaTime * 2f), e.y, e.z);
        }
    }
}
