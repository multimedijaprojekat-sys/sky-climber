using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SkyClimber
{
    /// <summary>
    /// Životi, kontrolne tačke, pad, pobeda, visina/rekord i HUD.
    /// Pad ispod poslednje kontrolne tačke = gubi se život i vraća se na tačku.
    /// Kad nestane života, igra počinje ispočetka.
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
        public float finishHeight = 66.5f;

        const string BestKey = "SkyClimber_BestHeight";
        const string BestTimeKey = "SkyClimber_BestTime";

        int lives;
        int checkpointIndex;
        Vector3 respawnPoint;
        float checkpointY;
        float startY;
        float timer;
        float maxHeight;
        float bestHeight;
        bool won, gameOver, respawning;
        string message;
        float messageTimer;
        GUIStyle hudStyle, bigStyle, smallStyle, boxStyle;

        void Awake()
        {
            Instance = this;
            lives = maxLives;
            respawnPoint = startPoint != null ? startPoint.position : player.transform.position;
            checkpointY = respawnPoint.y;
            startY = respawnPoint.y;
            bestHeight = PlayerPrefs.GetFloat(BestKey, 0f);
            ShowMessage("Popni se do zlatne platforme na vrhu!", 3f);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.rKey.wasPressedThisFrame) RestartGame();

            if (messageTimer > 0f) messageTimer -= Time.deltaTime;
            if (won || gameOver) return;

            timer += Time.deltaTime;
            float h = player.transform.position.y - startY;
            if (h > maxHeight) maxHeight = h;

            if (!respawning && player.transform.position.y < checkpointY - fallLimit)
                KillPlayer("Pao si!");
        }

        public void KillPlayer(string reason)
        {
            if (won || gameOver || respawning) return;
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
        }

        public void Win()
        {
            if (won || gameOver) return;
            won = true;
            maxHeight = Mathf.Max(maxHeight, finishHeight - startY);
            player.ControlsEnabled = false;
            SaveBest();
            float bestTime = PlayerPrefs.GetFloat(BestTimeKey, 0f);
            if (bestTime <= 0f || timer < bestTime) PlayerPrefs.SetFloat(BestTimeKey, timer);
            PlayerPrefs.Save();
        }

        void SaveBest()
        {
            if (maxHeight > bestHeight)
            {
                bestHeight = maxHeight;
                PlayerPrefs.SetFloat(BestKey, bestHeight);
                PlayerPrefs.Save();
            }
        }

        public void RestartGame()
        {
            SaveBest();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void ShowMessage(string text, float seconds)
        {
            message = text;
            messageTimer = seconds;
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
            }

            float scale = Screen.height / 720f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float w = Screen.width / scale, h = 720f;

            // HUD
            GUI.Box(new Rect(10, 10, 300, 150), GUIContent.none, boxStyle);
            float cur = Mathf.Max(0f, player.transform.position.y - startY);
            GUI.Label(new Rect(22, 16, 290, 30), $"Visina: {cur:0.0} m  (max {maxHeight:0.0})", hudStyle);
            GUI.Label(new Rect(22, 44, 290, 30), $"Rekord: {bestHeight:0.0} m", hudStyle);
            GUI.Label(new Rect(22, 72, 290, 30), $"Životi: {Mathf.Max(0, lives)} / {maxLives}", hudStyle);
            GUI.Label(new Rect(22, 100, 290, 30), $"Vreme: {FormatTime(timer)}", hudStyle);
            GUI.Label(new Rect(22, 128, 290, 30), $"Kontrolna tačka: {checkpointIndex}/3", hudStyle);

            // Napredak do vrha
            float progress = Mathf.Clamp01(cur / (finishHeight - startY));
            GUI.Box(new Rect(w - 40, 60, 20, 400), GUIContent.none);
            GUI.color = new Color(1f, 0.84f, 0.2f);
            GUI.DrawTexture(new Rect(w - 37, 60 + 397 * (1f - progress), 14, 397 * progress), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUI.Label(new Rect(0, h - 40, w, 30), "A - levo    D - desno    SPACE - skok    R - ispočetka", smallStyle);

            if (messageTimer > 0f && !won && !gameOver)
                GUI.Label(new Rect(0, 180, w, 40), message, smallStyle);

            if (won || gameOver)
            {
                GUI.color = new Color(0f, 0f, 0f, 0.6f);
                GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(0, h / 2 - 120, w, 80), won ? "POBEDA!" : "KRAJ IGRE", bigStyle);
                string info = won
                    ? $"Stigao si do vrha za {FormatTime(timer)}   (najbolje: {FormatTime(PlayerPrefs.GetFloat(BestTimeKey, timer))})"
                    : $"Ostao si bez života. Najveća visina: {maxHeight:0.0} m";
                GUI.Label(new Rect(0, h / 2 - 20, w, 40), info, smallStyle);
                GUI.Label(new Rect(0, h / 2 + 30, w, 40), "Pritisni R za novu igru", smallStyle);
            }
        }
    }
}
