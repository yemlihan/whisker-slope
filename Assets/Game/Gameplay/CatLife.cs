using UnityEngine;

namespace WhiskerSlope.Gameplay
{
    /// Procedural "life" for the static cat mesh: breathing, look-around and hops when idle,
    /// sway / wind lean / bumps while sliding. Animates the wrapper (origin = feet).
    public class CatLife : MonoBehaviour
    {
        Vector3 last;
        float speedSm;
        float t;
        float nextHop;
        float hopT = -1f;

        void OnEnable()
        {
            last = transform.position;
            nextHop = Time.time + 1.5f;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            t += dt;

            float v = (transform.position - last).magnitude / dt;
            last = transform.position;
            if (v > 60f) v = speedSm; // teleport / respawn
            speedSm = Mathf.Lerp(speedSm, v, 1f - Mathf.Exp(-6f * dt));
            float sp = Mathf.Clamp01(speedSm / 22f);
            float idle = 1f - sp;

            // idle hop every few seconds
            if (hopT < 0f && idle > 0.7f && Time.time > nextHop) { hopT = 0f; }
            float hopY = 0f, hopSq = 0f;
            if (hopT >= 0f)
            {
                hopT += dt / 0.75f;
                float u = Mathf.Clamp01(hopT);
                if (u < 0.2f) hopSq = -(u / 0.2f) * 0.12f;                 // crouch
                else if (u < 0.8f) { float a = (u - 0.2f) / 0.6f; hopY = Mathf.Sin(a * Mathf.PI) * 0.32f; hopSq = 0.08f * Mathf.Sin(a * Mathf.PI); }
                else hopSq = -Mathf.Sin((u - 0.8f) / 0.2f * Mathf.PI) * 0.09f; // landing squash
                if (hopT >= 1f) { hopT = -1f; nextHop = Time.time + Random.Range(2.5f, 5f); }
            }

            float breath = Mathf.Sin(t * 2.4f) * 0.015f * (0.4f + idle);
            float bob = Mathf.Abs(Mathf.Sin(t * 9f)) * 0.035f * sp;
            float roll = Mathf.Sin(t * (1.7f + sp * 3.2f)) * (2f + 6f * sp);
            float pitch = -7f * sp + Mathf.Sin(t * 11f) * 1.6f * sp;
            float yaw = Mathf.Sin(t * 0.75f) * 14f * idle;

            transform.localPosition = new Vector3(0f, hopY + bob, 0f);
            transform.localRotation = Quaternion.Euler(pitch, yaw, roll);
            float sy = 1f + breath + hopSq;
            float sxz = 1f - breath * 0.5f - hopSq * 0.5f;
            transform.localScale = new Vector3(sxz, sy, sxz);
        }
    }
}
