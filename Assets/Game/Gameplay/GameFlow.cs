using System.Collections.Generic;
using UnityEngine;
using WhiskerSlope.Core;
using WhiskerSlope.Track;

namespace WhiskerSlope.Gameplay
{
    public class GameFlow : MonoBehaviour, IGameFlow
    {
        /// Set by UI (OOPS "free shield" offer) before calling Retry(): next run starts with a one-hit shield.
        public static bool StartWithShield;

        enum State { Menu, Intro, Playing, Paused, Crashed, Completed, Tutorial }

        const float IntroLength = 3f;

        State state = State.Menu;
        Camera cam;
        Light sun;
        TrackGenerator track;
        PlayerController player;
        GameObject introShadow;
        LevelData level;
        int currentLevel;
        bool continueUsed;
        bool pendingCrashEvt, pendingDoneEvt;
        float introT, crashT, evtT, camX, shake, fovCur = 60f;
        readonly HashSet<int> introSeen = new HashSet<int>();

        // ---------- creation ----------
        public static GameFlow Create(GameObject root)
        {
            GameFlow f = root.GetComponent<GameFlow>();
            if (f != null) { Services.Flow = f; return f; }
            f = root.AddComponent<GameFlow>();
            f.Build(root.transform);
            return f;
        }

        void Build(Transform root)
        {
            Services.Flow = this;
            GameObject stage = new GameObject("WS_Stage");
            stage.transform.SetParent(root, false);

            // disable foreign cameras / listeners / directional lights from any authored scene
            Camera[] oldCams = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
            for (int i = 0; i < oldCams.Length; i++) oldCams[i].enabled = false;
            AudioListener[] oldLis = UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
            for (int i = 0; i < oldLis.Length; i++) oldLis[i].enabled = false;
            Light[] oldLights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < oldLights.Length; i++)
                if (oldLights[i].type == LightType.Directional) oldLights[i].enabled = false;

            GameObject camObj = new GameObject("WS_Camera");
            camObj.tag = "MainCamera";
            camObj.transform.SetParent(stage.transform, false);
            cam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
            cam.fieldOfView = 60f;

            GameObject sunObj = new GameObject("WS_Sun");
            sunObj.transform.SetParent(stage.transform, false);
            sun = sunObj.AddComponent<Light>();
            WorldDressing.SetupEnvironment(cam, sun);
            // (snow belongs to the snow world, not the city)

            GameObject trackObj = new GameObject("WS_Track");
            trackObj.transform.SetParent(stage.transform, false);
            track = trackObj.AddComponent<TrackGenerator>();

            GameObject playerObj = new GameObject("WS_Player");
            playerObj.transform.SetParent(stage.transform, false);
            player = playerObj.AddComponent<PlayerController>();
            player.Init(track);
            player.Crashed += OnPlayerCrashed;
            player.Finished += OnPlayerFinished;

            ShowMenuStage();
        }

        // ---------- IGameFlow ----------
        public int CurrentLevel { get { return currentLevel; } }
        public bool IsPlaying { get { return state == State.Playing; } }
        public bool CanContinueThisRun { get { return state == State.Crashed && !continueUsed; } }

        public void StartLevel(int levelIndex)
        {
            currentLevel = Mathf.Clamp(levelIndex, 0, LevelCatalog.Count - 1);
            level = LevelCatalog.Get(currentLevel);
            PrepareRun();
            introSeen.Add(currentLevel);
            EnterIntro();
        }

        public void Retry()
        {
            if (level == null) { StartLevel(currentLevel); return; }
            PrepareRun();
            if (introSeen.Contains(currentLevel)) BeginRun();
            else { introSeen.Add(currentLevel); EnterIntro(); }
        }

        public void ContinueAfterRewardedAd()
        {
            if (!CanContinueThisRun) return;
            continueUsed = true;
            pendingCrashEvt = false;
            state = State.Playing;
            player.Revive(Mathf.Max(0f, player.Z - 15f));
            Time.timeScale = 1f;
            Ev("level_continue", 0f);
        }

        public void GoHome() { ShowMenuStage(); }

        public void ShowMenuStage()
        {
            WhiskerSlope.UI.TutorialOverlay.Close();
            if (player != null && player.Visual != null) { player.Visual.BaseYaw = 0f; player.Visual.ResetPose(); }
            Time.timeScale = 1f;
            state = State.Menu;
            pendingCrashEvt = false; pendingDoneEvt = false;
            HideIntroShadow();
            track.Begin(LevelCatalog.Menu);
            player.SetLevel(LevelCatalog.Menu);
            player.ShowIdle();
            shake = 0f;
        }

        public void Pause()
        {
            if (state != State.Playing) return;
            state = State.Paused;
            Time.timeScale = 0f;
            GameEvents.RaisePaused();
        }

        public void Resume()
        {
            if (state != State.Paused) return;
            state = State.Playing;
            Time.timeScale = 1f;
            GameEvents.RaiseResumed();
        }

        public void ActivateTurbo()
        {
            if (state == State.Playing) player.ActivateTurbo();
        }

        public void SkipIntro()
        {
            if (state == State.Intro) BeginRun();
        }

        // ---------- run control ----------
        void PrepareRun()
        {
            WhiskerSlope.UI.TutorialOverlay.Close();
            Time.timeScale = 1f;
            continueUsed = false;
            pendingCrashEvt = false; pendingDoneEvt = false;
            shake = 0f;
            track.Begin(level);
            player.SetLevel(level);
            player.Visual.BaseYaw = 180f;    // back to the gameplay camera
            player.ShowIdle();               // cat waits on the tray until BeginRun()
            GameEvents.RaiseLevelStarted(currentLevel);
            Ev("level_start", 0f);
        }

        void EnterIntro()
        {
            state = State.Intro;
            player.Visual.BaseYaw = 180f;
            introT = 0f;
            camX = 0f;
            player.Visual.SetHop(0f);
        }

        void BeginRun()
        {
            HideIntroShadow();
            if (state != State.Tutorial && WhiskerSlope.UI.TutorialOverlay.Needed(currentLevel))
            {
                // frozen: Update only idles the cat, camera holds the intro end pose; resumes via the overlay callback
                state = State.Tutorial;
                introT = IntroLength;
                WhiskerSlope.UI.TutorialOverlay.Show(currentLevel, delegate { if (state == State.Tutorial) BeginRun(); });
                return;
            }
            bool sh = StartWithShield;
            StartWithShield = false;
            player.BeginRun(level, sh);
            // snap the follow camera to the start position (stale heights from the last run pointed it at the sky = blue flash)
            Vector3 sp0 = player.transform.position;
            camGY = level != null ? level.SurfaceAt(sp0.z) : sp0.y;
            camLY = level != null ? level.SurfaceAt(sp0.z + 9f) : sp0.y;
            fovCur = 60f;
            state = State.Playing;
            evtT = 0f;
            camX = 0f;
            introT = 0f;
        }

        void OnPlayerCrashed()
        {
            if (state != State.Playing) return;
            state = State.Crashed;
            crashT = 0f;
            shake = 0.55f;
            Haptic();
            pendingResult = MakeResult(false);
            IProgress pr = ServicesExt.Progress;
            if (pr != null) pr.RegisterFail(currentLevel);
            Ev("level_fail", pendingResult.progress);
            pendingCrashEvt = true;
        }

        void OnPlayerFinished()
        {
            if (state != State.Playing) return;
            state = State.Completed;
            crashT = 0f;
            pendingResult = MakeResult(true);
            IProgress pr = ServicesExt.Progress;
            if (pr != null) pr.RegisterSuccess(currentLevel);
            Ev("level_complete", 1f);
            pendingDoneEvt = true;
        }

        LevelResult pendingResult;

        LevelResult MakeResult(bool completed)
        {
            LevelResult r = new LevelResult();
            r.levelIndex = currentLevel;
            r.completed = completed;
            float fz = level != null ? Mathf.Max(1f, level.FinishZ) : 1f;
            r.progress = completed ? 1f : Mathf.Clamp01(player.Z / fz);
            r.airBonus = Mathf.RoundToInt(player.AirTime * WhiskerSlope.Gameplay.PlayerController.AirCoinsPerSec);
            r.coinsCollected = player.RunCoins + r.airBonus;
            r.baseReward = completed ? WhiskerSlope.Meta.Progress.RewardForLevel(currentLevel) : 0;
            r.stars = 0;
            if (completed)
            {
                int total = level != null ? level.totalCoins : 0;
                float frac = total > 0 ? player.RunPickups / (float)total : 1f;
                r.stars = frac >= 0.9f ? 3 : (frac >= 0.6f ? 2 : 1);
            }
            return r;
        }

        void Ev(string name, float prog)
        {
            IAnalytics a = Services.Analytics;
            if (a == null) return;
            int coins = player != null ? player.RunCoins : 0;
            a.Event(name, ("level", (object)currentLevel), ("progress", (object)prog), ("coins", (object)coins));
        }

        static void Haptic()
        {
#if UNITY_ANDROID || UNITY_IOS
            ISaveService sv = Services.Save;
            bool on = sv == null || sv.Data == null || sv.Data.vibrationOn;
            if (on) Handheld.Vibrate();
#endif
        }

        // ---------- per-frame ----------
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            switch (state)
            {
                case State.Menu:
                    player.IdleTick(dt);
                    track.UpdateTrack(0f);
                    break;
                case State.Intro:
                    IntroTick(dt);
                    track.UpdateTrack(0f);
                    break;
                case State.Tutorial:
                    player.IdleTick(0f);
                    track.UpdateTrack(0f);
                    break;
                case State.Playing:
                    player.Tick(dt);
                    track.UpdateTrack(player.Z);
                    if (state == State.Playing)
                    {
                        evtT += dt;
                        if (evtT >= 0.1f)
                        {
                            evtT = 0f;
                            float fz = Mathf.Max(1f, level.FinishZ);
                            GameEvents.RaiseProgress(Mathf.Clamp01(player.Z / fz));
                            GameEvents.RaiseSpeed(player.Speed * 3.6f);
                        }
                    }
                    break;
                case State.Crashed:
                    player.Tick(dt);
                    track.UpdateTrack(player.Z);
                    crashT += dt;
                    if (pendingCrashEvt && crashT >= 0.9f)
                    {
                        pendingCrashEvt = false;
                        GameEvents.RaisePlayerCrashed(pendingResult);
                    }
                    break;
                case State.Completed:
                    player.Tick(dt);
                    track.UpdateTrack(player.Z);
                    crashT += dt;
                    if (pendingDoneEvt && crashT >= 1.3f)
                    {
                        pendingDoneEvt = false;
                        GameEvents.RaiseProgress(1f);
                        GameEvents.RaiseLevelCompleted(pendingResult);
                    }
                    break;
                default:
                    break;
            }
        }

        void IntroTick(float dt)
        {
            introT += dt;
            if (introT > 0.3f)
            {
                bool tap = Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began);
                if (tap) { BeginRun(); return; }
            }
            if (introShadow == null)
            {
                introShadow = Art.Block("intro_shadow", new Color(0.13f, 0.15f, 0.25f, 1f));
                introShadow.transform.SetParent(transform, false);
            }
            float u = Mathf.Clamp01((introT - 0.2f) / 1.4f);
            u = u * u * (3f - 2f * u);
            introShadow.transform.position = new Vector3(Mathf.Lerp(-15f, 11f, u), 0.05f, 3f);
            introShadow.transform.localScale = new Vector3(2.4f, 0.04f, 9f);
            player.Visual.SetHop((introT - 1.4f) / 1.0f);
            player.IdleTick(0f);          // the cat waits on the tray until the player taps
        }

        void HideIntroShadow()
        {
            if (introShadow != null) { Destroy(introShadow); introShadow = null; }
        }

        void LateUpdate()
        {
            if (cam == null || player == null) return;
            float dt = Time.deltaTime;
            Vector3 pp = player.transform.position;
            Vector3 pos;
            Vector3 look;
            float fovT = 60f;

            if (state == State.Menu)
            {
                float ang = Mathf.Sin(Time.time * 0.3f) * 25f;
                pos = pp + Quaternion.Euler(0f, ang, 0f) * new Vector3(2.2f, 1.9f, -4.6f);
                look = pp + new Vector3(0f, 0.9f, 0f);
                fovT = 55f;
            }
            else if (state == State.Intro || state == State.Tutorial)
            {
                float u = Mathf.Clamp01(introT / IntroLength);
                float s = u * u * (3f - 2f * u);
                camGY = pp.y; camLY = level != null ? level.SurfaceAt(pp.z + 9f) : pp.y;
                pos = Vector3.Lerp(pp + new Vector3(3.2f, 2f, -5f), BehindPos(pp, 0f, camGY, 0f), s);
                look = Vector3.Lerp(pp + new Vector3(0f, 0.9f, 0f), BehindLook(pp, camLY, 0f), s);
                fovT = 58f;
            }
            else
            {
                float lat = level != null ? pp.x - level.CenterAt(pp.z) : pp.x;
                camX = Mathf.Lerp(camX, lat * 0.6f, 1f - Mathf.Exp(-6f * dt));
                float gy = level != null ? level.SurfaceAt(pp.z) : 0f;
                float gl = level != null ? level.SurfaceAt(pp.z + 9f) : 0f;
                camGY = Mathf.Lerp(camGY, gy, 1f - Exp6(dt));
                camLY = Mathf.Lerp(camLY, gl, 1f - Exp6(dt));
                bool ended = state == State.Crashed || state == State.Completed;
                float air = ended ? 0f : Mathf.Max(0f, pp.y - gy);   // frozen after the run ends: the cat bounces, the camera must not
                pos = BehindPos(pp, camX, camGY, air);
                float cb = level != null ? level.CenterAt(pp.z - 5.6f) : 0f, cf = level != null ? level.CenterAt(pp.z + 8f) : 0f;
                pos.x += cb;
                look = BehindLook(pp, camLY, air);
                look.x = cf + lat * 0.75f;
                float sp = Mathf.Clamp01((player.Speed - 12f) / 16f);
                fovT = ended ? 60f : 60f + sp * 10f + (player.TurboActive ? 8f : 0f);
            }

            fovCur = Mathf.Lerp(fovCur, fovT, 1f - Mathf.Exp(-4f * dt));
            cam.fieldOfView = fovCur;

            if (shake > 0f && dt > 0f)
            {
                shake -= dt;
                if (shake < 0f) shake = 0f;
                pos += UnityEngine.Random.insideUnitSphere * (shake * 0.7f);
            }
            Vector3 fwd = look - pos;
            if (fwd.sqrMagnitude < 0.0001f) fwd = Vector3.forward;
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation(fwd);
        }

        float camGY, camLY;
        static float Exp6(float dt) { return Mathf.Exp(-6f * dt); }

        // gy = smoothed ground height under the cat, so jumps lift the camera only part of the way
        // air = cat height above the ground below it: the camera rises with the jump so the cat stays framed
        static Vector3 BehindPos(Vector3 pp, float cx, float gy, float air)
        {
            return new Vector3(cx, gy + 3.0f + air * 0.9f, pp.z - 5.6f - air * 0.15f);
        }

        static Vector3 BehindLook(Vector3 pp, float aheadGround, float air)
        {
            return new Vector3(pp.x * 0.75f, aheadGround + 1.2f + air * 0.85f, pp.z + 8f);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && state == State.Playing) Pause();
        }

        void OnDestroy()
        {
            Time.timeScale = 1f;
            if (Services.Flow == (IGameFlow)this) Services.Flow = null;
        }
    }
}
