using UnityEngine;

namespace SkyClimber
{
    /// <summary>Prepreka (šiljci, testere): dodir vraća igrača na kontrolnu tačku.</summary>
    public class Hazard : MonoBehaviour
    {
        void OnTriggerEnter2D(Collider2D other) => Hit(other);
        void OnTriggerStay2D(Collider2D other) => Hit(other);
        void OnCollisionEnter2D(Collision2D collision) => Hit(collision.collider);

        static void Hit(Collider2D other)
        {
            if (other.GetComponent<PlayerController>() != null && GameManager.Instance != null)
                GameManager.Instance.KillPlayer("Ouch! Prepreka!");
        }
    }
}
