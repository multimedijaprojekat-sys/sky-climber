using UnityEngine;

namespace SkyClimber
{
    /// <summary>Završna platforma: dolaskom ovde igra je pređena.</summary>
    public class FinishZone : MonoBehaviour
    {
        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<PlayerController>() != null && GameManager.Instance != null)
                GameManager.Instance.Win();
        }
    }
}
