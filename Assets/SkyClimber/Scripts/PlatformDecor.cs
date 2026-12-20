using UnityEngine;

namespace SkyClimber
{
    public class PlatformDecor : MonoBehaviour
    {
        void Start()
        {
            PlatformSkin.Decorate(gameObject);
            Destroy(this);
        }
    }
}
