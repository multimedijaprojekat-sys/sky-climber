using System.Collections.Generic;
using UnityEngine;

namespace SkyClimber
{
    /// <summary>
    /// Beskonačni (endless) nivo: iznad ručno napravljenog dela stalno pravi nove platforme,
    /// prepreke i zastavice dok se igrač penje, a briše ono što je ostalo daleko ispod.
    /// Što se ide više, to je teže (uže platforme, više pokretnih, šiljaka i testera).
    /// </summary>
    public class EndlessLevelGenerator : MonoBehaviour
    {
        [Header("Sprajtovi")]
        public Sprite square;
        public Sprite circle;
        public Sprite triangle;
        public Material spriteMaterial;

        [Header("Reference")]
        public Transform player;

        [Header("Odakle počinje (poslednja ručno napravljena platforma)")]
        public float startTop = 52f;
        public float startX = 0.5f;
        public float startWidth = 4f;
        public int firstCheckpointIndex = 4;
        public float wallsBuiltUpTo = 81f;

        [Header("Podešavanja")]
        [Tooltip("Koliko iznad igrača se unapred prave platforme.")]
        public float generateAhead = 30f;
        [Tooltip("Koliko platformi između dve zastavice.")]
        public int platformsPerCheckpoint = 8;
        [Tooltip("Na kojoj visini (iznad početka) težina dostiže maksimum.")]
        public float maxDifficultyHeight = 250f;
        public float wallX = 8.75f;
        [Tooltip("Unutrašnja ivica zidova (platforme ne smeju dalje od ovoga).")]
        public float innerEdge = 7.6f;

        float lastTop, lastX, lastWidth;
        int nextCheckpointIndex;
        int sinceCheckpoint;
        float wallTop;
        Transform root;
        readonly List<GameObject> spawned = new List<GameObject>();

        float Difficulty => Mathf.Clamp01((lastTop - startTop) / maxDifficultyHeight);

        void Awake()
        {
            LevelPieces.Setup(square, circle, triangle, spriteMaterial);
            root = new GameObject("EndlessLevel").transform;
            lastTop = startTop;
            lastX = startX;
            lastWidth = startWidth;
            nextCheckpointIndex = firstCheckpointIndex;
            wallTop = wallsBuiltUpTo;
        }

        void Update()
        {
            if (player == null) return;

            float target = player.position.y + generateAhead;
            int guard = 0;
            while (lastTop < target && guard++ < 50) GenerateNext();

            while (wallTop < lastTop + 20f) BuildWalls();

            Cleanup();
        }

        void GenerateNext()
        {
            sinceCheckpoint++;
            float gap = Random.Range(2.1f, 2.6f);
            float top = lastTop + gap;

            // Zastavica (kontrolna tačka) na široj, sigurnoj platformi
            if (sinceCheckpoint > platformsPerCheckpoint)
            {
                float w = 4.5f;
                float x = NextX(w);
                Add(LevelPieces.Platform(root, x, top, w));
                Add(LevelPieces.CheckpointAt(root, new Vector2(x, top), nextCheckpointIndex++));
                Advance(top, x, w);
                sinceCheckpoint = 0;
                return;
            }

            float d = Difficulty;
            float width = Random.Range(Mathf.Lerp(2.8f, 2.0f, d), Mathf.Lerp(3.6f, 2.7f, d));

            // Verovatnoće tipova (sa visinom ima više opasnih)
            float wStatic = Mathf.Lerp(4f, 1.5f, d);
            float wMovingH = 1.5f;
            float wMovingV = 1f;
            float wFalling = Mathf.Lerp(0.8f, 1.5f, d);
            float wSpikes = Mathf.Lerp(0.6f, 1.5f, d);
            float wSaw = Mathf.Lerp(0.3f, 1.5f, d);
            float total = wStatic + wMovingH + wMovingV + wFalling + wSpikes + wSaw;
            float r = Random.value * total;

            if ((r -= wStatic) < 0f)
            {
                float x = NextX(width);
                Add(LevelPieces.Platform(root, x, top, width));
                Advance(top, x, width);
            }
            else if ((r -= wMovingH) < 0f)
            {
                width = 2.5f;
                float x = NextX(width);
                float range = Random.Range(2.5f, 4.5f);
                float dir = x > 0f ? -1f : 1f; // pomera se ka sredini da ne udari u zid
                range = Mathf.Min(range, innerEdge - width / 2f + Mathf.Abs(x)); // da ne prođe kroz suprotni zid
                Add(LevelPieces.Moving(root, x, top, width, new Vector2(dir * range, 0f), Random.Range(1.8f, Mathf.Lerp(2.5f, 3.5f, d))));
                Advance(top, x, width);
            }
            else if ((r -= wMovingV) < 0f)
            {
                width = 2.5f;
                float x = NextX(width);
                float rise = Random.Range(3f, 4.5f);
                Add(LevelPieces.Moving(root, x, top, width, new Vector2(0f, rise), Random.Range(1.6f, 2.4f)));
                Advance(top + rise, x, width);   // sledeća platforma se gleda od gornjeg položaja
            }
            else if ((r -= wFalling) < 0f)
            {
                width = Mathf.Max(width, 2.5f);
                float x = NextX(width);
                Add(LevelPieces.Falling(root, x, top, width));
                Advance(top, x, width);
            }
            else if ((r -= wSpikes) < 0f)
            {
                width = 3.4f;
                float x = NextX(width);
                Add(LevelPieces.Platform(root, x, top, width));
                // Šiljci na daljoj strani (igrač doskoči na bližu stranu)
                float side = Mathf.Sign(x - lastX);
                if (side == 0f) side = 1f;
                Add(LevelPieces.Spikes(root, x + side * (width / 2f - 0.5f), top, 2));
                Advance(top, x, width);
            }
            else
            {
                width = 3.6f;
                float x = NextX(width);
                Add(LevelPieces.Platform(root, x, top, width));
                float travel = width - 1.2f;
                Add(LevelPieces.Saw(root, new Vector2(x - travel / 2f, top + 0.6f), 0.45f,
                                    new Vector2(travel, 0f), Random.Range(1.5f, Mathf.Lerp(2f, 3f, d))));
                Advance(top, x, width);
            }
        }

        // Bira x tako da je razmak od prethodne platforme preskočiv i da je platforma između zidova
        float NextX(float width)
        {
            float d = Difficulty;
            float edgeGap = Random.Range(0.3f, Mathf.Lerp(2f, 2.8f, d));
            float dir = Random.value < 0.5f ? -1f : 1f;
            float limit = innerEdge - width / 2f;

            float x = lastX + dir * (lastWidth / 2f + edgeGap + width / 2f);
            if (Mathf.Abs(x) > limit)
            {
                dir = -dir;
                x = lastX + dir * (lastWidth / 2f + edgeGap + width / 2f);
            }
            return Mathf.Clamp(x, -limit, limit);
        }

        void Advance(float top, float x, float width)
        {
            lastTop = top;
            lastX = x;
            lastWidth = width;
        }

        void BuildWalls()
        {
            float h = 20f;
            Add(LevelPieces.Wall(root, -wallX, wallTop + h / 2f, h));
            Add(LevelPieces.Wall(root, wallX, wallTop + h / 2f, h));

            // Par oblaka u pozadini
            for (int i = 0; i < 3; i++)
            {
                var cloud = new GameObject("Cloud").transform;
                cloud.SetParent(root, false);
                cloud.position = new Vector3(Random.Range(-12f, 12f), wallTop + Random.Range(0f, h), 0f);
                float size = Random.Range(0.8f, 2f);
                var c = new Color(1f, 1f, 1f, Random.Range(0.35f, 0.65f));
                Vector2 p = cloud.position;
                LevelPieces.Box("Puff", cloud, p, new Vector2(size * 2f, size), c, -10, LevelPieces.Circle);
                LevelPieces.Box("Puff", cloud, p + new Vector2(-size * 0.8f, -size * 0.15f), new Vector2(size * 1.4f, size * 0.8f), c, -10, LevelPieces.Circle);
                LevelPieces.Box("Puff", cloud, p + new Vector2(size * 0.8f, -size * 0.15f), new Vector2(size * 1.4f, size * 0.8f), c, -10, LevelPieces.Circle);
                Add(cloud.gameObject);
            }

            wallTop += h;
        }

        void Add(GameObject go) => spawned.Add(go);

        // Briše delove koji su daleko ispod poslednje zastavice (igrač se tu više ne vraća)
        void Cleanup()
        {
            var gm = GameManager.Instance;
            float threshold = (gm != null ? gm.CheckpointY : player.position.y) - 25f;
            for (int i = spawned.Count - 1; i >= 0; i--)
            {
                var go = spawned[i];
                if (go == null) { spawned.RemoveAt(i); continue; }
                if (go.transform.position.y < threshold - 10f)
                {
                    Destroy(go);
                    spawned.RemoveAt(i);
                }
            }
        }
    }
}
