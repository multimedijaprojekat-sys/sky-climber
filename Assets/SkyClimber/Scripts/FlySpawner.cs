using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SkyClimber
{
    /// <summary>
    /// Pravi muve sa ivica ekrana i obrađuje hvatanje: DESNI KLIK miša na muvu = +5 poena.
    /// Muve se pojavljuju tek kad igrač pređe drugi nivo (stigne do 2. zastavice).
    /// </summary>
    public class FlySpawner : MonoBehaviour
    {
        public Sprite circleSprite;
        public Material spriteMaterial;
        [Tooltip("Od koje kontrolne tačke (zastavice) počinju da se pojavljuju muve. 2 = posle drugog nivoa.")]
        public int activeFromCheckpoint = 2;
        [Tooltip("Najviše muva na ekranu u isto vreme.")]
        public int maxFlies = 2;
        [Tooltip("Pauza između muva (min, max sekundi).")]
        public Vector2 spawnInterval = new Vector2(4f, 8f);
        [Tooltip("Koliko blizu muve mora da bude klik (u jedinicama sveta).")]
        public float catchRadius = 0.5f;
        public int pointsPerFly = 5;
        [Range(0f, 1f)] public float catchVolume = 0.45f;
        [Tooltip("Zvuk kad žaba pojede muvu. Ako je prazno, koristi se Resources/Audio/fly_slurp, a ako ni njega nema, zvuk iz koda.")]
        public AudioClip catchSound;
        [Tooltip("Jačina zvuka iz fajla (fly_slurp). Catch Volume važi za zvuk iz koda.")]
        [Range(0f, 1f)] public float catchSoundVolume = 1f;
        [Tooltip("Zujanje muve dok leti. Ako je prazno, koristi se Resources/Audio/fly_buzz.")]
        public AudioClip buzzSound;
        [Tooltip("Jačina zujanja (tiho, tek da se čuje).")]
        [Range(0f, 1f)] public float buzzVolume = 0.08f;

        public AudioClip BuzzClip => buzzSound;

        [Header("Kombo i zlatna muva")]
        [Tooltip("Koliko sekundi posle jedne muve sledeća ulazi u kombo.")]
        public float comboWindow = 4f;
        [Tooltip("Koliko poena više vredi svaka sledeća muva u kombu (+5, +10, +15...).")]
        public int comboBonus = 5;
        [Tooltip("Šansa da nova muva bude zlatna (0.12 = 12%).")]
        [Range(0f, 1f)] public float goldenChance = 0.12f;
        public int goldenPoints = 25;
        [Tooltip("Koliko puta je zlatna muva brža od obične.")]
        public float goldenSpeed = 1.5f;

        readonly List<Fly> flies = new List<Fly>();
        Camera cam;
        float spawnTimer = 1f;
        bool announced;
        AudioSource audioSource;
        AudioClip catchClip;
        float catchClipVolume;

        FrogVisual frog;
        int combo;
        float lastEatTime = -100f;

        void Awake()
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            if (catchSound == null) catchSound = Resources.Load<AudioClip>("Audio/fly_slurp");
            if (buzzSound == null) buzzSound = Resources.Load<AudioClip>("Audio/fly_buzz");
            if (catchSound != null) { catchClip = catchSound; catchClipVolume = catchSoundVolume; }
            else { catchClip = FrogSoundSynth.CreateCatchSound(); catchClipVolume = catchVolume; }
        }

        void Start() => cam = Camera.main;

        void Update()
        {
            if (cam == null || GameMenu.IsOpen) return;
            var gm = GameManager.Instance;
            bool playing = gm == null || gm.IsPlaying;
            bool fliesActive = gm == null || gm.CheckpointIndex >= activeFromCheckpoint;
            if (!fliesActive) return;

            if (!announced)
            {
                announced = true;
                spawnTimer = 1f;
                if (gm != null) gm.ShowMessage("Pazi, muve! Desni klik da ih uhvatiš", 3f);
            }

            spawnTimer -= Time.deltaTime;
            if (playing && spawnTimer <= 0f)
            {
                if (flies.Count < maxFlies) SpawnFly();
                spawnTimer = Random.Range(spawnInterval.x, spawnInterval.y);
            }

            var mouse = Mouse.current;
            if (playing && mouse != null && mouse.rightButton.wasPressedThisFrame)
                TryCatch(cam.ScreenToWorldPoint(mouse.position.ReadValue()));
        }

        void TryCatch(Vector2 point)
        {
            if (frog == null) frog = Object.FindAnyObjectByType<FrogVisual>();
            if (frog != null && frog.IsEating) return; // jezik još nije vratio prethodnu muvu u usta

            Fly best = null;
            float bestDist = catchRadius;
            foreach (var f in flies)
            {
                if (f == null) continue;
                float d = Vector2.Distance(point, f.transform.position);
                if (d <= bestDist) { bestDist = d; best = f; }
            }
            if (best == null) return;

            Vector3 pos = best.transform.position;
            flies.Remove(best);

            // Žaba isplazi jezik do muve; poeni i zvuk tek kad je muva u ustima
            if (frog != null && frog.CanUseTongue)
            {
                var fly = best;
                fly.targeted = true;
                frog.PlayTongue(fly.transform,
                    () => { if (fly != null) fly.caught = true; PlayCatchSound(); }, // "slurp" dok jezik vuče muvu
                    mouth => Eat(fly, mouth, 0.35f, false));
                return;
            }

            // Bez slika jezika: muva nestaje odmah (stari način)
            Eat(best, pos, 0.9f, true);
        }

        void Eat(Fly fly, Vector3 pos, float puffSize, bool sound)
        {
            bool golden = fly != null && fly.golden;
            if (fly != null) Destroy(fly.gameObject);
            StartCoroutine(Splat(pos, puffSize));
            if (sound) PlayCatchSound();

            // Kombo: muva pojedena brzo posle prethodne vredi više
            combo = Time.time - lastEatTime <= comboWindow ? combo + 1 : 1;
            lastEatTime = Time.time;
            int points = (golden ? goldenPoints : pointsPerFly) + comboBonus * (combo - 1);
            string text = combo > 1 ? $"+{points} x{combo}" : "+" + points;

            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.AddScore(points, pos, text);
            if (combo > 1) gm.ShowMessage($"KOMBO x{combo}!", 1.5f);
            else if (golden) gm.ShowMessage($"Zlatna muva! +{points}", 1.5f);
        }

        void PlayCatchSound()
        {
            if (catchClip == null) return;
            audioSource.pitch = Random.Range(0.95f, 1.08f);
            audioSource.PlayOneShot(catchClip, catchClipVolume);
        }

        public void Remove(Fly fly) => flies.Remove(fly);

        void SpawnFly()
        {
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            Vector2 c = cam.transform.position;

            // Pojavi se malo van leve ili desne ivice i preleti na drugu stranu
            int dir = Random.value < 0.5f ? 1 : -1;
            var pos = new Vector2(c.x - dir * (halfW + 0.5f), c.y + Random.Range(-halfH, halfH) * 0.6f);

            var go = new GameObject("Fly");
            go.transform.position = pos;
            var fly = go.AddComponent<Fly>();

            // Animirana muva iz Resources/Fly (fly_0..4); ako slike ne postoje, pravi se stara muva od krugova
            if (flyFrames == null) flyFrames = LoadFlyFrames("Fly/fly_");
            if (goldFrames == null) goldFrames = LoadFlyFrames("FlyGold/fly_gold_");
            bool golden = goldFrames.Length > 0 && Random.value < goldenChance;
            var frames = golden ? goldFrames : flyFrames;
            if (flyFrames.Length > 0)
            {
                var sprite = new GameObject("Sprite");
                sprite.transform.SetParent(go.transform, false);
                var sr = sprite.AddComponent<SpriteRenderer>();
                sr.sprite = frames[0];
                sr.sortingOrder = 21;
                if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
                fly.SetAnimation(sr, frames);
                fly.golden = golden;
                fly.speedBoost = golden ? goldenSpeed : 1f;
                fly.Init(this, cam, dir);
                flies.Add(fly);
                return;
            }

            Part(go.transform, "Body", new Vector2(0f, 0f), new Vector2(0.30f, 0.22f), new Color(0.08f, 0.08f, 0.1f), 21);
            Part(go.transform, "Head", new Vector2(0.15f, 0.02f), new Vector2(0.16f, 0.16f), new Color(0.12f, 0.12f, 0.14f), 22);
            Part(go.transform, "Eye", new Vector2(0.19f, 0.05f), new Vector2(0.08f, 0.08f), new Color(0.85f, 0.15f, 0.15f), 23);
            fly.wingLeft = Part(go.transform, "WingL", new Vector2(-0.04f, 0.13f), new Vector2(0.22f, 0.14f), new Color(0.9f, 0.95f, 1f, 0.75f), 20);
            fly.wingRight = Part(go.transform, "WingR", new Vector2(0.06f, 0.15f), new Vector2(0.22f, 0.14f), new Color(0.9f, 0.95f, 1f, 0.6f), 20);

            fly.Init(this, cam, dir);
            flies.Add(fly);
        }

        Sprite[] flyFrames, goldFrames;

        static Sprite[] LoadFlyFrames(string path)
        {
            var list = new List<Sprite>();
            for (int i = 0; ; i++)
            {
                var s = Resources.Load<Sprite>(path + i);
                if (s == null) break;
                list.Add(s);
            }
            return list.ToArray();
        }

        Transform Part(Transform parent, string name, Vector2 localPos, Vector2 scale, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = circleSprite;
            sr.color = color;
            sr.sortingOrder = order;
            if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
            return go.transform;
        }

        // Mali "puf" kad se muva uhvati
        IEnumerator Splat(Vector3 pos, float size)
        {
            var go = new GameObject("Splat");
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = circleSprite;
            sr.sortingOrder = 24;
            if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
            float t = 0f;
            while (t < 0.25f)
            {
                t += Time.deltaTime;
                float u = t / 0.25f;
                go.transform.localScale = Vector3.one * Mathf.Lerp(0.2f * size / 0.9f, size, u);
                sr.color = new Color(1f, 1f, 0.6f, 1f - u);
                yield return null;
            }
            Destroy(go);
        }
    }
}
