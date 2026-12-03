using UnityEngine;

namespace SkyClimber
{
    /// <summary>Kontrolna tačka: kad igrač prođe pored zastavice, tu se vraća posle pada.</summary>
    public class Checkpoint : MonoBehaviour
    {
        public int index = 1;
        public SpriteRenderer flag;
        public Color activeColor = new Color(0.2f, 0.85f, 0.3f);

        bool activated;

        public Vector3 SpawnPoint => transform.position + Vector3.up * 0.6f;

        void OnTriggerEnter2D(Collider2D other)
        {
            if (activated || other.GetComponent<PlayerController>() == null) return;
            activated = true;
            if (flag != null) flag.color = activeColor;
            if (GameManager.Instance != null) GameManager.Instance.SetCheckpoint(this);
        }
    }
}
