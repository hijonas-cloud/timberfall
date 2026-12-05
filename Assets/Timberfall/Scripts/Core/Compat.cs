using UnityEngine;

namespace Timberfall
{
    // Small wrappers so the scripts compile on Unity 6 (new physics names) and older editors.
    public static class Compat
    {
        public static Vector3 GetVel(Rigidbody r)
        {
#if UNITY_6000_0_OR_NEWER
            return r.linearVelocity;
#else
            return r.velocity;
#endif
        }

        public static void SetVel(Rigidbody r, Vector3 v)
        {
#if UNITY_6000_0_OR_NEWER
            r.linearVelocity = v;
#else
            r.velocity = v;
#endif
        }

        public static void SetDamping(Rigidbody r, float linear, float angular)
        {
#if UNITY_6000_0_OR_NEWER
            r.linearDamping = linear;
            r.angularDamping = angular;
#else
            r.drag = linear;
            r.angularDrag = angular;
#endif
        }

        // A slippery material for vehicle skids, so carts slide on the ground like they have wheels.
#if UNITY_6000_0_OR_NEWER
        static PhysicsMaterial skid;
        public static PhysicsMaterial Skid()
        {
            if (skid == null)
            {
                skid = new PhysicsMaterial("Skid");
                skid.dynamicFriction = 0f;
                skid.staticFriction = 0f;
                skid.frictionCombine = PhysicsMaterialCombine.Minimum;
            }
            return skid;
        }
#else
        static PhysicMaterial skid;
        public static PhysicMaterial Skid()
        {
            if (skid == null)
            {
                skid = new PhysicMaterial("Skid");
                skid.dynamicFriction = 0f;
                skid.staticFriction = 0f;
                skid.frictionCombine = PhysicMaterialCombine.Minimum;
            }
            return skid;
        }
#endif

        public static void SetLayerRecursive(GameObject g, int layer)
        {
            g.layer = layer;
            foreach (Transform c in g.transform) SetLayerRecursive(c.gameObject, layer);
        }
    }
}
