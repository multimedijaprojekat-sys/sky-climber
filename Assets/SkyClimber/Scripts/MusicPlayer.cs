using UnityEngine;

namespace SkyClimber
{
    /// <summary>
    /// Muzika u pozadini: Resources/Audio/music (.wav, .mp3 ili .ogg), vrti se u krug.
    /// Pravi se sama pri pokretanju igre i ostaje i kada se scena ponovo učita (R / Nova igra),
    /// pa muzika ne kreće iz početka. Jačina se menja u meniju i pamti (PlayerPrefs).
    /// </summary>
    public class MusicPlayer : MonoBehaviour
    {
        const string VolumeKey = "SkyClimber_MusicVolume";
        const float DefaultVolume = 0.3f;

        static MusicPlayer instance;
        AudioSource source;

        public static float Volume
        {
            get => PlayerPrefs.GetFloat(VolumeKey, DefaultVolume);
            set
            {
                PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value));
                if (instance != null) instance.source.volume = Mathf.Clamp01(value);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (instance != null) return;
            var clip = Resources.Load<AudioClip>("Audio/music");
            if (clip == null) return; // nema fajla = nema muzike

            var go = new GameObject("Music");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<MusicPlayer>();
            var s = instance.source = go.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.ignoreListenerPause = true; // svira i dok je igra pauzirana (meni)
            s.volume = Volume;
            s.Play();
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
