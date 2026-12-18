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
        [Tooltip("Trajanje jedne sličice animacije (sekunde).")]
        public float frameTime = 0.06f;

        SpriteRenderer animRenderer;
        Sprite[] frames;
        float frameTimer;
        int frame;

        /// <summary>Animacija iz Aseprite-a (sličice se smenjuju u krug).</summary>
        public void SetAnimation(SpriteRenderer renderer, Sprite[] animFrames)
        {
            animRenderer = renderer;
            frames = animFrames;
            frame = Random.Range(0, animFrames.Length); // da sve muve ne mašu u isto vreme
            renderer.sprite = animFrames[frame];
        }

        Camera cam;
        FlySpawner spawner;
        Vector2 velocity;
        int direction = 1;      // 1 = leti nadesno, -1 = nalevo
        float speedMul = 1f;
        float seed;
        float lifeTime;
        bool enteredScreen;

        /// <summary>Jezik je krenuo ka muvi: ne nestaje sa ekrana dok je jezik ne dohvati.</summary>
        [HideInInspector] public bool targeted;
        /// <summary>Muva je na vrhu jezika: više ne leti sama, jezik je vuče.</summary>
        [HideInInspector] public bool caught;
        /// <summary>Zlatna muva: retka, brža i vredi više (vidi FlySpawner).</summary>
        [HideInInspector] public bool golden;
        [HideInInspector] public float speedBoost = 1f;

        // Tiho zujanje dok muva leti
        AudioSource buzz;
        float buzzVolume;

        public void Init(FlySpawner owner, Camera camera, int dir)
        {
            spawner = owner;
            cam = camera;
            direction = dir >= 0 ? 1 : -1;
            speedMul = Random.Range(0.85f, 1.3f) * speedBoost;
            seed = Random.Range(0f, 1000f);
            velocity = new Vector2(direction * crossSpeed * speedMul, 0f);
            transform.localScale = new Vector3(direction, 1f, 1f); // glava gleda u smeru leta

            if (owner != null && owner.BuzzClip != null)
            {
                buzz = gameObject.AddComponent<AudioSource>();
                buzz.clip = owner.BuzzClip;
                buzz.loop = true;
                buzz.playOnAwake = false;
                buzz.spatialBlend = 0f;
                buzz.volume = 0f;
                buzz.pitch = Random.Range(0.9f, 1.12f) * (golden ? 1.25f : 1f);  // svaka muva malo drugačije, zlatna tanje
                buzz.time = Random.Range(0f, owner.BuzzClip.length * 0.9f);      // ne kreću sve iz početka
                buzzVolume = owner.buzzVolume;
                buzz.Play();
            }
        }

        void Update()
        {
            if (cam == null) return;
            float dt = Time.deltaTime;
            lifeTime += dt;
            if (caught)
            {
                if (buzz != null && buzz.isPlaying) buzz.Stop(); // na jeziku više ne zuji
                Animate(dt);
                return;
            }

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

            Animate(dt);

            // Mahanje krilima (stara muva od krugova)
            float flap = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(Time.time * 60f + seed));
            if (wingLeft != null) wingLeft.localScale = new Vector3(0.22f, 0.14f * flap, 1f);
            if (wingRight != null) wingRight.localScale = new Vector3(0.22f, 0.14f * flap, 1f);

            // Zujanje: levo/desno prema mestu na ekranu, tiše kad je muva van ekrana
            if (buzz != null)
            {
                float side = (pos.x - center.x) / halfW;
                buzz.panStereo = Mathf.Clamp(side * 0.8f, -0.8f, 0.8f);
                buzz.volume = buzzVolume * Mathf.Clamp01(1.3f - Mathf.Abs(side));
            }

            // Nestane kad preleti na drugu stranu (ili ako je kamera otišla daleko)
            bool onScreen = Mathf.Abs(pos.x - center.x) < halfW && Mathf.Abs(dy) < halfH;
            if (onScreen) enteredScreen = true;
            bool passedOtherSide = (pos.x - center.x) * direction > halfW + 1f;
            bool lostOffscreen = enteredScreen && Mathf.Abs(dy) > halfH + 1f;
            if (!targeted && (passedOtherSide || lostOffscreen || lifeTime > 25f))
            {
                if (spawner != null) spawner.Remove(this);
                Destroy(gameObject);
            }
        }

        // Animacija (sličice iz Aseprite-a)
        void Animate(float dt)
        {
            if (animRenderer == null || frames == null || frames.Length == 0) return;
            frameTimer += dt;
            float ft = Mathf.Max(0.01f, frameTime);
            while (frameTimer >= ft)
            {
                frameTimer -= ft;
                frame = (frame + 1) % frames.Length;
                animRenderer.sprite = frames[frame];
            }
        }
    }
}
