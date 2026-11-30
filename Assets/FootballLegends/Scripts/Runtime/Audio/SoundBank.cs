using System;
using UnityEngine;

namespace FootballLegends.Audio
{
    /// <summary>
    /// Ovozlar koddan sintez qilinadi (audio fayllarsiz): zarba, hushtak, ustun,
    /// UI bosilishi va tribuna guvillashi.
    /// </summary>
    public sealed class SoundBank : MonoBehaviour
    {
        private const int Rate = 44100;
        private AudioSource _sfx, _crowd;
        private AudioClip _kick, _post, _click, _whistle, _whistleLong, _crowdLoop;
        private Func<bool> _enabled;
        private Func<float> _volume;
        private float _cheer;

        public void Init(Func<bool> enabled, Func<float> volume)
        {
            _enabled = enabled;
            _volume = volume;
            _sfx = gameObject.AddComponent<AudioSource>();
            _crowd = gameObject.AddComponent<AudioSource>();
            _crowd.loop = true;

            _kick = Tone("Kick", 0.14f, t => Sweep(t, 0.14f, 170, 45) * Fade(t, 0.14f));
            _post = Tone("Post", 0.4f, t => (Mathf.Sin(t * 2 * Mathf.PI * 880) + 0.5f * Mathf.Sin(t * 2 * Mathf.PI * 1320)) * Fade(t, 0.4f) * 0.4f);
            _click = Tone("Click", 0.05f, t => Mathf.Sign(Mathf.Sin(t * 2 * Mathf.PI * 700)) * Fade(t, 0.05f) * 0.15f);
            _whistle = Tone("Whistle", 0.22f, t => Whistle(t) * Fade(t, 0.22f));
            _whistleLong = Tone("Whistle Long", 0.6f, t => Whistle(t) * Mathf.Clamp01((0.6f - t) * 8));
            var rnd = new System.Random(3);
            var last = 0f;
            // "Jigarrang" shovqin — tribuna guvillashiga yaqin.
            _crowdLoop = Tone("Crowd", 3f, t =>
            {
                last = (last + 0.04f * (float)(rnd.NextDouble() * 2 - 1)) / 1.02f;
                return last * 3.5f;
            });
            _crowd.clip = _crowdLoop;
        }

        private static float Fade(float t, float length) => Mathf.Pow(Mathf.Clamp01(1 - t / length), 2);

        private static float Sweep(float t, float length, float from, float to)
        {
            var f = Mathf.Lerp(from, to, t / length);
            return Mathf.Sin(2 * Mathf.PI * f * t);
        }

        private static float Whistle(float t) =>
            0.25f * Mathf.Sign(Mathf.Sin(2 * Mathf.PI * (2350 + Mathf.Sin(t * 60) * 40) * t));

        private static AudioClip Tone(string name, float seconds, Func<float, float> sample)
        {
            var count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            for (var i = 0; i < count; i++) data[i] = Mathf.Clamp(sample(i / (float)Rate), -1, 1);
            var clip = AudioClip.Create(name, count, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private bool On => _enabled == null || _enabled();

        private void Play(AudioClip clip, float volume = 1, float pitch = 1)
        {
            if (!On) return;
            _sfx.pitch = pitch;
            _sfx.PlayOneShot(clip, volume * _volume());
        }

        public void Kick(float power) => Play(_kick, 0.5f + power * 0.5f, 0.9f + power * 0.2f);
        public void Post() => Play(_post, 0.8f);
        public void Click() => Play(_click, 0.8f);

        public void WhistleBlast(int blasts)
        {
            if (On) StartCoroutine(Blasts(blasts));
        }

        private System.Collections.IEnumerator Blasts(int blasts)
        {
            for (var i = 0; i < blasts; i++)
            {
                Play(i == blasts - 1 ? _whistleLong : _whistle, 0.6f);
                yield return new WaitForSecondsRealtime(0.3f);
            }
        }

        public void StartCrowd()
        {
            if (!On || _crowd.isPlaying) return;
            _crowd.volume = 0.22f * _volume();
            _crowd.Play();
        }

        public void StopCrowd() => _crowd.Stop();

        /// <summary>Tribuna hayqirig'i: 0..1.</summary>
        public void Cheer(float strength) => _cheer = Mathf.Max(_cheer, strength);

        private void Update()
        {
            if (_crowd == null || !_crowd.isPlaying) return;
            if (!On)
            {
                _crowd.Stop();
                return;
            }
            _cheer = Mathf.Max(0, _cheer - Time.unscaledDeltaTime * 0.35f);
            _crowd.volume = (0.22f + 0.75f * _cheer) * _volume();
        }
    }
}
