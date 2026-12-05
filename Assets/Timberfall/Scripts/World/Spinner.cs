using UnityEngine;

namespace Timberfall
{
    public class Spinner : MonoBehaviour
    {
        public Vector3 speed;
        void Update() { transform.Rotate(speed * Time.deltaTime, Space.Self); }
    }
}
