using UnityEngine;

namespace SkyClimber
{
    /// <summary>
    /// Ukras (žbunovi, lijane) se dodaje tek u Start(), kada je generator već postavio
    /// šiljke i testere, da se ukras ne bi stavio preko njih.
    /// </summary>
    public class PlatformDecor : MonoBehaviour
    {
        void Start()
        {
            PlatformSkin.Decorate(gameObject);
            Destroy(this);
        }
    }
}
