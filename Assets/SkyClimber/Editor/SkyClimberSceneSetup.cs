using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SkyClimber.EditorTools
{
    /// <summary>
    /// Upisuje žabu (FrogVisual), pozadinu (BackgroundImage), izgled platformi, zidova i testera (PlatformSkin)
    /// i animirane zastavice (Checkpoint) direktno u scenu SkyClimber,
    /// da bi se videle i u Scene prozoru pre pokretanja igre (umesto roze kvadrata i sive mreže).
    /// Pokreće se samo jednom, kada se scena otvori, a može i ručno: meni SkyClimber → Primeni žabu i pozadinu.
    /// </summary>
    [InitializeOnLoad]
    static class SkyClimberSceneSetup
    {
        const string SceneName = "SkyClimber";

        static SkyClimberSceneSetup()
        {
            EditorApplication.delayCall += () => Apply(false);
            EditorSceneManager.sceneOpened += (scene, mode) => Apply(false);
        }

        [MenuItem("SkyClimber/Primeni žabu i pozadinu u scenu")]
        static void ApplyFromMenu() => Apply(true);

        [MenuItem("SkyClimber/Nasumično rasporedi žbunove i lijane ponovo")]
        static void RedecorateFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = SceneManager.GetActiveScene();
            int n = PlatformSkin.SkinAllInScene(true, true);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"SkyClimber: žbunovi i lijane su ponovo raspoređeni na {n} platformi i scena je sačuvana.");
        }

        static bool PlatformSpritesReady()
        {
            var s = Resources.Load<Sprite>("Platforms/platform");
            var tree = Resources.Load<Sprite>("Walls/tree_left");
            return s != null && Mathf.Abs(s.pixelsPerUnit - FrogSpriteImporter.PlatformPixelsPerUnit) < 0.01f
                && (tree == null || Mathf.Abs(tree.pixelsPerUnit - FrogSpriteImporter.WallPixelsPerUnit) < 0.01f);
        }

        static double retryAt;
        static int retries;

        static void ScheduleRetry()
        {
            if (retries++ > 30) return;
            retryAt = EditorApplication.timeSinceStartup + 1.0;
            EditorApplication.update -= PollRetry;
            EditorApplication.update += PollRetry;
        }

        static void PollRetry()
        {
            if (EditorApplication.timeSinceStartup < retryAt) return;
            EditorApplication.update -= PollRetry;
            Apply(false);
        }

        static bool SceneNeedsPlatformSkin()
        {
            foreach (var col in Object.FindObjectsByType<BoxCollider2D>())
            {
                if (PlatformSkin.IsPlatform(col.gameObject) &&
                    (col.transform.Find("Skin") == null || col.transform.Find("Decor") == null))
                    return true;
                if (PlatformSkin.IsWall(col.gameObject) && col.transform.Find("Skin") == null)
                    return true;
            }
            foreach (var hz in Object.FindObjectsByType<Hazard>())
                if (PlatformSkin.IsSaw(hz.gameObject) && hz.transform.Find("Visual/SawSprite") == null
                    && Resources.Load<Sprite>("Saw/saw") != null)
                    return true;
            return false;
        }

        static void Apply(bool manual)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.name != SceneName) return;

            bool changed = false;

            // Oblaci ne idu uz pozadinu sa šumom – briše se ceo objekat "Clouds" iz scene
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name != "Clouds") continue;
                Undo.DestroyObjectImmediate(root);
                changed = true;
            }

            // Platforme: zelena traka + nasumični žbunovi i lijane
            if (manual || SceneNeedsPlatformSkin())
            {
                if (!PlatformSpritesReady())
                {
                    // Slike se još uvoze (pogrešna veličina) – pokušaj ponovo malo kasnije
                    ScheduleRetry();
                    if (manual) Debug.LogWarning("SkyClimber: slike platformi se još uvoze, pokušaj ponovo za par sekundi.");
                }
                else if (PlatformSkin.SkinAllInScene(true) > 0) changed = true;
            }

            // Zastavice: animirana crvena/zelena umesto stare
            foreach (var cp in Object.FindObjectsByType<Checkpoint>())
            {
                if (!manual && cp.transform.Find("FlagAnim") != null) continue;
                var flagSprite = Resources.Load<Sprite>("Flags/flag_red_0");
                if (flagSprite == null) break;
                if (Mathf.Abs(flagSprite.pixelsPerUnit - FrogSpriteImporter.FlagPixelsPerUnit) > 0.01f)
                {
                    ScheduleRetry(); // slike se još uvoze
                    break;
                }
                foreach (var r in cp.GetComponentsInChildren<SpriteRenderer>(true))
                    Undo.RecordObject(r, "Zastavica");
                if (cp.BuildVisual()) changed = true;
            }

            var player = Object.FindAnyObjectByType<PlayerController>();
            if (player != null && (manual || player.transform.Find("Frog") == null))
            {
                var frog = player.GetComponent<FrogVisual>();
                if (frog == null) frog = Undo.AddComponent<FrogVisual>(player.gameObject);
                foreach (var r in player.GetComponentsInChildren<SpriteRenderer>(true))
                    Undo.RecordObject(r, "Žaba");
                bool existed = player.transform.Find("Frog") != null;
                if (frog.BuildVisual())
                {
                    var frogT = player.transform.Find("Frog");
                    if (!existed && frogT != null) Undo.RegisterCreatedObjectUndo(frogT.gameObject, "Žaba");
                    changed = true;
                }
            }

            var cam = Camera.main;
            if (cam != null && (manual || cam.transform.Find("Background") == null))
            {
                var bg = cam.GetComponent<BackgroundImage>();
                if (bg == null) bg = Undo.AddComponent<BackgroundImage>(cam.gameObject);
                bool existed = cam.transform.Find("Background") != null;
                if (bg.Build())
                {
                    var bgT = cam.transform.Find("Background");
                    if (!existed && bgT != null) Undo.RegisterCreatedObjectUndo(bgT.gameObject, "Pozadina");
                    changed = true;
                }
            }

            if (!changed) return;

            bool wasDirty = scene.isDirty;
            EditorSceneManager.MarkSceneDirty(scene);
            if (!wasDirty || manual)
            {
                EditorSceneManager.SaveScene(scene);
                Debug.Log("SkyClimber: žaba, pozadina i platforme su upisane u scenu i scena je sačuvana.");
            }
            else
            {
                Debug.Log("SkyClimber: žaba, pozadina i platforme su upisane u scenu. Sačuvaj scenu (Ctrl+S).");
            }
        }
    }
}
