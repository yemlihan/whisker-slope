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
        readonly Dictionary<string, AudioClip> custom = new Dictionary<string, AudioClip>();
        AudioSource[] voices;
        AudioSource music;
        float musicVol;
        int next;

        public static void Ensure()
        {
            if (inst != null) return;
            var go = new GameObject("WhiskerSlope.Sfx");
            DontDestroyOnLoad(go);
            try { var cfg = AudioSettings.GetConfiguration(); cfg.dspBufferSize = 256; AudioSettings.Reset(cfg); } catch (Exception) { }   // smallest audio buffer: sounds start right on the event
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
            clips["jump"] = Make(0.28f, t => Sine(260f + 900f * t - 1400f * t * t, t) * Env(t, 0.28f, 0.004f) * 0.5f + Sine(520f + 1800f * t - 2800f * t * t, t) * Env(t, 0.28f, 0.004f) * 0.18f);
            clips["fall"] = Make(0.7f, t => (Sine(1100f - 1500f * t, t) * 0.4f + Noise(t) * 0.06f) * Env(t, 0.7f, 0.01f));
            clips["meow"] = Make(0.5f, t =>
            {
                float f0 = 520f + 380f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, t / 0.5f)) - 120f * t;
                float v = Sine(f0, t) + 0.5f * Sine(2f * f0, t) + 0.35f * Sine(3f * f0 + 200f * Mathf.Sin(t * 30f), t);
                return v * 0.28f * Mathf.Sin(Mathf.PI * t / 0.5f);
            });
            clips["yay"] = Make(0.45f, t =>
            {
                float[] n = { 784f, 988f, 1175f };
                int k = Mathf.Min(2, (int)(t / 0.11f));
                return (Sine(n[k], t) + 0.3f * Sine(n[k] * 2f, t)) * Env(t - k * 0.11f, k == 2 ? 0.25f : 0.11f, 0.004f) * 0.35f;
            });
            clips["oops"] = Make(0.5f, t => (Sine(420f - 330f * t, t) * 0.5f + Sine(210f - 160f * t, t) * 0.4f) * Env(t, 0.5f, 0.006f));
            clips["error"] = Make(0.2f, t => Sine(180f, t) * Env(t, 0.2f, 0.004f) * 0.5f);

            WhiskerSlope.UI.GlossyButton.ClickSound += () => Play("click");
            GameEvents.CoinCollected += _ => Play("coin");
            GameEvents.PlayerCrashed += _ => { Play("crash"); Play("oops"); Buzz(); };
            GameEvents.LevelCompleted += _ => Play("win");
            GameEvents.TurboActiveChanged += on => { if (on) Play("turbo"); };
        }

        void Update()
        {
            if (music == null || music.clip == null) return;
            bool on = Services.Save != null && Services.Save.Data != null && Services.Save.Data.musicOn;
            bool playing = Services.Flow != null && Services.Flow.IsPlaying;
            float target = (!on || playing) ? 0f : 0.16f;   // menu music only; it stops when the run starts
            musicVol = Mathf.MoveTowards(musicVol, target, Time.unscaledDeltaTime * (target > musicVol ? 0.15f : 0.9f));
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
            AudioClip custom;
            if (!inst.custom.TryGetValue(key, out custom)) { custom = Resources.Load<AudioClip>("Sfx/" + key); inst.custom[key] = custom; }   // optional recorded replacement (looked up once, not on every play)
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
