using UnityEngine;

namespace SkyClimber
{
    /// <summary>Kamera prati igrača po visini; nebo tamni što se više penje.</summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public float smoothTime = 0.2f;
        public float lookAhead = 1.5f;
        public float minY = 5f;
        public float maxY = 70f;

        [Header("Boja neba")]
        public Color lowSky = new Color(0.53f, 0.79f, 0.96f);
        public Color highSky = new Color(0.12f, 0.16f, 0.38f);
        public float skyTopHeight = 70f;

        Camera cam;
        float velocityY;

        void Awake() => cam = GetComponent<Camera>();

        void LateUpdate()
        {
            if (target == null) return;
            float desired = Mathf.Clamp(target.position.y + lookAhead, minY, maxY);
            float y = Mathf.SmoothDamp(transform.position.y, desired, ref velocityY, smoothTime);
            transform.position = new Vector3(transform.position.x, y, transform.position.z);
            cam.backgroundColor = Color.Lerp(lowSky, highSky, Mathf.Clamp01(y / skyTopHeight));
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
