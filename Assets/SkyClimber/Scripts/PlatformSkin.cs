using System.Collections.Generic;
using UnityEngine;

namespace SkyClimber
{
    /// <summary>
    /// Izgled platformi iz Resources/Platforms:
    ///  - "platform" je zelena traka koja se ponavlja po širini platforme (fizika ostaje ista kao ranije),
    ///  - "bush_0..4" su žbunovi koji se nasumično stavljaju NA platformu,
    ///  - "vine_0..5" su lijane koje nasumično vise ISPOD platforme.
    /// Žbunovi i lijane su samo ukras: nemaju kolajder i crtaju se ispred žabe,
    /// pa žaba izgleda kao da uskoči u žbun. Ne stavljaju se preko šiljaka i testera, da se prepreke vide.
    /// </summary>
    public static class PlatformSkin
    {
        public const int StripOrder = 2;
        public const int DecorOrder = 15;      // žaba je na 10, ukras je ispred nje

        static readonly Color FillColor = new Color(0.13f, 0.30f, 0.08f);   // ispod trake (debelo tlo)
        static readonly Color MovingTint = new Color(0.72f, 0.88f, 1f);     // platforma koja se pomera
        static readonly Color FallingTint = new Color(1f, 0.85f, 0.6f);     // platforma koja otpada

        static Sprite strip;
        static Sprite[] bushes, vines;
        static bool loaded;

        static bool Load()
        {
            if (!loaded || strip == null)
            {
                loaded = true;
                strip = Resources.Load<Sprite>("Platforms/platform");
                bushes = LoadSet("Platforms/bush_", 5);
                vines = LoadSet("Platforms/vine_", 6);
            }
            return strip != null;
        }

        // ---------------------------------------------------------------- testere

        static Sprite sawSprite;

        /// <summary>Da li je objekat testera (prepreka sa okruglim kolajderom i delom "Visual" koji se okreće).</summary>
        public static bool IsSaw(GameObject go) =>
            go.GetComponent<Hazard>() != null && go.GetComponent<CircleCollider2D>() != null && go.transform.Find("Visual") != null;

        /// <summary>
        /// Menja izgled testere u sliku iz Resources/Saw/saw. Slika ide u deo "Visual" koji već ima Rotator,
        /// pa se okreće isto kao stara testera. Kolajder i kretanje se ne menjaju.
        /// </summary>
        public static bool ApplySaw(GameObject saw)
        {
            if (sawSprite == null) sawSprite = Resources.Load<Sprite>("Saw/saw");
            var visual = saw.transform.Find("Visual");
            var col = saw.GetComponent<CircleCollider2D>();
            if (sawSprite == null || visual == null || col == null) return false;
            if (visual.Find("SawSprite") != null) return true;

            Material mat = null;
            int order = 5;
            foreach (var r in visual.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (mat == null) mat = r.sharedMaterial;
                order = Mathf.Max(order, r.sortingOrder);
                r.enabled = false;
            }

            // Prečnik kao kod stare testere (kolajder je 85% poluprečnika)
            float diameter = col.radius / 0.85f * 2f;
            var sr = NewRenderer("SawSprite", visual, mat, order);
            sr.sprite = sawSprite;
            float size = Mathf.Max(sawSprite.bounds.size.x, sawSprite.bounds.size.y);
            sr.transform.localPosition = Vector3.zero;
            sr.transform.localScale = Vector3.one * (diameter / size);
            return true;
        }

        // ---------------------------------------------------------------- zidovi (stabla)

        static Sprite treeLeft, treeRight;

        /// <summary>Da li je objekat zid nivoa (levi ili desni).</summary>
        public static bool IsWall(GameObject go)
        {
            if (go.name != "Wall") return false;
            var col = go.GetComponent<BoxCollider2D>();
            return col != null && !col.isTrigger && go.GetComponent<SpriteRenderer>() != null;
        }

        /// <summary>
        /// Menja izgled zida u stablo (Resources/Walls/tree_left za levi, tree_right za desni zid).
        /// Samo grafika: kolajder zida ostaje isti. Stablo se ponavlja uvis, poravnato po visini sveta,
        /// pa se delovi zida jedan iznad drugog spajaju bez vidljivog šava.
        /// </summary>
        public static bool ApplyWall(GameObject wall)
        {
            if (treeLeft == null) treeLeft = Resources.Load<Sprite>("Walls/tree_left");
            if (treeRight == null) treeRight = Resources.Load<Sprite>("Walls/tree_right");
            var sprite = wall.transform.position.x < 0f ? treeLeft : treeRight;
            if (sprite == null) return false;
            if (wall.transform.Find("Skin") != null) return true;

            var body = wall.GetComponent<SpriteRenderer>();
            Material mat = body != null ? body.sharedMaterial : LevelPieces.SpriteMaterial;
            int order = body != null ? body.sortingOrder : 1;
            foreach (var r in wall.GetComponentsInChildren<SpriteRenderer>(true))
                r.enabled = false;

            Vector3 s = wall.transform.lossyScale;
            float w = s.x, h = s.y;
            float cy = wall.transform.position.y;
            float tileH = sprite.bounds.size.y;
            float alignedBottom = Mathf.Floor((cy - h / 2f) / tileH) * tileH;
            float alignedTop = Mathf.Ceil((cy + h / 2f) / tileH) * tileH;

            var skin = UnscaledChild(wall, "Skin");
            var sr = NewRenderer("Tree", skin, mat, order);
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = new Vector2(w, alignedTop - alignedBottom);
            sr.transform.localPosition = new Vector3(0f, (alignedBottom + alignedTop) / 2f - cy, 0f);
            return true;
        }

        static Sprite[] LoadSet(string prefix, int count)
        {
            var list = new List<Sprite>();
            for (int i = 0; i < count; i++)
            {
                var s = Resources.Load<Sprite>(prefix + i);
                if (s != null) list.Add(s);
            }
            return list.ToArray();
        }

        /// <summary>Da li je objekat platforma (napravljena preko LevelPieces ili tlo na početku).</summary>
        public static bool IsPlatform(GameObject go)
        {
            string n = go.name;
            if (n != "Platform" && n != "MovingPlatform" && n != "FallingPlatform" && n != "Ground") return false;
            var col = go.GetComponent<BoxCollider2D>();
            return col != null && !col.isTrigger && go.GetComponent<SpriteRenderer>() != null;
        }

        static Color TintFor(GameObject go) =>
            go.name == "MovingPlatform" ? MovingTint :
            go.name == "FallingPlatform" ? FallingTint : Color.white;

        // Dete koje poništava razvlačenje roditelja (platforma je skalirana na širinu x debljinu),
        // da bi slike unutra bile u pravim jedinicama i ne bi bile razvučene.
        static Transform UnscaledChild(GameObject platform, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(platform.transform, false);
            Vector3 s = platform.transform.lossyScale;
            t.localScale = new Vector3(1f / s.x, 1f / s.y, 1f);
            t.localPosition = Vector3.zero;
            return t;
        }

        static SpriteRenderer NewRenderer(string name, Transform parent, Material mat, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            if (mat != null) sr.sharedMaterial = mat;
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>
        /// Menja izgled platforme u zelenu traku. Stari kvadrati se samo isključe (fizika se ne menja).
        /// Vraća false ako slike nisu pronađene (tada ostaje stari izgled).
        /// </summary>
        public static bool ApplyBase(GameObject platform)
        {
            if (!Load()) return false;
            if (platform.transform.Find("Skin") != null) return true;

            var body = platform.GetComponent<SpriteRenderer>();
            Material mat = body != null ? body.sharedMaterial : LevelPieces.SpriteMaterial;
            Sprite square = body != null ? body.sprite : LevelPieces.Square;
            Color tint = TintFor(platform);

            foreach (var r in platform.GetComponentsInChildren<SpriteRenderer>(true))
                r.enabled = false;

            Vector3 s = platform.transform.lossyScale;
            float w = s.x, h = s.y;
            var skin = UnscaledChild(platform, "Skin");

            // Zelena traka na vrhu, ponavlja se po širini
            float stripH = Mathf.Min(h, strip.bounds.size.y);
            var top = NewRenderer("Strip", skin, mat, StripOrder);
            top.sprite = strip;
            top.drawMode = SpriteDrawMode.Tiled;
            top.tileMode = SpriteTileMode.Continuous;
            top.size = new Vector2(w, stripH);
            top.color = tint;
            top.transform.localPosition = new Vector3(0f, h / 2f - stripH / 2f, 0f);

            // Ako je platforma deblja od trake (npr. tlo na početku), ostatak se popuni tamnom zelenom
            if (h > stripH + 0.01f && square != null)
            {
                var fill = NewRenderer("Fill", skin, mat, StripOrder);
                fill.sprite = square;
                fill.color = FillColor * tint;
                Vector2 sz = square.bounds.size;
                fill.transform.localScale = new Vector3(w / sz.x, (h - stripH) / sz.y, 1f);
                fill.transform.localPosition = new Vector3(0f, -stripH / 2f, 0f);
            }
            return true;
        }

        /// <summary>
        /// Nasumično stavlja žbunove na platformu i lijane ispod nje (samo ukras, bez fizike).
        /// Ako platforma već ima ukras, ne radi ništa (osim ako je redecorate = true).
        /// </summary>
        public static void Decorate(GameObject platform, bool redecorate = false)
        {
            if (!Load()) return;
            var old = platform.transform.Find("Decor");
            if (old != null)
            {
                if (!redecorate) return;
                if (Application.isPlaying) Object.Destroy(old.gameObject);
                else Object.DestroyImmediate(old.gameObject);
            }

            var body = platform.GetComponent<SpriteRenderer>();
            Material mat = body != null ? body.sharedMaterial : LevelPieces.SpriteMaterial;
            Color tint = TintFor(platform);

            Vector3 s = platform.transform.lossyScale;
            float w = s.x, h = s.y;
            Vector2 center = platform.transform.position;
            float topY = center.y + h / 2f, bottomY = center.y - h / 2f;
            var hazards = CollectHazards();
            var decor = UnscaledChild(platform, "Decor");
            float px = strip.bounds.size.y / strip.rect.height; // veličina jednog piksela u jedinicama

            // Žbunovi na platformi
            if (bushes.Length > 0)
            {
                int max = Mathf.Clamp(Mathf.RoundToInt(w / 1.3f), 1, 4);
                int count = Random.Range(0, max + 1);
                var used = new List<Vector2>(); // zauzeti delovi platforme (od, do)
                for (int i = 0, tries = 0; i < count && tries < 20; tries++)
                {
                    var sprite = bushes[Random.Range(0, bushes.Length)];
                    float bw = sprite.bounds.size.x, bh = sprite.bounds.size.y;
                    // Centar žbuna na platformi; ponekad malo viri preko ivice
                    float x = Random.Range(-w / 2f + bw * 0.2f, w / 2f - bw * 0.2f);
                    float from = x - bw / 2f, to = x + bw / 2f;
                    if (Overlaps(used, from + bw * 0.25f, to - bw * 0.25f)) continue;
                    var area = new Rect(center.x + from - 0.15f, topY - 0.2f, bw + 0.3f, bh + 0.6f);
                    if (HitsHazard(hazards, area)) continue;

                    var sr = NewRenderer("Bush", decor, mat, DecorOrder);
                    sr.sprite = sprite;
                    sr.flipX = Random.value < 0.5f;
                    sr.color = tint;
                    sr.transform.localPosition = new Vector3(x, h / 2f - px, 0f); // malo uronjen u traku
                    used.Add(new Vector2(from, to));
                    i++;
                }
            }

            // Lijane ispod platforme (ne ispod debelog tla na početku)
            if (vines.Length > 0 && h <= 1f)
            {
                int max = Mathf.Clamp(Mathf.RoundToInt(w / 1.1f), 1, 4);
                int count = Random.Range(0, max + 1);
                var used = new List<Vector2>();
                for (int i = 0, tries = 0; i < count && tries < 20; tries++)
                {
                    var sprite = vines[Random.Range(0, vines.Length)];
                    float vw = sprite.bounds.size.x, vh = sprite.bounds.size.y;
                    float x = Random.Range(-w / 2f + 0.25f, w / 2f - 0.25f);
                    if (Overlaps(used, x - vw / 2f - 0.2f, x + vw / 2f + 0.2f)) continue;
                    var area = new Rect(center.x + x - vw / 2f - 0.15f, bottomY - vh - 0.2f, vw + 0.3f, vh + 0.3f);
                    if (HitsHazard(hazards, area)) continue;

                    var sr = NewRenderer("Vine", decor, mat, DecorOrder);
                    sr.sprite = sprite;
                    sr.flipX = Random.value < 0.5f;
                    sr.color = tint;
                    sr.transform.localPosition = new Vector3(x, -h / 2f + px, 0f); // okačena o dno trake
                    used.Add(new Vector2(x - vw / 2f, x + vw / 2f));
                    i++;
                }
            }
        }

        static bool Overlaps(List<Vector2> used, float from, float to)
        {
            foreach (var u in used)
                if (from < u.y && to > u.x) return true;
            return false;
        }

        static bool HitsHazard(List<Rect> hazards, Rect area)
        {
            foreach (var r in hazards)
                if (r.Overlaps(area)) return true;
            return false;
        }

        // Pravougaonici šiljaka i testera (sa celom putanjom ako se pomeraju)
        static List<Rect> CollectHazards()
        {
            var list = new List<Rect>();
            foreach (var hz in Object.FindObjectsByType<Hazard>())
            {
                Vector2 p = hz.transform.position;
                Rect r;
                var box = hz.GetComponent<BoxCollider2D>();
                var circle = hz.GetComponent<CircleCollider2D>();
                if (box != null) r = new Rect(p + box.offset - box.size / 2f, box.size);
                else if (circle != null) r = new Rect(p + circle.offset - Vector2.one * circle.radius, Vector2.one * circle.radius * 2f);
                else r = new Rect(p - Vector2.one * 0.5f, Vector2.one);

                var mp = hz.GetComponent<MovingPlatform>();
                if (mp != null)
                {
                    var moved = new Rect(r.position + mp.offset, r.size);
                    r = Rect.MinMaxRect(Mathf.Min(r.xMin, moved.xMin), Mathf.Min(r.yMin, moved.yMin),
                                        Mathf.Max(r.xMax, moved.xMax), Mathf.Max(r.yMax, moved.yMax));
                }
                list.Add(r);
            }
            return list;
        }

        /// <summary>Sređuje sve platforme u sceni koje još nemaju novi izgled.</summary>
        public static int SkinAllInScene(bool decorate, bool redecorate = false)
        {
            int n = 0;
            foreach (var hz in Object.FindObjectsByType<Hazard>())
                if (IsSaw(hz.gameObject) && ApplySaw(hz.gameObject)) n++;

            foreach (var col in Object.FindObjectsByType<BoxCollider2D>())
            {
                var go = col.gameObject;
                if (IsWall(go)) { if (ApplyWall(go)) n++; continue; }
                if (!IsPlatform(go)) continue;
                if (!ApplyBase(go)) return n;
                if (decorate) Decorate(go, redecorate);
                else if (Application.isPlaying && go.transform.Find("Decor") == null && go.GetComponent<PlatformDecor>() == null)
                    go.AddComponent<PlatformDecor>();
                n++;
            }
            return n;
        }

        // Platforme koje su sačuvane u sceni dobijaju novi izgled i kada igra krene (ako to editor već nije uradio)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void SkinSceneOnPlay() => SkinAllInScene(false);
    }
}
