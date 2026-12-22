using UnityEngine;

namespace WhiskerSlope.Gameplay
{
    /// Floating "energy" arrows above a ramp: bob up and down so the ramp is easy to spot.
    public class RampMarkerBob : MonoBehaviour
    {
        float phase;
        Vector3 basePos;
        bool have;

        void OnEnable() { have = false; }

        void Update()
        {
            if (!have) { basePos = transform.position; phase = basePos.z * 0.37f; have = true; }
            float s = Mathf.Sin(Time.time * 4f + phase);
            transform.position = basePos + new Vector3(0f, 0.25f * s, 0f);
        }
    }
}
