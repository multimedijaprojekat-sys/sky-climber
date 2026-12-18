using System.Collections.Generic;
using UnityEngine;

namespace SkyClimber
{
    /// <summary>
    /// Kontrolna tačka: kad igrač prođe pored zastavice, tu se vraća posle pada.
    /// Izgled: animirana crvena zastavica (Resources/Flags/flag_red_0..3) dok nije dostignuta,
    /// a zelena (flag_green_0..3) kad se aktivira. Ako slike ne postoje, ostaje stara zastavica (štap + pravougaonik).
    /// </summary>
    public class Checkpoint : MonoBehaviour
    {
        /// <summary>Sve zastavice koje trenutno postoje (za traku "do sledeće zastavice").</summary>
        public static readonly List<Checkpoint> All = new List<Checkpoint>();

        public int index = 1;
        public SpriteRenderer flag;
        public Color activeColor = new Color(0.2f, 0.85f, 0.3f);
        // Trajanje jedne sličice animacije zastavice (sekunde), kao u Aseprite-u (250 ms).
        // Namerno nije polje u Inspector-u: scena bi zapamtila staru vrednost i pregazila ovu.
        const float frameTime = 0.25f;

        bool activated;
        Sprite[] red, green;
        SpriteRenderer anim;
        int frame;
        float timer;

        public Vector3 SpawnPoint => transform.position + Vector3.up * 0.6f;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Start()
        {
            BuildVisual();
            if (anim != null) frame = Random.Range(0, red.Length); // da se sve zastavice ne vijore isto
        }

        static Sprite[] LoadFrames(string prefix)
        {
            var list = new List<Sprite>();
            for (int i = 0; ; i++)
            {
                var s = Resources.Load<Sprite>(prefix + i);
                if (s == null) break;
                list.Add(s);
            }
            return list.ToArray();
        }

        /// <summary>
        /// Pravi (ili pronalazi) dete "FlagAnim" i sakriva staru zastavicu (Pole, Flag).
        /// Poziva se u igri, a i iz editora (SkyClimberSceneSetup), da bi nova zastavica bila sačuvana u sceni.
        /// </summary>
        public bool BuildVisual()
        {
            red = LoadFrames("Flags/flag_red_");
            green = LoadFrames("Flags/flag_green_");
            if (red.Length == 0 || green.Length == 0) return false;

            var t = transform.Find("FlagAnim");
            Material mat = null;
            int order = 3;
            foreach (var old in GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (t != null && old.transform == t) continue;
                if (mat == null) { mat = old.sharedMaterial; order = old.sortingOrder; }
                old.enabled = false;
            }

            if (t == null)
            {
                t = new GameObject("FlagAnim").transform;
                t.SetParent(transform, false);
            }
            t.localPosition = Vector3.zero; // dno štapa na vrhu platforme
            anim = t.GetComponent<SpriteRenderer>();
            if (anim == null) anim = t.gameObject.AddComponent<SpriteRenderer>();
            if (mat != null && anim.sharedMaterial != mat) anim.sharedMaterial = mat;
            anim.sortingOrder = order;
            anim.enabled = true;
            anim.sprite = (activated ? green : red)[0];
            return true;
        }

        void Update()
        {
            if (anim == null) return;
            var frames = activated ? green : red;
            timer += Time.deltaTime;
            float ft = Mathf.Max(0.01f, frameTime);
            while (timer >= ft)
            {
                timer -= ft;
                frame = (frame + 1) % frames.Length;
            }
            anim.sprite = frames[frame % frames.Length];
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (activated || other.GetComponent<PlayerController>() == null) return;
            activated = true;
            if (flag != null) flag.color = activeColor;
            if (anim != null) anim.sprite = green[frame % green.Length];
            if (GameManager.Instance != null) GameManager.Instance.SetCheckpoint(this);
        }
    }
}
