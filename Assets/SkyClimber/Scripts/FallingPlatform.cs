using System.Collections;
using UnityEngine;

namespace SkyClimber
{
    /// <summary>
    /// Platforma koja se zatrese i padne kratko vreme nakon što igrač stane na nju, pa se vrati.
    /// </summary>
    public class FallingPlatform : MonoBehaviour
    {
        public float delay = 0.6f;
        public float respawnTime = 3f;
        public Color warningColor = new Color(0.9f, 0.25f, 0.2f);

        SpriteRenderer[] renderers;
        Color[] startColors;
        Collider2D col;
        Vector3 startPos;
        bool triggered;

        void Awake()
        {
            CollectRenderers();
            col = GetComponent<Collider2D>();
            startPos = transform.position;
        }

        void CollectRenderers()
        {
            renderers = GetComponentsInChildren<SpriteRenderer>();
            startColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) startColors[i] = renderers[i].color;
        }

        public void Trigger()
        {
            if (triggered) return;
            triggered = true;
            CollectRenderers(); // ukras (žbunovi, lijane) se dodaje posle Awake, pa ga ovde uključujemo
            StartCoroutine(FallRoutine());
        }

        IEnumerator FallRoutine()
        {
            float t = 0f;
            while (t < delay)
            {
                t += Time.deltaTime;
                transform.position = startPos + (Vector3)(Random.insideUnitCircle * 0.05f);
                for (int i = 0; i < renderers.Length; i++)
                    renderers[i].color = Color.Lerp(startColors[i], warningColor, t / delay);
                yield return null;
            }

            col.enabled = false;
            float fallSpeed = 0f;
            float fallTime = 0f;
            while (fallTime < 1.2f)
            {
                fallTime += Time.deltaTime;
                fallSpeed += 25f * Time.deltaTime;
                transform.position += Vector3.down * (fallSpeed * Time.deltaTime);
                for (int i = 0; i < renderers.Length; i++)
                {
                    var c = renderers[i].color;
                    c.a = 1f - fallTime / 1.2f;
                    renderers[i].color = c;
                }
                yield return null;
            }

            yield return new WaitForSeconds(respawnTime);
            transform.position = startPos;
            for (int i = 0; i < renderers.Length; i++) renderers[i].color = startColors[i];
            col.enabled = true;
            triggered = false;
        }
    }
}
