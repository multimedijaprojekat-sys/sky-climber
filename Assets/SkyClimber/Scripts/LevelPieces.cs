using UnityEngine;

namespace SkyClimber
{
    /// <summary>
    /// Delovi nivoa (platforme, šiljci, testere, zastavice, zidovi).
    /// Koristi ih i LevelBuilder (u editoru) i EndlessLevelGenerator (beskonačni nivo u igri).
    /// Pre upotrebe pozvati Setup(...) sa sprajtovima.
    /// </summary>
    public static class LevelPieces
    {
        public static Sprite Square, Circle, Triangle;
        public static Material SpriteMaterial;

        public static readonly Color Stone = new Color(0.42f, 0.33f, 0.28f);
        public static readonly Color Grass = new Color(0.36f, 0.75f, 0.32f);
        public static readonly Color MovingColor = new Color(0.25f, 0.5f, 0.9f);
        public static readonly Color MovingTop = new Color(0.55f, 0.8f, 1f);
        public static readonly Color FallingColor = new Color(0.9f, 0.6f, 0.2f);
        public static readonly Color FallingTop = new Color(1f, 0.82f, 0.45f);
        public static readonly Color Metal = new Color(0.7f, 0.72f, 0.78f);
        public static readonly Color WallColor = new Color(0.3f, 0.25f, 0.22f);

        public static void Setup(Sprite square, Sprite circle, Sprite triangle, Material material)
        {
            Square = square;
            Circle = circle;
            Triangle = triangle;
            SpriteMaterial = material;
        }

        public static GameObject Box(string name, Transform parent, Vector2 worldPos, Vector2 size, Color color, int order, Sprite sprite = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite != null ? sprite : Square;
            sr.color = color;
            sr.sortingOrder = order;
            if (SpriteMaterial != null) sr.sharedMaterial = SpriteMaterial;
            return go;
        }

        // Dete u lokalnim koordinatama roditelja (roditelj je skaliran na veličinu platforme)
        public static void Child(GameObject parent, string name, Vector2 localPos, Vector2 localScale, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(localScale.x, localScale.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Square;
            sr.color = color;
            sr.sortingOrder = order;
            if (SpriteMaterial != null) sr.sharedMaterial = SpriteMaterial;
        }

        public static GameObject Wall(Transform parent, float x, float centerY, float height)
        {
            var go = Box("Wall", parent, new Vector2(x, centerY), new Vector2(1.5f, height), WallColor, 1);
            go.AddComponent<BoxCollider2D>();
            PlatformSkin.ApplyWall(go); // izgled stabla (samo grafika)
            return go;
        }

        public static GameObject PlatformBody(Transform parent, string name, float x, float topY, float width, Color body, Color top)
        {
            var go = Box(name, parent, new Vector2(x, topY - 0.25f), new Vector2(width, 0.5f), body, 1);
            go.AddComponent<BoxCollider2D>();
            Child(go, "Top", new Vector2(0f, 0.4f), new Vector2(1f, 0.2f), top, 2);

            // Novi izgled: zelena traka + nasumični žbunovi i lijane (vidi PlatformSkin)
            if (PlatformSkin.ApplyBase(go) && Application.isPlaying)
                go.AddComponent<PlatformDecor>();
            return go;
        }

        public static GameObject Platform(Transform p, float x, float topY, float width) =>
            PlatformBody(p, "Platform", x, topY, width, Stone, Grass);

        public static GameObject Moving(Transform p, float x, float topY, float width, Vector2 offset, float speed)
        {
            var go = PlatformBody(p, "MovingPlatform", x, topY, width, MovingColor, MovingTop);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var mp = go.AddComponent<MovingPlatform>();
            mp.offset = offset;
            mp.speed = speed;
            return go;
        }

        public static GameObject Falling(Transform p, float x, float topY, float width)
        {
            var go = PlatformBody(p, "FallingPlatform", x, topY, width, FallingColor, FallingTop);
            go.AddComponent<FallingPlatform>();
            return go;
        }

        public static GameObject Spikes(Transform p, float centerX, float topY, int count)
        {
            var go = new GameObject("Spikes");
            go.transform.SetParent(p, false);
            go.transform.position = new Vector3(centerX, topY, 0f);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(count * 0.5f - 0.1f, 0.3f);
            col.offset = new Vector2(0f, 0.15f);
            go.AddComponent<Hazard>();
            for (int i = 0; i < count; i++)
            {
                float lx = (i - (count - 1) / 2f) * 0.5f;
                Box("Spike", go.transform, new Vector2(centerX + lx, topY + 0.25f), new Vector2(0.5f, 0.5f), Metal, 3, Triangle);
            }
            return go;
        }

        public static GameObject Saw(Transform p, Vector2 pos, float radius, Vector2 offset, float speed)
        {
            var go = new GameObject("Saw");
            go.transform.SetParent(p, false);
            go.transform.position = pos;
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = radius * 0.85f;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            go.AddComponent<Hazard>();
            if (offset != Vector2.zero)
            {
                var mp = go.AddComponent<MovingPlatform>();
                mp.offset = offset;
                mp.speed = speed;
                mp.pauseTime = 0.1f;
            }

            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            visual.AddComponent<Rotator>().degreesPerSecond = -400f;
            float d = radius * 2f;
            var teeth = new Color(0.35f, 0.35f, 0.4f);
            Box("Teeth", visual.transform, pos, new Vector2(d * 0.82f, d * 0.82f), teeth, 4);
            var t2 = Box("Teeth", visual.transform, pos, new Vector2(d * 0.82f, d * 0.82f), teeth, 4);
            t2.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
            Box("Blade", visual.transform, pos, new Vector2(d * 0.85f, d * 0.85f), Metal, 5, Circle);
            Box("Hub", visual.transform, pos, new Vector2(d * 0.25f, d * 0.25f), new Color(0.3f, 0.3f, 0.3f), 6, Circle);
            PlatformSkin.ApplySaw(go); // izgled testere iz Aseprite-a (okreće se preko Rotator-a)
            return go;
        }

        public static GameObject CheckpointAt(Transform p, Vector2 pos, int index)
        {
            var go = new GameObject("Checkpoint " + index);
            go.transform.SetParent(p, false);
            go.transform.position = pos;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.5f, 2.5f);
            col.offset = new Vector2(0f, 1.25f);
            var cp = go.AddComponent<Checkpoint>();
            cp.index = index;
            Box("Pole", go.transform, pos + new Vector2(0f, 0.8f), new Vector2(0.1f, 1.6f), Color.white, 3);
            var flag = Box("Flag", go.transform, pos + new Vector2(0.35f, 1.4f), new Vector2(0.6f, 0.4f), new Color(0.9f, 0.2f, 0.2f), 3);
            cp.flag = flag.GetComponent<SpriteRenderer>();
            return go;
        }
    }
}
