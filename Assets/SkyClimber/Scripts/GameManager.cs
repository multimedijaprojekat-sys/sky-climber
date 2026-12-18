using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SkyClimber
{
    /// <summary>
    /// Endless režim: nema kraja, cilj je popeti se što više.
    /// Životi, kontrolne tačke, pad, visina/rekord, skor i HUD.
    /// Pad ispod poslednje kontrolne tačke = gubi se život i vraća se na tačku.
    /// Kad nestane života, igra je gotova (R = nova igra).
    /// Skor = 1 poen po metru penjanja (najveća dostignuta visina) + 5 poena za svaku uhvaćenu muvu.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public PlayerController player;
        public CameraFollow cameraFollow;
        public Transform startPoint;
        public int maxLives = 3;
        [Tooltip("Koliko ispod kontrolne tačke igrač sme da padne pre nego što se vrati.")]
        public float fallLimit = 7f;

        const string BestScoreKey = "SkyClimber_BestScore";
        const float PopupDuration = 1.2f;
        const float PlayerHalfHeight = 0.45f;

        int lives;
        int checkpointIndex;
        Vector3 respawnPoint;
        float checkpointY;
        float startY;
        float timer;
        float maxHeight;
        bool gameOver, respawning;
        int flyPoints;
        int bestScore;
        string message;
        float messageTimer;
        GUIStyle hudStyle, bigStyle, smallStyle, boxStyle, popupStyle, barLabelStyle;

        // Plutajući "+5" iznad uhvaćene muve
        struct Popup { public Vector3 worldPos; public string text; public float time; }
        readonly List<Popup> popups = new List<Popup>();

        public bool IsPlaying => !gameOver;
        /// <summary>Ukupan skor: metri (najveća visina) + poeni od muva.</summary>
        public int Score => Mathf.FloorToInt(maxHeight) + flyPoints;
        public int CheckpointIndex => checkpointIndex;
        public float CheckpointY => checkpointY;

        void Awake()
        {
            Instance = this;
            lives = maxLives;
            respawnPoint = startPoint != null ? startPoint.position : player.transform.position;
            checkpointY = respawnPoint.y;
            startY = respawnPoint.y;
            bestScore = PlayerPrefs.GetInt(BestScoreKey, 0);
            ShowMessage("Penji se što više možeš!", 3f);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.rKey.wasPressedThisFrame && !GameMenu.IsOpen) RestartGame();

            if (messageTimer > 0f) messageTimer -= Time.deltaTime;
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                var p = popups[i];
                p.time += Time.deltaTime;
                if (p.time > PopupDuration) popups.RemoveAt(i); else popups[i] = p;
            }
            if (gameOver) return;

            timer += Time.deltaTime;
            float h = player.transform.position.y - startY;
            if (h > maxHeight) maxHeight = h;

            if (!respawning && player.transform.position.y < checkpointY - fallLimit)
                KillPlayer("Pao si!");
        }

        public void KillPlayer(string reason)
        {
            if (gameOver || respawning) return;
            lives--;
            SaveBest();
            if (lives <= 0)
            {
                gameOver = true;
                player.ControlsEnabled = false;
                player.gameObject.SetActive(false);
                return;
            }
            StartCoroutine(RespawnRoutine(reason));
        }

        IEnumerator RespawnRoutine(string reason)
        {
            respawning = true;
            player.ControlsEnabled = false;
            ShowMessage(reason + (checkpointIndex > 0 ? " Nazad na kontrolnu tačku." : " Nazad na početak."), 1.5f);
            yield return new WaitForSeconds(0.5f);
            player.Respawn(respawnPoint);
            cameraFollow.Snap();
            player.ControlsEnabled = true;
            respawning = false;
        }

        public void SetCheckpoint(Checkpoint cp)
        {
            if (cp.index <= checkpointIndex) return;
            checkpointIndex = cp.index;
            respawnPoint = cp.SpawnPoint;
            checkpointY = cp.transform.position.y;
            ShowMessage($"Kontrolna tačka {cp.index} sačuvana!", 2f);
            if (cameraFollow != null) cameraFollow.SetSkyStage(cp.index);
        }

        public void AddScore(int amount, Vector3 worldPos, string text = null)
        {
            if (!IsPlaying) return;
            flyPoints += amount;
            popups.Add(new Popup { worldPos = worldPos, text = text ?? "+" + amount, time = 0f });
        }

        void SaveBest()
        {
            if (Score > bestScore)
            {
                bestScore = Score;
                PlayerPrefs.SetInt(BestScoreKey, bestScore);
                PlayerPrefs.Save();
            }
        }

        public void RestartGame()
        {
            SaveBest();
            GameMenu.SkipNextMainMenu(); // nova igra kreće odmah, bez glavnog menija
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void ShowMessage(string text, float seconds)
        {
            message = text;
            messageTimer = seconds;
        }

        // Najbliža sledeća zastavica iznad poslednje dostignute
        Checkpoint NextCheckpoint()
        {
            Checkpoint best = null;
            foreach (var cp in Checkpoint.All)
            {
                if (cp == null || cp.index <= checkpointIndex) continue;
                if (best == null || cp.index < best.index) best = cp;
            }
            return best;
        }

        void DrawPopups(float scale)
        {
            var cam = cameraFollow != null ? cameraFollow.GetComponent<Camera>() : Camera.main;
            if (cam == null) return;
            foreach (var p in popups)
            {
                float u = p.time / PopupDuration;
                Vector3 sp = cam.WorldToScreenPoint(p.worldPos + Vector3.up * (0.3f + u * 1.5f));
                float x = sp.x / scale, y = (Screen.height - sp.y) / scale;
                float size = 1f + 0.3f * Mathf.Sin(Mathf.Min(1f, u * 4f) * Mathf.PI); // malo "iskoči"
                popupStyle.fontSize = Mathf.RoundToInt(40 * size);
                GUI.color = new Color(0f, 0f, 0f, 0.6f * (1f - u));               // senka
                GUI.Label(new Rect(x - 118, y - 28, 240, 60), p.text, popupStyle);
                GUI.color = new Color(1f, 0.9f, 0.25f, 1f - u * u);
                GUI.Label(new Rect(x - 120, y - 30, 240, 60), p.text, popupStyle);
            }
            GUI.color = Color.white;
        }

        static string FormatTime(float t) => $"{(int)(t / 60f):00}:{t % 60f:00.0}";

        void OnGUI()
        {
            if (hudStyle == null)
            {
                hudStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
                hudStyle.normal.textColor = Color.white;
                bigStyle = new GUIStyle(hudStyle) { fontSize = 56, alignment = TextAnchor.MiddleCenter };
                smallStyle = new GUIStyle(hudStyle) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
                boxStyle = new GUIStyle(GUI.skin.box);
                popupStyle = new GUIStyle(hudStyle) { fontSize = 40, alignment = TextAnchor.MiddleCenter };
                barLabelStyle = new GUIStyle(hudStyle) { fontSize = 18, alignment = TextAnchor.MiddleRight };
            }

            float scale = Screen.height / 720f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float w = Screen.width / scale, h = 720f;

            // HUD
            GUI.Box(new Rect(10, 10, 300, 150), GUIContent.none, boxStyle);
            GUI.color = new Color(1f, 0.9f, 0.3f);
            GUI.Label(new Rect(22, 16, 290, 30), $"Skor: {Score}", hudStyle);
            GUI.color = Color.white;
            GUI.Label(new Rect(22, 44, 290, 30), $"Rekord: {Mathf.Max(Score, bestScore)}", hudStyle);
            GUI.Label(new Rect(22, 72, 290, 30), $"Životi: {Mathf.Max(0, lives)} / {maxLives}", hudStyle);
            GUI.Label(new Rect(22, 100, 290, 30), $"Vreme: {FormatTime(timer)}", hudStyle);
            GUI.Label(new Rect(22, 128, 290, 30), $"Zastavice: {checkpointIndex}", hudStyle);

            DrawPopups(scale);

            // Traka sa strane: koliko je ostalo do sledeće zastavice
            var next = NextCheckpoint();
            float progress = 0f, remaining = 0f;
            if (next != null)
            {
                float feet = player.transform.position.y - PlayerHalfHeight;
                float from = checkpointIndex > 0 ? checkpointY : startY - PlayerHalfHeight;
                float to = next.transform.position.y;
                progress = Mathf.Clamp01((feet - from) / Mathf.Max(0.01f, to - from));
                remaining = Mathf.Max(0f, to - feet);
            }
            GUI.Label(new Rect(w - 260, 28, 240, 30), next != null ? $"Do zastavice: {remaining:0.0} m" : "Do zastavice: —", barLabelStyle);
            GUI.Box(new Rect(w - 40, 60, 20, 400), GUIContent.none);
            GUI.color = new Color(0.3f, 0.9f, 0.4f);
            GUI.DrawTexture(new Rect(w - 37, 60 + 397 * (1f - progress), 14, 397 * progress), Texture2D.whiteTexture);
            GUI.color = new Color(0.9f, 0.2f, 0.2f);
            GUI.DrawTexture(new Rect(w - 44, 52, 28, 8), Texture2D.whiteTexture); // "zastavica" na vrhu trake
            GUI.color = Color.white;

            GUI.Label(new Rect(0, h - 40, w, 30), "A - levo    D - desno    SPACE - skok    DESNI KLIK - uhvati muvu    R - ispočetka    ESC - pauza", smallStyle);

            if (messageTimer > 0f && !gameOver)
                GUI.Label(new Rect(0, 180, w, 40), message, smallStyle);

            if (gameOver)
            {
                GUI.color = new Color(0f, 0f, 0f, 0.6f);
                GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(0, h / 2 - 120, w, 80), "KRAJ IGRE", bigStyle);
                GUI.Label(new Rect(0, h / 2 - 20, w, 40),
                    $"Skor: {Score} (rekord {Mathf.Max(Score, bestScore)})   Zastavice: {checkpointIndex}   Vreme: {FormatTime(timer)}", smallStyle);
                GUI.Label(new Rect(0, h / 2 + 30, w, 40), "Pritisni R za novu igru", smallStyle);
            }
        }
    }
}
