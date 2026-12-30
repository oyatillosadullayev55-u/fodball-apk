using System;
using FootballLegends.Audio;
using FootballLegends.Core;
using FootballLegends.UI;
using FootballLegends.View;
using UnityEngine;
using UnityEngine.UIElements;

namespace FootballLegends
{
    /// <summary>
    /// Ilovaning kirish nuqtasi. Sahnaga hech narsa qo'shish shart emas: Play bosilganda
    /// <see cref="Boot"/> o'zi ishga tushadi va hamma narsani koddan quradi
    /// (stadion, UI, ovoz). Bo'sh sahna ham, SampleScene ham ishlaydi.
    /// </summary>
    public sealed class App : MonoBehaviour
    {
        public static App Instance { get; private set; }

        public GameState State { get; private set; }
        public SoundBank Sound { get; private set; }
        public World World { get; private set; }
        public Router Router { get; private set; }
        public UIDocument Document { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Instance != null || FindAnyObjectByType<App>() != null) return;
            var go = new GameObject("Football Legends");
            DontDestroyOnLoad(go);
            go.AddComponent<App>();
        }

        private void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            UnityEngine.Screen.sleepTimeout = SleepTimeout.NeverSleep;

            State = new GameState(new PlayerPrefsStore(), new UnityJson());
            // Telefonda birinchi ishga tushishda o'rta sifat: issiqlik va batareya uchun.
            if (Application.isMobilePlatform && !PlayerPrefs.HasKey("fl-quality-init"))
            {
                PlayerPrefs.SetInt("fl-quality-init", 1);
                State.UpdateSettings(x => x.quality = 1);
            }
            ApplyQuality(State.Data.settings.quality);

            Sound = gameObject.AddComponent<SoundBank>();
            Sound.Init(() => State.Data.settings.sound, () => State.Data.settings.masterVolume);

            World = World.Create(transform, State.Data.settings.quality);

            Document = CreateDocument();
            Router = new Router(this, Document.rootVisualElement);
            Router.Show(Route.Splash);
            SmokeTest.TryStart(this);
        }

        private UIDocument CreateDocument()
        {
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.name = "Football Legends Panel";
            // Figma kadrlari 1920×1080 — UI shu o'lcham asosida masshtablanadi.
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            settings.match = 0.5f;
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("UI/Runtime");
            settings.clearColor = false;

            var go = new GameObject("UI");
            go.SetActive(false);
            go.transform.SetParent(transform);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = settings;
            go.SetActive(true);

            var root = document.rootVisualElement;
            root.styleSheets.Add(Resources.Load<StyleSheet>("UI/Theme"));
            root.AddToClassList("app");
            return document;
        }

        public void ApplyQuality(int level)
        {
            var names = QualitySettings.names;
            if (names.Length == 0) return;
            // 0 — eng past, 2 — eng yuqori; loyihadagi darajalar soniga moslashtiriladi.
            var index = Mathf.RoundToInt(Mathf.Lerp(0, names.Length - 1, level / 2f));
            QualitySettings.SetQualityLevel(index, true);
            World?.SetQuality(level);
        }

        public void Vibrate()
        {
#if UNITY_ANDROID || UNITY_IOS
            if (State.Data.settings.haptics) Handheld.Vibrate();
#endif
        }

        private Rect _safeArea;

        private void Update()
        {
            ApplySafeArea();
            Router?.Tick(Time.unscaledDeltaTime);
        }

        /// <summary>Telefondagi "chuqurcha" (notch) va yumaloq burchaklar ostiga UI tushmasin.</summary>
        private void ApplySafeArea()
        {
            var safe = UnityEngine.Screen.safeArea;
            if (safe == _safeArea || Document == null || Document.rootVisualElement.panel == null) return;
            var root = Document.rootVisualElement;
            var size = root.panel.visualTree.layout.size;
            if (size.x <= 0) return;
            _safeArea = safe;
            var sx = size.x / UnityEngine.Screen.width;
            var sy = size.y / UnityEngine.Screen.height;
            root.style.paddingLeft = safe.xMin * sx;
            root.style.paddingRight = (UnityEngine.Screen.width - safe.xMax) * sx;
            root.style.paddingTop = (UnityEngine.Screen.height - safe.yMax) * sy;
            root.style.paddingBottom = safe.yMin * sy;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Router?.OnFocusLost();
        }
    }

    /// <summary>Saqlovni PlayerPrefs'da ushlaydi.</summary>
    public sealed class PlayerPrefsStore : IBackupStore
    {
        private const string Key = "football-legends.save";

        private const string BackupKey = Key + ".backup";
        public string Load() => PlayerPrefs.GetString(Key, null);
        public string LoadBackup() => PlayerPrefs.GetString(BackupKey, null);
        public void SaveBackup(string json) => PlayerPrefs.SetString(BackupKey, json);

        public void Save(string json)
        {
            PlayerPrefs.SetString(Key, json);
            PlayerPrefs.Save();
        }
    }

    public sealed class UnityJson : IJson
    {
        public string ToJson(SaveData data) => JsonUtility.ToJson(data);

        public SaveData FromJson(string json) => JsonUtility.FromJson<SaveData>(json);
    }

    public static class Hex
    {
        public static Color Color(string hex, float alpha = 1f)
        {
            if (!ColorUtility.TryParseHtmlString(hex, out var c)) c = UnityEngine.Color.magenta;
            c.a *= alpha;
            return c;
        }
    }

    public static class Conv
    {
        public static Vector3 ToUnity(this V3 v) => new Vector3((float)v.X, (float)v.Y, (float)v.Z);

        /// <summary>Penalti koordinatalari (darvoza z = 0) → stadion: darvoza +x chetida.</summary>
        public static Vector3 PenaltyToWorld(V3 v) =>
            new Vector3((float)(Pitch.HalfLength - v.Z), (float)v.Y, (float)-v.X);

        public static string Money(long value)
        {
            if (value >= 1_000_000) return (value / 1_000_000.0).ToString(value >= 100_000_000 ? "0" : "0.#") + "M";
            if (value >= 10_000) return (value / 1_000.0).ToString("0") + "K";
            return value.ToString("N0");
        }

        public static string Thousands(long value) => value.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
    }
}
