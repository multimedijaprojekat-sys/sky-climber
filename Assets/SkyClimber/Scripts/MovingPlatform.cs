using UnityEngine;

namespace SkyClimber
{
    /// <summary>
    /// Pomera objekat napred-nazad između početne tačke i (početna + offset).
    /// Koristi se za pokretne platforme i pokretne testere.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class MovingPlatform : MonoBehaviour
    {
        public Vector2 offset = new Vector2(4f, 0f);
        public float speed = 2f;
        public float pauseTime = 0.3f;
        [Range(0f, 1f)] public float phase;

        public Vector2 Velocity { get; private set; }

        Rigidbody2D rb;
        Vector2 start;
        float time;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            start = transform.position;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            time += dt;

            float duration = Mathf.Max(0.01f, offset.magnitude / Mathf.Max(0.01f, speed));
            float half = duration + pauseTime;
            float total = 2f * half;
            float t = (time + phase * total) % total;

            float p;
            if (t < duration) p = t / duration;
            else if (t < half) p = 1f;
            else if (t < half + duration) p = 1f - (t - half) / duration;
            else p = 0f;
            p = Mathf.SmoothStep(0f, 1f, p);

            Vector2 target = start + offset * p;
            Velocity = (target - rb.position) / dt;
            rb.MovePosition(target);
        }

        void OnDrawGizmos()
        {
            Vector3 a = Application.isPlaying ? (Vector3)start : transform.position;
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(a, a + (Vector3)offset);
        }
    }
}
