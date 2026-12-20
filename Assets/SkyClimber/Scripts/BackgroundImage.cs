using UnityEngine;

namespace SkyClimber
{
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
            var clouds = GameObject.Find("Clouds");
            if (clouds != null) clouds.SetActive(false);

            startY = transform.position.y;
            if (!Build()) enabled = false;
        }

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

            float scale = Mathf.Max(viewW / size.x, viewH / size.y);
            bg.localScale = new Vector3(scale, scale, 1f);

            float overflow = size.y * scale - viewH;
            float t = climbForFullScroll > 0f ? Mathf.Clamp01((transform.position.y - startY) / climbForFullScroll) : 0f;
            float y = overflow / 2f - t * overflow;

            bg.localPosition = new Vector3(0f, y, cam.nearClipPlane + 50f);
        }
    }
}
