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

        readonly List<Fly> flies = new List<Fly>();
        Camera cam;
        float spawnTimer = 1f;
        bool announced;
        AudioSource audioSource;
        AudioClip catchClip;

        void Awake()
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            catchClip = FrogSoundSynth.CreateCatchSound();
        }

        void Start() => cam = Camera.main;

        void Update()
        {
            if (cam == null) return;
            var gm = GameManager.Instance;
            bool playing = gm == null || gm.IsPlaying;
            bool fliesActive = gm == null || gm.CheckpointIndex >= activeFromCheckpoint;
            if (!fliesActive) return;

            if (!announced)
            {
                announced = true;
                spawnTimer = 1f;
                if (gm != null) gm.ShowMessage("Pazi, muve! Desni klik da ih uhvatiš (+5)", 3f);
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
            Destroy(best.gameObject);
            StartCoroutine(Splat(pos));
            if (catchClip != null)
            {
                audioSource.pitch = Random.Range(0.95f, 1.08f);
                audioSource.PlayOneShot(catchClip, catchVolume);
            }
            if (GameManager.Instance != null) GameManager.Instance.AddScore(pointsPerFly, pos);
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

            Part(go.transform, "Body", new Vector2(0f, 0f), new Vector2(0.30f, 0.22f), new Color(0.08f, 0.08f, 0.1f), 21);
            Part(go.transform, "Head", new Vector2(0.15f, 0.02f), new Vector2(0.16f, 0.16f), new Color(0.12f, 0.12f, 0.14f), 22);
            Part(go.transform, "Eye", new Vector2(0.19f, 0.05f), new Vector2(0.08f, 0.08f), new Color(0.85f, 0.15f, 0.15f), 23);
            fly.wingLeft = Part(go.transform, "WingL", new Vector2(-0.04f, 0.13f), new Vector2(0.22f, 0.14f), new Color(0.9f, 0.95f, 1f, 0.75f), 20);
            fly.wingRight = Part(go.transform, "WingR", new Vector2(0.06f, 0.15f), new Vector2(0.22f, 0.14f), new Color(0.9f, 0.95f, 1f, 0.6f), 20);

            fly.Init(this, cam, dir);
            flies.Add(fly);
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
        IEnumerator Splat(Vector3 pos)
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
                go.transform.localScale = Vector3.one * Mathf.Lerp(0.2f, 0.9f, u);
                sr.color = new Color(1f, 1f, 0.6f, 1f - u);
                yield return null;
            }
            Destroy(go);
        }
    }
}
