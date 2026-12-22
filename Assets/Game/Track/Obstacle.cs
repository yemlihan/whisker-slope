using UnityEngine;

namespace WhiskerSlope.Track
{
    public enum ObstacleKind { Decor, Solid, Low, High, Ramp, Coin, Boost }

    /// Pooled world object. Collision box is stored as a world-space AABB (min/max), set when placed.
    public class Obstacle : MonoBehaviour
    {
        public ObstacleKind kind;
        public string key;
        public bool collected;
        public Vector3 min;
        public Vector3 max;

        public bool IsCollider { get { return kind != ObstacleKind.Decor; } }

        public void SetBox(Vector3 center, Vector3 half)
        {
            min = center - half;
            max = center + half;
        }

        public void Collect()
        {
            collected = true;
            gameObject.SetActive(false);
        }
    }
}
