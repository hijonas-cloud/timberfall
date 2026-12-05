using UnityEngine;

namespace Timberfall
{
    // Points downwind and stiffens during a gust, so you can read the wind before it hits.
    public class Windsock : MonoBehaviour
    {
        void Update()
        {
            var w = Wind.I;
            if (w == null) return;
            float k = w.Gusting ? w.Strength : w.warn > 0 ? 0.3f : 0.05f;
            var d = w.dir;
            var target = Quaternion.LookRotation(d) * Quaternion.Euler(Mathf.Lerp(60f, 0f, k) + Mathf.Sin(Time.time * 7f) * 6f * k, 0, 0);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, Time.deltaTime * 3f);
        }
    }
}
