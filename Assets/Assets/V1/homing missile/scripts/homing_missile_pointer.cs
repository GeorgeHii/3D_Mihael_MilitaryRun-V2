using UnityEngine;

namespace HomingMissile
{
    // Keeps its forward toward the target position each physics tick.
    public class homing_missile_pointer : MonoBehaviour
    {
        public GameObject target;

        void FixedUpdate()
        {
            if (target == null) return;
            transform.LookAt(target.transform.position);
        }
    }
}
