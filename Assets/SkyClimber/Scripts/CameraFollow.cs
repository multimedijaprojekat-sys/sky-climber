using UnityEngine;

namespace SkyClimber
{
    /// <summary>Kamera prati igrača po visini; boja neba se menja na svakoj kontrolnoj tački (zastavici).</summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public float smoothTime = 0.2f;
        public float lookAhead = 1.5f;
        public float minY = 5f;
        [Tooltip("Endless: kamera nema gornju granicu.")]
        public float maxY = 100000f;

        [Header("Boja neba")]
        [Tooltip("0 = početak, zatim po jedna boja za svaku zastavicu; posle poslednje boje kreće ispočetka.")]
        public Color[] skyColors =
        {
            new Color(0.53f, 0.79f, 0.96f), // dan – svetlo plavo
            new Color(0.98f, 0.68f, 0.45f), // zalazak – narandžasto
            new Color(0.70f, 0.45f, 0.78f), // sumrak – ljubičasto
            new Color(0.12f, 0.16f, 0.38f), // noć – tamno plavo
        };
        [Tooltip("Koliko sekundi traje prelaz u novu boju.")]
        public float skyTransitionTime = 1.5f;

        Camera cam;
        float velocityY;
        Color skyFrom, skyTo;
        float skyT = 1f;

        void Awake()
        {
            cam = GetComponent<Camera>();
            skyFrom = skyTo = skyColors.Length > 0 ? skyColors[0] : cam.backgroundColor;
            cam.backgroundColor = skyTo;
        }

        void LateUpdate()
        {
            if (skyT < 1f)
            {
                skyT = Mathf.Min(1f, skyT + Time.deltaTime / Mathf.Max(0.01f, skyTransitionTime));
                cam.backgroundColor = Color.Lerp(skyFrom, skyTo, Mathf.SmoothStep(0f, 1f, skyT));
            }

            if (target == null) return;
            float desired = Mathf.Clamp(target.position.y + lookAhead, minY, maxY);
            float y = Mathf.SmoothDamp(transform.position.y, desired, ref velocityY, smoothTime);
            transform.position = new Vector3(transform.position.x, y, transform.position.z);
        }

        /// <summary>Prelaz neba na boju za datu kontrolnu tačku.</summary>
        public void SetSkyStage(int stage)
        {
            if (skyColors.Length == 0) return;
            skyFrom = cam.backgroundColor;
            skyTo = skyColors[Mathf.Abs(stage) % skyColors.Length]; // boje se smenjuju u krug
            skyT = 0f;
        }

        public void Snap()
        {
            if (target == null) return;
            float y = Mathf.Clamp(target.position.y + lookAhead, minY, maxY);
            transform.position = new Vector3(transform.position.x, y, transform.position.z);
            velocityY = 0f;
        }
    }
}
