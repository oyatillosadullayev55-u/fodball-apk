using System;
using System.Collections;
using System.IO;
using FootballLegends.UI;
using UnityEngine;

namespace FootballLegends
{
    /// <summary>
    /// Build'ni avtomatik tekshirish: <c>FootballLegends.exe -fl-smoketest &lt;papka&gt;</c>
    /// ekranlarni navbatma-navbat ochadi, skrinshot va xatolar logini yozadi, so'ng chiqadi.
    /// Oddiy ishga tushirishda hech narsa qilmaydi.
    /// </summary>
    public sealed class SmokeTest : MonoBehaviour
    {
        private string _dir;
        private int _errors;

        public static void TryStart(App app)
        {
            var args = Environment.GetCommandLineArgs();
            var i = Array.IndexOf(args, "-fl-smoketest");
            if (i < 0 || i + 1 >= args.Length) return;
            var test = app.gameObject.AddComponent<SmokeTest>();
            test._dir = args[i + 1];
        }

        private void OnEnable() => Application.logMessageReceived += OnLog;
        private void OnDisable() => Application.logMessageReceived -= OnLog;

        private void OnLog(string message, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            _errors++;
            Write($"ERROR {type}: {message}\n{stack}");
        }

        private void Write(string line)
        {
            Directory.CreateDirectory(_dir);
            File.AppendAllText(Path.Combine(_dir, "smoketest.log"), $"[{Time.realtimeSinceStartup:0.0}s] {line}\n");
        }

        private IEnumerator Start()
        {
            Write($"start {Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceName}");
            var router = App.Instance.Router;
            var steps = new (Route route, float wait, string shot)[]
            {
                (Route.Splash, 0.6f, "00-splash"),
                (Route.Home, 3, "01-home"),
                (Route.Match, 8, "02-match"),
                (Route.Penalty, 4, "03-penalty"),
                (Route.Store, 2, "04-store"),
                (Route.Settings, 2, "05-settings"),
            };
            foreach (var (route, wait, shot) in steps)
            {
                router.Show(route);
                var frames = 0;
                var t = 0f;
                while (t < wait)
                {
                    t += Time.unscaledDeltaTime;
                    frames++;
                    yield return null;
                }
                yield return new WaitForEndOfFrame();
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(_dir, shot + ".png"), tex.EncodeToPNG());
                Destroy(tex);
                Write($"{shot}: {frames / wait:0} fps");
            }
            Write($"DONE errors={_errors}");
            Application.Quit(_errors == 0 ? 0 : 1);
        }
    }
}

