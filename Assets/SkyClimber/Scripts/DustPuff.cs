using UnityEngine;

namespace SkyClimber
{
    /// <summary>
    /// Mali oblačić prašine ispod nogu žabe pri skoku i doskoku.
    /// Sličice: Resources/Dust (dust_0..3). Odigra se jednom i nestane.
    /// Pravi ga FrogVisual pozivom DustPuff.Spawn(...).
    /// </summary>
    public class DustPuff : MonoBehaviour
    {
        const float FrameTime = 0.06f;
        static Sprite[] frames;

        SpriteRenderer sr;
        int frame;
        float timer;

        public static void Spawn(Vector3 feet, Material material, int sortingOrder)
        {
            if (frames == null) frames = LoadFrames();
            if (frames.Length == 0) return;

            var go = new GameObject("Dust");
            go.transform.position = feet;
            var puff = go.AddComponent<DustPuff>();
            puff.sr = go.AddComponent<SpriteRenderer>();
            puff.sr.sprite = frames[0];
            puff.sr.sortingOrder = sortingOrder;
            if (material != null) puff.sr.sharedMaterial = material;
        }

        static Sprite[] LoadFrames()
        {
            var list = new System.Collections.Generic.List<Sprite>();
            for (int i = 0; ; i++)
            {
                var s = Resources.Load<Sprite>("Dust/dust_" + i);
                if (s == null) break;
                list.Add(s);
            }
            return list.ToArray();
        }

        void Update()
        {
            timer += Time.deltaTime;
            while (timer >= FrameTime)
            {
                timer -= FrameTime;
                frame++;
                if (frame >= frames.Length) { Destroy(gameObject); return; }
                sr.sprite = frames[frame];
            }
        }
    }
}
