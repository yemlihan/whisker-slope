using System;
using System.Collections.Generic;
using UnityEngine;

namespace WhiskerSlope.Core
{
    /// Tiny procedural sound effects (no audio files needed). Call Sfx.Play("coin") etc.
    /// Real recorded sounds can replace any of these later by putting an AudioClip named like the key in Resources/Sfx/.
    public sealed class Sfx : MonoBehaviour
    {
        const int Rate = 22050;
        static Sfx inst;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource[] voices;
        AudioSource music;
        float musicVol;
        int next;

        public static void Ensure()
        {
            if (inst != null) return;
            var go = new GameObject("WhiskerSlope.Sfx");
            DontDestroyOnLoad(go);
            inst = go.AddComponent<Sfx>();
            inst.Init();
        }

        void Init()
        {
            voices = new AudioSource[6];
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
            }
            music = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.volume = 0f;
            music.clip = Resources.Load<AudioClip>("Music/lobby");   // original loop, royalty free
            clips["click"] = Make(0.07f, t => Sine(900f - 3000f * t, t) * Env(t, 0.07f, 0.002f) * 0.5f);
            clips["coin"] = Make(0.22f, t => (Sine(1318f, t) * (t < 0.07f ? 1f : 0f) + Sine(1760f, t) * (t >= 0.07f ? 1f : 0f)) * Env(t, 0.22f, 0.003f) * 0.45f);
            clips["whoosh"] = Make(0.45f, t => Noise(t) * Mathf.Sin(Mathf.PI * t / 0.45f) * 0.35f + Sine(200f + 700f * t, t) * Env(t, 0.45f, 0.05f) * 0.25f);
            clips["land"] = Make(0.16f, t => (Sine(110f - 200f * t, t) + Noise(t) * 0.3f) * Env(t, 0.16f, 0.002f) * 0.7f);
            clips["pad"] = Make(0.3f, t => Sine(400f + 1400f * t, t) * Env(t, 0.3f, 0.01f) * 0.5f);
            clips["crash"] = Make(0.55f, t => (Noise(t) * 0.7f + Sine(140f - 160f * t, t)) * Env(t, 0.55f, 0.002f) * 0.7f);
            clips["turbo"] = Make(0.5f, t => (Sine(300f + 900f * t, t) * 0.6f + Noise(t) * 0.2f) * Env(t, 0.5f, 0.03f) * 0.5f);
            clips["star"] = Make(0.3f, t => Sine(880f + 440f * Mathf.Floor(t * 12f) * 0.5f, t) * Env(t, 0.3f, 0.004f) * 0.45f);
            clips["win"] = Make(0.9f, t =>
            {
                float[] n = { 523f, 659f, 784f, 1047f };
                int k = Mathf.Min(3, (int)(t / 0.14f));
                return Sine(n[k], t) * Env(t - k * 0.14f, k == 3 ? 0.5f : 0.14f, 0.004f) * 0.45f;
            });
            clips["reward"] = Make(0.5f, t => Sine(1046f + 600f * t, t) * Env(t, 0.5f, 0.004f) * 0.45f);
            clips["error"] = Make(0.2f, t => Sine(180f, t) * Env(t, 0.2f, 0.004f) * 0.5f);

            WhiskerSlope.UI.GlossyButton.ClickSound += () => Play("click");
            GameEvents.CoinCollected += _ => Play("coin");
            GameEvents.PlayerCrashed += _ => { Play("crash"); Buzz(); };
            GameEvents.LevelCompleted += _ => Play("win");
            GameEvents.TurboActiveChanged += on => { if (on) Play("turbo"); };
        }

        void Update()
        {
            if (music == null || music.clip == null) return;
            bool on = Services.Save != null && Services.Save.Data != null && Services.Save.Data.musicOn;
            bool playing = Services.Flow != null && Services.Flow.IsPlaying;
            float target = !on ? 0f : (playing ? 0.07f : 0.16f);   // soft in the menu, even softer while playing
            musicVol = Mathf.MoveTowards(musicVol, target, Time.unscaledDeltaTime * 0.15f);
            music.volume = musicVol;
            if (musicVol > 0.001f && !music.isPlaying) music.Play();
            else if (musicVol <= 0.001f && music.isPlaying) music.Pause();
        }

        static void Buzz()
        {
#if UNITY_IOS || UNITY_ANDROID
            if (Services.Save != null && Services.Save.Data != null && Services.Save.Data.vibrationOn) Handheld.Vibrate();
#endif
        }

        public static void Play(string key)
        {
            if (inst == null) return;
            if (Services.Save != null && Services.Save.Data != null && !Services.Save.Data.soundOn) return;
            AudioClip c;
            if (!inst.clips.TryGetValue(key, out c)) return;
            AudioClip custom = Resources.Load<AudioClip>("Sfx/" + key);   // optional recorded replacement
            AudioSource v = inst.voices[inst.next++ % inst.voices.Length];
            v.pitch = 1f;
            v.PlayOneShot(custom != null ? custom : c, 0.8f);
        }

        // ---------- synthesis helpers ----------
        static AudioClip Make(float dur, Func<float, float> f)
        {
            int n = (int)(dur * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)Rate), -1f, 1f);
            var c = AudioClip.Create("sfx", n, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }
        static float Sine(float hz, float t) { return Mathf.Sin(2f * Mathf.PI * hz * t); }
        static float Noise(float t) { return (Mathf.Abs(Mathf.Sin(t * 91823.7f) * 43758.5453f) % 1f) * 2f - 1f; }
        static float Env(float t, float dur, float attack)
        {
            if (t < 0f) return 0f;
            float a = Mathf.Clamp01(t / Mathf.Max(0.0001f, attack));
            float d = Mathf.Clamp01(1f - t / dur);
            return a * d * d;
        }
    }
}
