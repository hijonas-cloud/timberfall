using UnityEngine;

namespace Timberfall
{
    // Put this on one empty GameObject in a scene (the Timberfall menu does it for you)
    // and press Play: the whole demo valley is built from code.
    public class Bootstrap : MonoBehaviour
    {
        void Awake()
        {
            WorldBuilder.Build(transform);
        }
    }
}
