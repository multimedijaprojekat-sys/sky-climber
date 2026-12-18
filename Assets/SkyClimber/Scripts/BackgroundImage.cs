using UnityEngine;

namespace SkyClimber
{
    /// <summary>
    /// Pozadinska slika (Resources/Background/frog_background) koja prati kameru i uvek pokriva ceo ekran.
    /// Kako se igrač penje, slika polako klizi naviše (paralaksa): na početku se vidi tlo šume,
    /// a posle "climbForFullScroll" metara vrh slike (krošnje), gde i ostaje.
    /// Sama se dodaje na glavnu kameru kada se scena učita.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class BackgroundImage : MonoBehaviour
    {
        public string resourcePath = "Background/frog_background";
        [Tooltip("Posle koliko metara penjanja se stigne do vrha slike.")]
        public float climbForFullScroll = 200f;
        public int sortingOrder = -100;

        Camera cam;
        Transform bg;
        SpriteRenderer sr;
        float startY;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AttachToCamera()
        {
            var c = Camera.main;
            if (c != null && c.GetComponent<BackgroundImage>() == null)
                c.gameObject.AddComponent<BackgroundImage>();
        }

        void Start()
        {
            // Oblaci ne idu uz šumu: ako su još u sceni (scena nije sačuvana posle čišćenja), sakrij ih
            var clouds = GameObject.Find("Clouds");
            if (clouds != null) clouds.SetActive(false);

            startY = transform.position.y;
            if (!Build()) enabled = false;
        }

        /// <summary>
        /// Pravi (ili pronalazi) dete "Background" sa slikom i namešta ga preko celog ekrana.
        /// Poziva se u igri, a i iz editora (SkyClimberSceneSetup), da bi pozadina bila sačuvana u sceni.
        /// </summary>
        public bool Build()
        {
            cam = GetComponent<Camera>();
            if (!Application.isPlaying) startY = transform.position.y;
            var sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite == null)
            {
                Debug.LogWarning($"BackgroundImage: nije pronađena slika Resources/{resourcePath}.");
                return false;
            }

            bg = transform.Find("Background");
            if (bg == null)
            {
                bg = new GameObject("Background").transform;
                bg.SetParent(transform, false);
            }
            sr = bg.GetComponent<SpriteRenderer>();
            if (sr == null)
            {
                sr = bg.gameObject.AddComponent<SpriteRenderer>();

                // Isti (unlit) materijal kao ostali delovi igre, da boje budu tačne
                var mat = LevelPieces.SpriteMaterial;
                if (mat == null)
                    foreach (var any in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
                        if (any != sr && any.sharedMaterial != null) { mat = any.sharedMaterial; break; }
                if (mat != null) sr.sharedMaterial = mat;
            }
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            UpdateLayout();
            return true;
        }

        void LateUpdate()
        {
            UpdateLayout();
        }

        void UpdateLayout()
        {
            if (sr == null || sr.sprite == null || cam == null) return;

            float viewH = cam.orthographicSize * 2f;
            float viewW = viewH * cam.aspect;
            Vector2 size = sr.sprite.bounds.size;

            // "Cover": slika pokriva ceo ekran, višak se odseče
            float scale = Mathf.Max(viewW / size.x, viewH / size.y);
            bg.localScale = new Vector3(scale, scale, 1f);

            // Višak slike po visini koristi se za klizanje od dna (tlo) ka vrhu (krošnje)
            float overflow = size.y * scale - viewH;
            float t = climbForFullScroll > 0f ? Mathf.Clamp01((transform.position.y - startY) / climbForFullScroll) : 0f;
            float y = overflow / 2f - t * overflow;

            // Ispred kamere, iza svega ostalog (redosled crtanja određuje sortingOrder)
            bg.localPosition = new Vector3(0f, y, cam.nearClipPlane + 50f);
        }
    }
}
