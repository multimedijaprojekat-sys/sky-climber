using UnityEngine;

namespace SkyClimber
{
    /// <summary>
    /// Muva: preleti preko ekrana s leve strane na desnu (ili obrnuto) uz talasasto kretanje
    /// i nestane na drugoj strani. Desni klik na nju = nestane i dobija se +5 (vidi FlySpawner).
    /// </summary>
    public class Fly : MonoBehaviour
    {
        [Tooltip("Brzina preletanja preko ekrana.")]
        public float crossSpeed = 3.5f;
        [Tooltip("Koliko muva vijuga gore-dole.")]
        public float wobbleAmplitude = 1.5f;
        public float wobbleFrequency = 1.3f;
        public Transform wingLeft, wingRight;

        Camera cam;
        FlySpawner spawner;
        Vector2 velocity;
        int direction = 1;      // 1 = leti nadesno, -1 = nalevo
        float speedMul = 1f;
        float seed;
        float lifeTime;
        bool enteredScreen;

        public void Init(FlySpawner owner, Camera camera, int dir)
        {
            spawner = owner;
            cam = camera;
            direction = dir >= 0 ? 1 : -1;
            speedMul = Random.Range(0.85f, 1.3f);
            seed = Random.Range(0f, 1000f);
            velocity = new Vector2(direction * crossSpeed * speedMul, 0f);
            transform.localScale = new Vector3(direction, 1f, 1f); // glava gleda u smeru leta
        }

        void Update()
        {
            if (cam == null) return;
            float dt = Time.deltaTime;
            lifeTime += dt;

            Vector2 pos = transform.position;
            Vector2 center = cam.transform.position;
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;

            // Stalno napred (preko ekrana) + talasanje gore-dole + malo nasumičnog trzanja
            float t = Time.time;
            Vector2 desired = new Vector2(
                direction * crossSpeed * speedMul,
                Mathf.Cos((t * wobbleFrequency + seed) * Mathf.PI * 2f) * wobbleAmplitude * Mathf.PI * wobbleFrequency
                + (Mathf.PerlinNoise(t * 2f, seed) - 0.5f) * 3f);

            // Ostaje u visini ekrana, prelazi ga horizontalno
            float dy = pos.y - center.y;
            if (Mathf.Abs(dy) > halfH - 1f) desired.y -= Mathf.Sign(dy) * 4f;

            velocity = Vector2.Lerp(velocity, desired, 1f - Mathf.Exp(-6f * dt));
            transform.position = pos + velocity * dt;

            // Mahanje krilima
            float flap = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(Time.time * 60f + seed));
            if (wingLeft != null) wingLeft.localScale = new Vector3(0.22f, 0.14f * flap, 1f);
            if (wingRight != null) wingRight.localScale = new Vector3(0.22f, 0.14f * flap, 1f);

            // Nestane kad preleti na drugu stranu (ili ako je kamera otišla daleko)
            bool onScreen = Mathf.Abs(pos.x - center.x) < halfW && Mathf.Abs(dy) < halfH;
            if (onScreen) enteredScreen = true;
            bool passedOtherSide = (pos.x - center.x) * direction > halfW + 1f;
            bool lostOffscreen = enteredScreen && Mathf.Abs(dy) > halfH + 1f;
            if (passedOtherSide || lostOffscreen || lifeTime > 25f)
            {
                if (spawner != null) spawner.Remove(this);
                Destroy(gameObject);
            }
        }
    }
}
