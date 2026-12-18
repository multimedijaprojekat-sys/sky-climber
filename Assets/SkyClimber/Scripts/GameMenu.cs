using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SkyClimber
{
    /// <summary>
    /// Glavni meni (na početku igre) i pauza (taster Esc).
    /// Crta se preko OnGUI, isto kao skor i životi u GameManager-u.
    /// Dok je meni otvoren, vreme u igri stoji (Time.timeScale = 0), a zvuci su pauzirani (muzika ne).
    /// Sam se dodaje na objekat GameManager kada se scena učita, pa ne treba ništa podešavati u sceni.
    /// </summary>
    public class GameMenu : MonoBehaviour
    {
        /// <summary>Da li je meni otvoren. Tada žaba i muve ne reaguju na tastere i miš.</summary>
        public static bool IsOpen { get; private set; }

        // Posle "Nova igra" (ili R) ide se pravo u igru, bez glavnog menija
        static bool skipMainMenu;
        public static void SkipNextMainMenu() => skipMainMenu = true;

        enum Page { None, Main, Pause, Controls }
        Page page = Page.None;
        Page backPage = Page.Main;

        GUIStyle titleStyle, textStyle, smallStyle, buttonStyle;

        // Dodaje meni na GameManager posle svakog učitavanja scene (i posle R / Nova igra)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            IsOpen = false;
            skipMainMenu = false;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            var gm = Object.FindAnyObjectByType<GameManager>();
            if (gm != null && gm.GetComponent<GameMenu>() == null)
                gm.gameObject.AddComponent<GameMenu>();
        }

        void Start()
        {
            if (skipMainMenu) { skipMainMenu = false; Close(); }
            else Open(Page.Main);
        }

        void OnDestroy()
        {
            // Scena se ponovo učitava: vreme i zvuk moraju da se vrate
            Time.timeScale = 1f;
            AudioListener.pause = false;
            IsOpen = false;
        }

        void Open(Page p)
        {
            page = p;
            IsOpen = true;
            Time.timeScale = 0f;
            AudioListener.pause = true; // muzika ima ignoreListenerPause, pa svira i dalje
        }

        void Close()
        {
            page = Page.None;
            IsOpen = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (page == Page.None) Open(Page.Pause);
                else if (page == Page.Pause) Close();
                else if (page == Page.Controls) page = backPage;
            }
            else if (page == Page.Main && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
            {
                Close();
            }
        }

        void OnGUI()
        {
            if (page == Page.None) return;
            if (titleStyle == null) MakeStyles();

            GUI.depth = -10; // preko HUD-a
            float scale = Screen.height / 720f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float w = Screen.width / scale, h = 720f;

            // Zatamnjenje preko igre
            GUI.color = new Color(0f, 0f, 0f, page == Page.Main ? 0.7f : 0.6f);
            GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float cx = w / 2f;
            float y = 120f;
            switch (page)
            {
                case Page.Main:
                    Title(cx, ref y, "SkyClimber");
                    Text(cx, ref y, "Penji se kroz šumu i hvataj muve jezikom!", smallStyle);
                    Text(cx, ref y, $"Rekord: {PlayerPrefs.GetInt("SkyClimber_BestScore", 0)}", smallStyle);
                    y += 20;
                    if (Button(cx, ref y, "IGRAJ")) Close();
                    if (Button(cx, ref y, "KONTROLE")) { backPage = Page.Main; page = Page.Controls; }
                    MusicSlider(cx, ref y);
                    if (Button(cx, ref y, "IZLAZ")) Quit();
                    break;

                case Page.Pause:
                    Title(cx, ref y, "PAUZA");
                    y += 10;
                    if (Button(cx, ref y, "NASTAVI")) Close();
                    if (Button(cx, ref y, "NOVA IGRA")) NewGame(true);
                    if (Button(cx, ref y, "GLAVNI MENI")) NewGame(false);
                    if (Button(cx, ref y, "KONTROLE")) { backPage = Page.Pause; page = Page.Controls; }
                    MusicSlider(cx, ref y);
                    if (Button(cx, ref y, "IZLAZ")) Quit();
                    break;

                case Page.Controls:
                    Title(cx, ref y, "KONTROLE");
                    Text(cx, ref y, "A / D  -  levo / desno", textStyle);
                    Text(cx, ref y, "SPACE  -  skok", textStyle);
                    Text(cx, ref y, "DESNI KLIK  -  uhvati muvu", textStyle);
                    Text(cx, ref y, "ESC  -  pauza          R  -  nova igra", textStyle);
                    y += 20;
                    if (Button(cx, ref y, "NAZAD")) page = backPage;
                    break;
            }
            GUI.matrix = Matrix4x4.identity;
        }

        void NewGame(bool skipMenu)
        {
            var gm = GameManager.Instance;
            Close();
            if (gm != null) gm.RestartGame();                 // RestartGame zove SkipNextMainMenu()
            else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            skipMainMenu = skipMenu;                          // "Glavni meni" = posle učitavanja pokaži meni
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;  // u Unity-ju samo zaustavi Play
#else
            Application.Quit();
#endif
        }

        // ---------- crtanje ----------

        void MakeStyles()
        {
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 72, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            titleStyle.normal.textColor = new Color(0.55f, 0.9f, 0.35f);
            textStyle = new GUIStyle(GUI.skin.label) { fontSize = 24, alignment = TextAnchor.MiddleCenter };
            textStyle.normal.textColor = Color.white;
            smallStyle = new GUIStyle(textStyle) { fontSize = 20 };
            smallStyle.normal.textColor = new Color(1f, 0.92f, 0.6f);
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 26, fontStyle = FontStyle.Bold };
        }

        void Title(float cx, ref float y, string t)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.Label(new Rect(cx - 400 + 4, y + 4, 800, 90), t, titleStyle); // senka
            GUI.color = Color.white;
            GUI.Label(new Rect(cx - 400, y, 800, 90), t, titleStyle);
            y += 100;
        }

        void Text(float cx, ref float y, string t, GUIStyle s)
        {
            GUI.Label(new Rect(cx - 400, y, 800, 34), t, s);
            y += 36;
        }

        bool Button(float cx, ref float y, string t)
        {
            bool clicked = GUI.Button(new Rect(cx - 150, y, 300, 52), t, buttonStyle);
            y += 64;
            return clicked;
        }

        void MusicSlider(float cx, ref float y)
        {
            GUI.Label(new Rect(cx - 150, y, 300, 28), $"Muzika: {Mathf.RoundToInt(MusicPlayer.Volume * 100)}%", smallStyle);
            float v = GUI.HorizontalSlider(new Rect(cx - 130, y + 32, 260, 20), MusicPlayer.Volume, 0f, 1f);
            if (!Mathf.Approximately(v, MusicPlayer.Volume)) MusicPlayer.Volume = v;
            y += 66;
        }
    }
}
