using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SkyClimber.EditorTools
{
    /// <summary>
    /// Pravi celu scenu "SkyClimber" (sprajtove, platforme, prepreke, kontrolne tačke, kameru).
    /// Meni: Sky Climber > Build Level.
    /// </summary>
    [InitializeOnLoad]
    public static class LevelBuilder
    {
        // Ako scena još ne postoji (prvo otvaranje projekta), napravi je automatski.
        static LevelBuilder()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += () =>
            {
                if (File.Exists(ScenePath) || EditorApplication.isPlayingOrWillChangePlaymode) return;
                for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                    if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                    {
                        Debug.Log("[SkyClimber] Sačuvaj trenutnu scenu pa pokreni Sky Climber > Build Level.");
                        return;
                    }
                Build();
            };
        }

        const string ArtDir = "Assets/SkyClimber/Art";
        const string ScenePath = "Assets/Scenes/SkyClimber.unity";
        const string UnlitMatPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        static Sprite square, circle, triangle;
        static Material spriteMat;
        static Transform levelRoot;

        static readonly Color Stone = new Color(0.42f, 0.33f, 0.28f);
        static readonly Color Grass = new Color(0.36f, 0.75f, 0.32f);
        static readonly Color MovingColor = new Color(0.25f, 0.5f, 0.9f);
        static readonly Color MovingTop = new Color(0.55f, 0.8f, 1f);
        static readonly Color FallingColor = new Color(0.9f, 0.6f, 0.2f);
        static readonly Color FallingTop = new Color(1f, 0.82f, 0.45f);
        static readonly Color Gold = new Color(1f, 0.8f, 0.15f);
        static readonly Color Metal = new Color(0.7f, 0.72f, 0.78f);

        [MenuItem("Sky Climber/Build Level")]
        public static void BuildMenu()
        {
            Build();
            EditorUtility.DisplayDialog("Sky Climber", "Scena je napravljena: " + ScenePath + "\nPritisni Play.", "OK");
        }

        // Za pokretanje iz komandne linije: Unity -batchmode -executeMethod SkyClimber.EditorTools.LevelBuilder.BuildFromCommandLine
        public static void BuildFromCommandLine()
        {
            try
            {
                Build();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        public static void Build()
        {
            Directory.CreateDirectory(ArtDir);
            square = MakeSprite("Square", (x, y, s) => 1f);
            circle = MakeSprite("Circle", (x, y, s) =>
            {
                float c = s / 2f, d = Mathf.Sqrt((x + 0.5f - c) * (x + 0.5f - c) + (y + 0.5f - c) * (y + 0.5f - c));
                return Mathf.Clamp01(c - d);
            });
            triangle = MakeSprite("Triangle", (x, y, s) =>
            {
                float half = (1f - (y + 0.5f) / s) * s / 2f;
                return Mathf.Clamp01(half - Mathf.Abs(x + 0.5f - s / 2f) + 0.5f);
            });
            spriteMat = AssetDatabase.LoadAssetAtPath<Material>(UnlitMatPath);
            if (spriteMat == null) Debug.LogWarning("Sprite-Unlit-Default nije pronađen, koristi se podrazumevani materijal.");

            var noFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(ArtDir + "/NoFriction.physicsMaterial2D");
            if (noFriction == null)
            {
                noFriction = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
                AssetDatabase.CreateAsset(noFriction, ArtDir + "/NoFriction.physicsMaterial2D");
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            levelRoot = new GameObject("Level").transform;

            BuildLevel();
            Decorate();

            // Igrač
            var start = new GameObject("PlayerStart").transform;
            start.position = new Vector3(0f, 0.6f, 0f);
            var player = BuildPlayer(start.position, noFriction);

            // Kamera
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = new Vector3(0f, 5f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.53f, 0.79f, 0.96f);
            camGo.AddComponent<AudioListener>();
            var follow = camGo.AddComponent<CameraFollow>();
            follow.target = player.transform;

            // Game manager
            var gm = new GameObject("GameManager").AddComponent<GameManager>();
            gm.player = player;
            gm.cameraFollow = follow;
            gm.startPoint = start;
            gm.finishHeight = 66.5f;

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[SkyClimber] Scena napravljena: " + ScenePath);
        }

        // ---------------------------------------------------------------- nivo

        static void BuildLevel()
        {
            // Zidovi i tlo
            Box("WallLeft", levelRoot, new Vector2(-8.75f, 38f), new Vector2(1.5f, 86f), new Color(0.3f, 0.25f, 0.22f), 1).AddComponent<BoxCollider2D>();
            Box("WallRight", levelRoot, new Vector2(8.75f, 38f), new Vector2(1.5f, 86f), new Color(0.3f, 0.25f, 0.22f), 1).AddComponent<BoxCollider2D>();
            var ground = Box("Ground", levelRoot, new Vector2(0f, -1f), new Vector2(16f, 2f), Stone, 1);
            ground.AddComponent<BoxCollider2D>();
            Child(ground, "Grass", new Vector2(0f, 0.45f), new Vector2(1f, 0.1f), Grass, 2);

            // Deo 1: statične platforme
            var s1 = Section("1 - Staticne platforme");
            Platform(s1, -4f, 2.5f, 3f);
            Platform(s1, 1f, 5f, 3f);
            Platform(s1, 5f, 7.5f, 2.5f);
            Platform(s1, 0.5f, 10f, 3f);
            Platform(s1, -4.5f, 12.5f, 3f);
            Platform(s1, 0f, 15f, 5f);
            CheckpointAt(s1, new Vector2(0f, 15f), 1);

            // Deo 2: pokretne platforme, šiljci, platforme koje padaju
            var s2 = Section("2 - Pokretne platforme");
            Moving(s2, -4f, 17.5f, 2.5f, new Vector2(8f, 0f), 2.5f);
            Platform(s2, 5.5f, 20f, 3f);
            Spikes(s2, 6.5f, 20f, 2);
            Moving(s2, 0.5f, 20f, 2.5f, new Vector2(0f, 5f), 2f);
            Platform(s2, -5f, 27f, 3f);
            Falling(s2, -1f, 29.5f, 2.5f);
            Falling(s2, 3.5f, 32f, 2.5f);
            Platform(s2, 0f, 34.5f, 5f);
            CheckpointAt(s2, new Vector2(0f, 34.5f), 2);

            // Deo 3: testere
            var s3 = Section("3 - Testere");
            Platform(s3, -4.5f, 37f, 3f);
            Platform(s3, 0f, 39.5f, 3.5f);
            Saw(s3, new Vector2(-1.4f, 40.1f), 0.45f, new Vector2(2.8f, 0f), 2f);
            Platform(s3, 5f, 42f, 2.5f);
            Saw(s3, new Vector2(2.5f, 42.5f), 0.6f, new Vector2(0f, 4f), 1.6f);
            Platform(s3, 0f, 44.5f, 2.5f);
            Moving(s3, -5.5f, 47f, 2.5f, new Vector2(4f, 0f), 2f);
            Platform(s3, -5.5f, 49.5f, 2.5f);
            Platform(s3, 0.5f, 52f, 4f);
            CheckpointAt(s3, new Vector2(0.5f, 52f), 3);

            // Deo 4: sve zajedno + završna platforma
            var s4 = Section("4 - Finale");
            Moving(s4, 5f, 52f, 2.5f, new Vector2(0f, 4.5f), 1.8f);
            Platform(s4, 0.5f, 59f, 4f);
            Spikes(s4, -1f, 59f, 2);
            Platform(s4, -4f, 61.5f, 2.5f);
            Moving(s4, -4.5f, 64f, 2.5f, new Vector2(9f, 0f), 2.5f);
            Finish(s4, 0f, 66.5f, 5f);
        }

        static Transform Section(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(levelRoot, false);
            return t;
        }

        static GameObject PlatformBody(Transform parent, string name, float x, float topY, float width, Color body, Color top)
        {
            var go = Box(name, parent, new Vector2(x, topY - 0.25f), new Vector2(width, 0.5f), body, 1);
            go.AddComponent<BoxCollider2D>();
            Child(go, "Top", new Vector2(0f, 0.4f), new Vector2(1f, 0.2f), top, 2);
            return go;
        }

        static void Platform(Transform p, float x, float topY, float width) =>
            PlatformBody(p, "Platform", x, topY, width, Stone, Grass);

        static void Moving(Transform p, float x, float topY, float width, Vector2 offset, float speed)
        {
            var go = PlatformBody(p, "MovingPlatform", x, topY, width, MovingColor, MovingTop);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var mp = go.AddComponent<MovingPlatform>();
            mp.offset = offset;
            mp.speed = speed;
        }

        static void Falling(Transform p, float x, float topY, float width)
        {
            var go = PlatformBody(p, "FallingPlatform", x, topY, width, FallingColor, FallingTop);
            go.AddComponent<FallingPlatform>();
        }

        static void Spikes(Transform p, float centerX, float topY, int count)
        {
            var go = new GameObject("Spikes");
            go.transform.SetParent(p, false);
            go.transform.position = new Vector3(centerX, topY, 0f);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(count * 0.5f - 0.1f, 0.3f);
            col.offset = new Vector2(0f, 0.15f);
            go.AddComponent<Hazard>();
            for (int i = 0; i < count; i++)
            {
                float lx = (i - (count - 1) / 2f) * 0.5f;
                Box("Spike", go.transform, new Vector2(centerX + lx, topY + 0.25f), new Vector2(0.5f, 0.5f), Metal, 3, triangle);
            }
        }

        static void Saw(Transform p, Vector2 pos, float radius, Vector2 offset, float speed)
        {
            var go = new GameObject("Saw");
            go.transform.SetParent(p, false);
            go.transform.position = pos;
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = radius * 0.85f;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            go.AddComponent<Hazard>();
            if (offset != Vector2.zero)
            {
                var mp = go.AddComponent<MovingPlatform>();
                mp.offset = offset;
                mp.speed = speed;
                mp.pauseTime = 0.1f;
            }

            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            visual.AddComponent<Rotator>().degreesPerSecond = -400f;
            float d = radius * 2f;
            var t1 = Box("Teeth", visual.transform, pos, new Vector2(d * 0.82f, d * 0.82f), new Color(0.35f, 0.35f, 0.4f), 4);
            var t2 = Box("Teeth", visual.transform, pos, new Vector2(d * 0.82f, d * 0.82f), new Color(0.35f, 0.35f, 0.4f), 4);
            t2.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
            Box("Blade", visual.transform, pos, new Vector2(d * 0.85f, d * 0.85f), Metal, 5, circle);
            Box("Hub", visual.transform, pos, new Vector2(d * 0.25f, d * 0.25f), new Color(0.3f, 0.3f, 0.3f), 6, circle);
        }

        static void CheckpointAt(Transform p, Vector2 pos, int index)
        {
            var go = new GameObject("Checkpoint " + index);
            go.transform.SetParent(p, false);
            go.transform.position = pos;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.5f, 2.5f);
            col.offset = new Vector2(0f, 1.25f);
            var cp = go.AddComponent<Checkpoint>();
            cp.index = index;
            Box("Pole", go.transform, pos + new Vector2(0f, 0.8f), new Vector2(0.1f, 1.6f), Color.white, 3);
            var flag = Box("Flag", go.transform, pos + new Vector2(0.35f, 1.4f), new Vector2(0.6f, 0.4f), new Color(0.9f, 0.2f, 0.2f), 3);
            cp.flag = flag.GetComponent<SpriteRenderer>();
        }

        static void Finish(Transform p, float x, float topY, float width)
        {
            PlatformBody(p, "FinishPlatform", x, topY, width, new Color(0.85f, 0.65f, 0.1f), Gold);
            var go = new GameObject("FinishZone");
            go.transform.SetParent(p, false);
            go.transform.position = new Vector3(x, topY, 0f);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(width - 0.4f, 1.5f);
            col.offset = new Vector2(0f, 0.75f);
            go.AddComponent<FinishZone>();
            Box("Pole", go.transform, new Vector2(x + 1.5f, topY + 1.25f), new Vector2(0.12f, 2.5f), Color.white, 3);
            Box("Flag", go.transform, new Vector2(x + 2f, topY + 2.2f), new Vector2(0.9f, 0.6f), Gold, 3);
            Box("Star", go.transform, new Vector2(x - 1.2f, topY + 0.8f), new Vector2(0.9f, 0.9f), Gold, 3, triangle);
        }

        static void Decorate()
        {
            var deco = new GameObject("Clouds").transform;
            var rnd = new System.Random(7);
            for (int i = 0; i < 28; i++)
            {
                float x = (float)(rnd.NextDouble() * 24 - 12);
                float y = (float)(rnd.NextDouble() * 80 - 2);
                var cloud = new GameObject("Cloud").transform;
                cloud.SetParent(deco, false);
                float size = 0.8f + (float)rnd.NextDouble() * 1.2f;
                var c = new Color(1f, 1f, 1f, 0.35f + (float)rnd.NextDouble() * 0.3f);
                Box("Puff", cloud, new Vector2(x, y), new Vector2(size * 2f, size), c, -10, circle);
                Box("Puff", cloud, new Vector2(x - size * 0.8f, y - size * 0.15f), new Vector2(size * 1.4f, size * 0.8f), c, -10, circle);
                Box("Puff", cloud, new Vector2(x + size * 0.8f, y - size * 0.15f), new Vector2(size * 1.4f, size * 0.8f), c, -10, circle);
            }
        }

        static PlayerController BuildPlayer(Vector3 pos, PhysicsMaterial2D mat)
        {
            var go = new GameObject("Player");
            go.transform.position = pos;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3.2f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.sharedMaterial = mat;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.8f, 0.9f);
            col.sharedMaterial = mat;

            Box("Body", go.transform, (Vector2)pos, new Vector2(0.8f, 0.9f), new Color(0.95f, 0.35f, 0.45f), 10);
            var eyes = new GameObject("Eyes").transform;
            eyes.SetParent(go.transform, false);
            eyes.localPosition = new Vector3(0.12f, 0.15f, 0f);
            Box("EyeL", eyes, (Vector2)eyes.position + new Vector2(-0.14f, 0f), new Vector2(0.16f, 0.22f), Color.white, 11);
            Box("EyeR", eyes, (Vector2)eyes.position + new Vector2(0.14f, 0f), new Vector2(0.16f, 0.22f), Color.white, 11);
            Box("PupilL", eyes, (Vector2)eyes.position + new Vector2(-0.11f, -0.02f), new Vector2(0.08f, 0.12f), Color.black, 12);
            Box("PupilR", eyes, (Vector2)eyes.position + new Vector2(0.17f, -0.02f), new Vector2(0.08f, 0.12f), Color.black, 12);

            var pc = go.AddComponent<PlayerController>();
            pc.eyes = eyes;
            return pc;
        }

        // ---------------------------------------------------------------- pomoćne

        static GameObject Box(string name, Transform parent, Vector2 worldPos, Vector2 size, Color color, int order, Sprite sprite = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite != null ? sprite : square;
            sr.color = color;
            sr.sortingOrder = order;
            if (spriteMat != null) sr.sharedMaterial = spriteMat;
            return go;
        }

        // Dete u lokalnim koordinatama roditelja (roditelj je skaliran na veličinu platforme)
        static void Child(GameObject parent, string name, Vector2 localPos, Vector2 localScale, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(localScale.x, localScale.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = color;
            sr.sortingOrder = order;
            if (spriteMat != null) sr.sharedMaterial = spriteMat;
        }

        static Sprite MakeSprite(string name, Func<int, int, int, float> alpha)
        {
            string path = $"{ArtDir}/{name}.png";
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha(x, y, size)));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            var ts = new TextureImporterSettings();
            imp.ReadTextureSettings(ts);
            ts.spriteMeshType = SpriteMeshType.FullRect;
            ts.spritePixelsPerUnit = size;
            ts.spriteAlignment = (int)SpriteAlignment.Center;
            imp.SetTextureSettings(ts);
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Bilinear;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
