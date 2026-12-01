using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using FootballLegends.UI;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace FootballLegends.EditorTools
{
    /// <summary>
    /// Ishlab chiquvchi uchun avtomatlashtirish: <c>Temp/fl-command.txt</c> fayliga yozilgan
    /// buyruqni bajaradi va natijani <c>Logs/fl-automation.log</c> ga yozadi.
    /// Buyruqlar (har biri alohida qatorda):
    ///   tests                â€” EditMode testlarini ishga tushiradi
    ///   play                 â€” Play rejimini yoqadi
    ///   route Match          â€” ekranni almashtiradi (Play paytida)
    ///   wait 6               â€” soniya kutadi
    ///   shot name            â€” Game oynasidan skrinshot (Logs/Screenshots/name.png)
    ///   eval goal            â€” debug: foydalanuvchi jamoasi gol uradi
    ///   stop                 â€” Play rejimidan chiqadi
    /// Unity'ning o'z menyusi ham bor: Tools â†’ Football Legends.
    /// </summary>
    [InitializeOnLoad]
    public static class DevAutomation
    {
        private const string CommandFile = "Temp/fl-command.txt";
        private const string LogFile = "Logs/fl-automation.log";
        private const string QueueKey = "fl-automation-queue";
        private static double _waitUntil;

        static DevAutomation()
        {
            EditorApplication.update += Poll;
        }

        private static Queue<string> LoadQueue()
        {
            var raw = SessionState.GetString(QueueKey, "");
            return new Queue<string>(raw.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries));
        }

        private static void SaveQueue(Queue<string> queue) => SessionState.SetString(QueueKey, string.Join("\n", queue));

        private static void Log(string message)
        {
            Directory.CreateDirectory("Logs");
            File.AppendAllText(LogFile, $"[{DateTime.Now:HH:mm:ss}] {message}\n");
        }

        private static void Poll()
        {
            if (File.Exists(CommandFile))
            {
                var lines = File.ReadAllLines(CommandFile);
                File.Delete(CommandFile);
                var queue = LoadQueue();
                foreach (var line in lines)
                {
                    if (!string.IsNullOrWhiteSpace(line)) queue.Enqueue(line.Trim());
                }
                SaveQueue(queue);
                Log($"queued {lines.Length} command(s)");
            }

            if (EditorApplication.timeSinceStartup < _waitUntil || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            // Play rejimiga o'tish davomida kutamiz.
            if (EditorApplication.isPlayingOrWillChangePlaymode != EditorApplication.isPlaying) return;

            var q = LoadQueue();
            if (q.Count == 0) return;
            var command = q.Dequeue();
            SaveQueue(q);
            try
            {
                Run(command);
            }
            catch (Exception e)
            {
                Log($"FAILED {command}: {e}");
            }
        }

        private static void Run(string command)
        {
            var parts = command.Split(new[] { ' ' }, 2);
            var arg = parts.Length > 1 ? parts[1] : "";
            Log($"> {command}");
            switch (parts[0])
            {
                case "tests":
                    RunTests();
                    break;
                case "play":
                    EditorApplication.isPlaying = true;
                    _waitUntil = EditorApplication.timeSinceStartup + 1;
                    break;
                case "stop":
                    EditorApplication.isPlaying = false;
                    break;
                case "wait":
                    _waitUntil = EditorApplication.timeSinceStartup + double.Parse(arg, System.Globalization.CultureInfo.InvariantCulture);
                    break;
                case "route":
                    App.Instance.Router.Show((Route)Enum.Parse(typeof(Route), arg));
                    break;
                case "shot":
                    Directory.CreateDirectory("Logs/Screenshots");
                    var path = $"Logs/Screenshots/{arg}.png";
                    // Kadr oxirida o'yin ichidan suratga olinadi (UI ham tushadi).
                    var host = new GameObject("FL Screenshot").AddComponent<ShotTaker>();
                    host.Path = path;
                    EditorApplication.QueuePlayerLoopUpdate();
                    _waitUntil = EditorApplication.timeSinceStartup + 1;
                    break;
                case "fps":
                    new GameObject("FL Fps").AddComponent<FpsMeter>();
                    _waitUntil = EditorApplication.timeSinceStartup + 4;
                    break;
                case "eval":
                    Eval(arg);
                    break;
                case "build":
                    BuildWindows(string.IsNullOrEmpty(arg) ? "Builds/Windows/FootballLegends.exe" : arg);
                    break;
                case "android":
                    BuildAndroid(string.IsNullOrEmpty(arg) ? "Builds/Android/FootballLegends.apk" : arg);
                    break;
                default:
                    Log($"unknown command: {command}");
                    break;
            }
        }

        private static void Eval(string what)
        {
            switch (what)
            {
                case "goal":
                    var screen = typeof(Router).GetField("_current", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                        ?.GetValue(App.Instance.Router);
                    var engine = screen?.GetType().GetField("_engine", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                        ?.GetValue(screen) as Core.MatchEngine;
                    if (engine == null)
                    {
                        Log("eval goal: no match running");
                        return;
                    }
                    var striker = engine.Players.Find(p => p.Team == 0 && p.Index == 9);
                    striker.Pos = new Core.V3(40, 0, 6);
                    engine.LastTouch = striker;
                    engine.PlaceLooseBall(new Core.V3(Core.Pitch.HalfLength - 1, 0.9, 1.5), new Core.V3(20, 1, 0));
                    foreach (var p in engine.Players)
                    {
                        if (p.Team == 1 && p.IsKeeper) p.Pos = new Core.V3(50, 0, -9);
                    }
                    break;
                case "console":
                    var sb = new StringBuilder();
                    var logEntries = Type.GetType("UnityEditor.LogEntries, UnityEditor");
                    var count = (int)logEntries.GetMethod("GetCount").Invoke(null, null);
                    sb.Append($"console entries: {count}");
                    Log(sb.ToString());
                    break;
            }
        }

        private static void RunTests()
        {
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(new Callbacks());
            api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode }));
        }

        private sealed class Callbacks : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun) => Log($"tests started: {testsToRun.TestCaseCount}");

            public void RunFinished(ITestResultAdaptor result) =>
                Log($"TESTS FINISHED: passed={result.PassCount} failed={result.FailCount} skipped={result.SkipCount} status={result.TestStatus}");

            public void TestStarted(ITestAdaptor test) { }

            public void TestFinished(ITestResultAdaptor result)
            {
                if (!result.HasChildren && result.TestStatus == TestStatus.Failed) Log($"FAIL {result.FullName}: {result.Message}");
            }
        }

        public const string MainScene = "Assets/FootballLegends/Scenes/Main.unity";

        /// <summary>Bo'sh asosiy sahna: hamma narsani <c>App</c> o'zi quradi.</summary>
        [MenuItem("Tools/Football Legends/Create Main Scene")]
        public static void EnsureMainScene()
        {
            if (!File.Exists(MainScene))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(MainScene));
                var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                    UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, MainScene);
                Log($"created {MainScene}");
            }
            EnsureMaterials();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScene, true) };
            PlayerSettings.companyName = "Oyatillo";
            PlayerSettings.productName = "Football Legends";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = true;
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Shaderlar build'ga kirishi uchun ularni ishlatadigan material asset'lari
        /// (Resources ichidagi hamma narsa build'ga kiradi). Instancing va emission
        /// variantlari ham shu yerda "ushlab qolinadi".
        /// </summary>
        [MenuItem("Tools/Football Legends/Create Shader Materials")]
        public static void EnsureMaterials()
        {
            const string dir = "Assets/FootballLegends/Resources/Materials";
            Directory.CreateDirectory(dir);
            var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null;
            var lit = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard");
            var unlit = Shader.Find("Sprites/Default");

            void Create(string name, Shader shader, bool emission)
            {
                var path = $"{dir}/{name}.mat";
                var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (existing != null && existing.shader == shader) return;
                var m = new Material(shader) { enableInstancing = true };
                if (emission)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", Color.white);
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                }
                if (existing != null) AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(m, path);
                Log($"created {path} ({shader.name})");
            }
            Create("Lit", lit, false);
            Create("LitEmissive", lit, true);
            Create("Unlit", unlit, false);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Tools/Football Legends/Build Windows")]
        private static void MenuBuild() => BuildWindows("Builds/Windows/FootballLegends.exe");

        private static void BuildWindows(string path) => Build(path, BuildTarget.StandaloneWindows64);

        [MenuItem("Tools/Football Legends/Build Android APK")]
        private static void MenuAndroid() => BuildAndroid("Builds/Android/FootballLegends.apk");

        /// <summary>Telefon uchun APK: yotiq ekran, ARM64 (IL2CPP), Android 8.0+.</summary>
        private static void BuildAndroid(string path)
        {
            ConfigureAndroidTools();
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.oyatillo.footballlegends");
            PlayerSettings.bundleVersion = "1.1.0";
            PlayerSettings.Android.bundleVersionCode = 2;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            EditorUserBuildSettings.buildAppBundle = false;

            // Hajmni kichraytirish: ishlatilmagan kod va engine modullari olib tashlanadi,
            // faqat ARM64, assetlar LZ4HC bilan siqiladi.
            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.Android, ManagedStrippingLevel.High);
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetIl2CppCodeGeneration(UnityEditor.Build.NamedBuildTarget.Android, UnityEditor.Build.Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.Android.minifyRelease = true;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

            // Plugins/Android/gradleTemplate.properties: Gradle 4 GB o'rniga 1,5 GB heap bilan ishlaydi
            // (8 GB RAM'li kompyuterda ham build qulamasin).
            var playerSettings = new SerializedObject(Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings"));
            var gradleTemplate = playerSettings.FindProperty("useCustomGradlePropertiesTemplate");
            if (gradleTemplate != null) gradleTemplate.boolValue = true;
            // Android "Both" rejimini qabul qilmaydi: faqat Input System (GameInput shu yo'lni ishlatadi).
            var inputHandler = playerSettings.FindProperty("activeInputHandler");
            if (inputHandler != null) inputHandler.intValue = 1;
            playerSettings.ApplyModifiedPropertiesWithoutUndo();
            Build(path, BuildTarget.Android, BuildOptions.CompressWithLz4HC);
        }

        /// <summary>
        /// Unity'ga o'rnatilmagan SDK/NDK/JDK o'rniga foydalanuvchi papkasidagi
        /// <c>%LOCALAPPDATA%/Unity/AndroidToolchain</c> ni ulaydi (Unity'ning rasmiy versiyalari).
        /// Android moduli bo'lmasa, reflection tufayli kompilyatsiya buzilmaydi.
        /// </summary>
        private static void ConfigureAndroidTools()
        {
            var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Unity", "AndroidToolchain");
            if (!Directory.Exists(root)) return;
            var type = Type.GetType("UnityEditor.Android.AndroidExternalToolsSettings, UnityEditor.Android.Extensions");
            if (type == null)
            {
                Log("Android module not installed");
                return;
            }
            void Set(string property, string value)
            {
                var p = type.GetProperty(property, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                if (p == null) { Log($"no property {property}"); return; }
                p.SetValue(null, value);
                Log($"{property} = {value}");
            }
            Set("sdkRootPath", Path.Combine(root, "SDK"));
            Set("ndkRootPath", Path.Combine(root, "NDK"));
            Set("jdkRootPath", Path.Combine(root, "OpenJDK"));
        }

        private static void Build(string path, BuildTarget target, BuildOptions options = BuildOptions.None)
        {
            EnsureMainScene();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { MainScene },
                locationPathName = path,
                target = target,
                options = options,
            });
            var s = report.summary;
            Log($"BUILD {s.result}: errors={s.totalErrors} warnings={s.totalWarnings} size={s.totalSize / 1048576}MB time={s.totalTime.TotalSeconds:0}s -> {path}");
            foreach (var step in report.steps)
            {
                foreach (var m in step.messages)
                {
                    if (m.type == LogType.Error || m.type == LogType.Exception) Log($"BUILD ERROR: {m.content}");
                }
            }
        }

        /// <summary>3 soniya davomida o'rtacha va eng past FPS'ni o'lchaydi.</summary>
        private sealed class FpsMeter : MonoBehaviour
        {
            private float _time, _worst = 999;
            private int _frames;

            private void Update()
            {
                var dt = Time.unscaledDeltaTime;
                if (_time > 0.5f) _worst = Mathf.Min(_worst, 1 / Mathf.Max(dt, 1e-4f));
                _time += dt;
                _frames++;
                if (_time < 3.5f) return;
                Log($"FPS avg={_frames / _time:0} min={_worst:0}");
                Destroy(gameObject);
            }
        }

        private sealed class ShotTaker : MonoBehaviour
        {
            public string Path;

            private System.Collections.IEnumerator Start()
            {
                yield return new WaitForEndOfFrame();
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path, tex.EncodeToPNG());
                Log($"screenshot -> {Path} ({tex.width}x{tex.height})");
                Destroy(tex);
                Destroy(gameObject);
            }
        }

        [MenuItem("Tools/Football Legends/Run EditMode Tests")]
        private static void MenuTests() => RunTests();
    }
}
