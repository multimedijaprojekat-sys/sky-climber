using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;
using static SkyClimber.LevelPieces;

namespace SkyClimber.EditorTools
{
    /// <summary>
    /// Pravi scenu "SkyClimber": ručno napravljena prva 3 nivoa + EndlessLevelGenerator
    /// koji iznad njih pravi beskonačan nivo dok se igra.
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

        // Gde se završava ručno napravljen deo (odatle nastavlja EndlessLevelGenerator)
        const float LastTop = 52f, LastX = 0.5f, LastWidth = 4f;
        const int LastCheckpoint = 3;
        const float WallTop = 60f;

        static Transform levelRoot;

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
            var square = MakeSprite("Square", (x, y, s) => 1f);
            var circle = MakeSprite("Circle", (x, y, s) =>
            {
                float c = s / 2f, d = Mathf.Sqrt((x + 0.5f - c) * (x + 0.5f - c) + (y + 0.5f - c) * (y + 0.5f - c));
                return Mathf.Clamp01(c - d);
            });
            var triangle = MakeSprite("Triangle", (x, y, s) =>
            {
                float half = (1f - (y + 0.5f) / s) * s / 2f;
                return Mathf.Clamp01(half - Mathf.Abs(x + 0.5f - s / 2f) + 0.5f);
            });
            var spriteMat = AssetDatabase.LoadAssetAtPath<Material>(UnlitMatPath);
            if (spriteMat == null) Debug.LogWarning("Sprite-Unlit-Default nije pronađen, koristi se podrazumevani materijal.");
            Setup(square, circle, triangle, spriteMat);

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

            // Beskonačni nivo iznad ručno napravljenog dela
            var gen = new GameObject("EndlessLevelGenerator").AddComponent<EndlessLevelGenerator>();
            gen.square = square;
            gen.circle = circle;
            gen.triangle = triangle;
            gen.spriteMaterial = spriteMat;
            gen.player = player.transform;
            gen.startTop = LastTop;
            gen.startX = LastX;
            gen.startWidth = LastWidth;
            gen.firstCheckpointIndex = LastCheckpoint + 1;
            gen.wallsBuiltUpTo = WallTop;

            // Muve (desni klik = +5 poena)
            var flies = new GameObject("FlySpawner").AddComponent<FlySpawner>();
            flies.circleSprite = circle;
            flies.spriteMaterial = spriteMat;

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[SkyClimber] Scena napravljena: " + ScenePath);
        }

        // ---------------------------------------------------------------- nivo

        static void BuildLevel()
        {
            // Zidovi i tlo (iznad WallTop zidove nastavlja EndlessLevelGenerator)
            float wallH = WallTop + 5f;
            Wall(levelRoot, -8.75f, WallTop - wallH / 2f, wallH);
            Wall(levelRoot, 8.75f, WallTop - wallH / 2f, wallH);
            var ground = Box("Ground", levelRoot, new Vector2(0f, -1f), new Vector2(16f, 2f), Stone, 1);
            ground.AddComponent<BoxCollider2D>();
            Child(ground, "Grass", new Vector2(0f, 0.45f), new Vector2(1f, 0.1f), Grass, 2);

            // Nivo 1: statične platforme
            var s1 = Section("1 - Staticne platforme");
            Platform(s1, -4f, 2.5f, 3f);
            Platform(s1, 1f, 5f, 3f);
            Platform(s1, 5f, 7.5f, 2.5f);
            Platform(s1, 0.5f, 10f, 3f);
            Platform(s1, -4.5f, 12.5f, 3f);
            Platform(s1, 0f, 15f, 5f);
            CheckpointAt(s1, new Vector2(0f, 15f), 1);

            // Nivo 2: pokretne platforme, šiljci, platforme koje padaju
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

            // Nivo 3: testere
            var s3 = Section("3 - Testere");
            Platform(s3, -4.5f, 37f, 3f);
            Platform(s3, 0f, 39.5f, 3.5f);
            Saw(s3, new Vector2(-1.4f, 40.1f), 0.45f, new Vector2(2.8f, 0f), 2f);
            Platform(s3, 5f, 42f, 2.5f);
            Saw(s3, new Vector2(2.5f, 42.5f), 0.6f, new Vector2(0f, 4f), 1.6f);
            Platform(s3, 0f, 44.5f, 2.5f);
            Moving(s3, -5.5f, 47f, 2.5f, new Vector2(4f, 0f), 2f);
            Platform(s3, -5.5f, 49.5f, 2.5f);
            Platform(s3, LastX, LastTop, LastWidth);
            CheckpointAt(s3, new Vector2(LastX, LastTop), LastCheckpoint);
            // Dalje: beskonačno (EndlessLevelGenerator)
        }

        static Transform Section(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(levelRoot, false);
            return t;
        }

        static void Decorate()
        {
            var deco = new GameObject("Clouds").transform;
            var rnd = new System.Random(7);
            for (int i = 0; i < 20; i++)
            {
                float x = (float)(rnd.NextDouble() * 24 - 12);
                float y = (float)(rnd.NextDouble() * 62 - 2);
                var cloud = new GameObject("Cloud").transform;
                cloud.SetParent(deco, false);
                float size = 0.8f + (float)rnd.NextDouble() * 1.2f;
                var c = new Color(1f, 1f, 1f, 0.35f + (float)rnd.NextDouble() * 0.3f);
                Box("Puff", cloud, new Vector2(x, y), new Vector2(size * 2f, size), c, -10, Circle);
                Box("Puff", cloud, new Vector2(x - size * 0.8f, y - size * 0.15f), new Vector2(size * 1.4f, size * 0.8f), c, -10, Circle);
                Box("Puff", cloud, new Vector2(x + size * 0.8f, y - size * 0.15f), new Vector2(size * 1.4f, size * 0.8f), c, -10, Circle);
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

        // ---------------------------------------------------------------- sprajtovi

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
