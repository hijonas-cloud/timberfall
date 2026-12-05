using UnityEngine;

namespace Timberfall
{
    public class Bobber : MonoBehaviour
    {
        Vector3 p0; float seed;
        void Start() { p0 = transform.localPosition; seed = Random.Range(0f, 6f); }
        void Update() { transform.localPosition = p0 + Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * 2f + seed)) * 0.08f; }
    }
}
