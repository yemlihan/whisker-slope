// Whisker Slope - UI root: canvas, event system, screen manager, popup stack, game-flow wiring.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WhiskerSlope.Core;

namespace WhiskerSlope.UI
{
    public static class UIData
    {
        public static int LevelCount
        {
            get { return Mathf.Max(1, WhiskerSlope.Gameplay.LevelCatalog.Count); }
        }

        public static int Highest
        {
            get
            {
                int h = 0;
                if (ServicesExt.Progress != null) h = ServicesExt.Progress.HighestUnlockedLevel;
                else if (Services.Save != null && Services.Save.Data != null) h = Services.Save.Data.highestUnlockedLevel;
                return Mathf.Clamp(h, 0, LevelCount - 1);
            }
        }

        public static int Stars(int level)
        {
            if (ServicesExt.Progress != null) return ServicesExt.Progress.StarsFor(level);
            var d = Services.Save != null ? Services.Save.Data : null;
            if (d != null && d.levelStars != null && level >= 0 && level < d.levelStars.Length) return d.levelStars[level];
            return 0;
        }

        public static bool RemoveAds
        {
            get { return Services.Save != null && Services.Save.Data != null && Services.Save.Data.removeAds; }
        }
    }

    public abstract class ScreenBase : MonoBehaviour
    {
        [NonSerialized] public UIRoot ui;
        [NonSerialized] public RectTransform Rt;
        [NonSerialized] public RectTransform Safe;

        internal void Init(UIRoot root)
        {
            ui = root;
            Rt = (RectTransform)transform;
            UIB.Stretch(Rt);
            Safe = UIB.Rect("Safe", Rt);
            UIB.Stretch(Safe);
            Safe.gameObject.AddComponent<SafeAreaFitter>();
            Build();
            if (Services.Loc != null) Services.Loc.OnLanguageChanged += HandleLang;
        }

        void HandleLang() { Refresh(); }

        protected virtual void OnDestroy()
        {
            if (Services.Loc != null) Services.Loc.OnLanguageChanged -= HandleLang;
        }

        protected abstract void Build();
        public virtual void Refresh() { }
        public virtual void OnShow() { }
        public virtual void OnHide() { }
        public virtual void OnBack() { }
    }

    public class UIRoot : MonoBehaviour
    {
        public static UIRoot Instance { get; private set; }

        public RectTransform ScreenLayer, PopupLayer, ToastLayer;
        readonly Dictionary<Type, ScreenBase> screens = new Dictionary<Type, ScreenBase>();
        readonly List<PopupBase> popups = new List<PopupBase>();
        ScreenBase current;
        Image fade;
        bool transitioning;
        const float FadeTime = 0.18f;
        public int CurrentLevel { get; private set; }

        public static UIRoot Create(GameObject root)
        {
            if (Instance != null) return Instance;
            var go = new GameObject("WhiskerSlope.UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(root.transform, false);
            go.layer = LayerMask.NameToLayer("UI");

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                es.transform.SetParent(root.transform, false);
            }

            var ui = go.AddComponent<UIRoot>();
            ui.Init();
            ui.Show<SplashScreen>();
            return ui;
        }

        void Init()
        {
            Instance = this;
            ScreenLayer = UIB.Rect("Screens", transform);
            UIB.Stretch(ScreenLayer);
            PopupLayer = UIB.Rect("Popups", transform);
            UIB.Stretch(PopupLayer);
            ToastLayer = UIB.Rect("Toasts", transform);
            UIB.Stretch(ToastLayer);
            fade = UIB.Img(transform, "Fade", UISprites.Solid(), new Color(0, 0, 0, 0), false);
            UIB.Stretch(fade.rectTransform);
            GameEvents.LevelStarted += OnLevelStarted;
            GameEvents.PlayerCrashed += OnCrashed;
            GameEvents.LevelCompleted += OnCompleted;
        }

        void OnDestroy()
        {
            GameEvents.LevelStarted -= OnLevelStarted;
            GameEvents.PlayerCrashed -= OnCrashed;
            GameEvents.LevelCompleted -= OnCompleted;
            if (Instance == this) Instance = null;
        }

        // ---------- screens ----------
        public T Show<T>() where T : ScreenBase
        {
            ScreenBase s;
            if (!screens.TryGetValue(typeof(T), out s) || s == null)
            {
                var go = new GameObject(typeof(T).Name, typeof(RectTransform));
                go.transform.SetParent(ScreenLayer, false);
                var t = go.AddComponent<T>();
                t.Init(this);
                s = t;
                screens[typeof(T)] = s;
            }
            if (current != s)
            {
                if (current != null)
                {
                    current.OnHide();
                    current.gameObject.SetActive(false);
                }
                current = s;
                s.gameObject.SetActive(true);
                s.transform.SetAsLastSibling();
                s.OnShow();
                if (Services.Analytics != null) Services.Analytics.Event(WhiskerSlope.Analytics.AnalyticsEvents.ScreenView, ("screen", typeof(T).Name));
            }
            s.Refresh();
            return (T)s;
        }

        public bool IsCurrent<T>() where T : ScreenBase { return current != null && current.GetType() == typeof(T); }

        // ---------- popups ----------
        internal void RegisterPopup(PopupBase p) { popups.Add(p); if (Services.Analytics != null) Services.Analytics.Event(WhiskerSlope.Analytics.AnalyticsEvents.PopupView, ("popup", p.GetType().Name)); }
        internal void UnregisterPopup(PopupBase p) { popups.Remove(p); }
        public bool HasPopup<T>() where T : PopupBase
        {
            for (int i = 0; i < popups.Count; i++) if (popups[i] != null && popups[i] is T) return true;
            return false;
        }
        public T OpenPopup<T>() where T : PopupBase { return PopupBase.Open<T>(this, null); }
        public T OpenPopup<T>(object data) where T : PopupBase { return PopupBase.Open<T>(this, data); }

        public void CloseAllPopups()
        {
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                if (popups[i] != null) Destroy(popups[i].gameObject);
            }
            popups.Clear();
        }

        public void Toast(string text) { ToastView.Show(ToastLayer, text); }

        // ---------- flow ----------
        public void OnSplashDone()
        {
            var d = Services.Save != null ? Services.Save.Data : null;
            if (d != null && !d.consentAsked) OpenPopup<ConsentPopup>();
            else Show<HomeScreen>();
        }

        public void RunConsent()
        {
            Action done = () =>
            {
                var d = Services.Save != null ? Services.Save.Data : null;
                if (d != null) { d.consentAsked = true; Services.Save.Save(); }
                Show<HomeScreen>();
            };
            if (Services.Consent != null) Services.Consent.EnsureConsent(done);
            else done();
        }

        public bool InTransition { get { return transitioning; } }

        // fade to black, run the switch while the screen is hidden, fade back in; input is blocked meanwhile
        void RunTransition(Action mid)
        {
            if (transitioning) return;
            StartCoroutine(TransitionRoutine(mid));
        }

        IEnumerator TransitionRoutine(Action mid)
        {
            transitioning = true;
            fade.raycastTarget = true;
            yield return FadeTo(1f);
            try { if (mid != null) mid(); }
            catch (Exception e) { Debug.LogException(e); }
            yield return null;               // let a few frames render under the black so the new scene is built before it shows
            yield return null;
            yield return null;
            yield return FadeTo(0f);
            fade.raycastTarget = false;
            transitioning = false;
        }

        IEnumerator FadeTo(float target)
        {
            float from = fade.color.a, t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / FadeTime;
                fade.color = new Color(0, 0, 0, Mathf.Lerp(from, target, Mathf.Clamp01(t)));
                yield return null;
            }
            fade.color = new Color(0, 0, 0, target);
        }

        public void GoHome() { GoHome(null); }

        public void GoHome(Action afterShown)
        {
            RunTransition(() =>
            {
                CloseAllPopups();
                if (Services.Flow != null) Services.Flow.GoHome();
                Show<HomeScreen>();
                if (afterShown != null) afterShown();
            });
        }

        public void BeginLevel(int index)
        {
            if (transitioning) return;
            if (Services.Flow == null) { Toast(Services.T("generic.loading")); return; }
            if (IntroStoryPopup.Due(index) && !HasPopup<IntroStoryPopup>()) { OpenPopup<IntroStoryPopup>(index); return; }
            if (StoryPopup.Due(index) && !HasPopup<StoryPopup>()) { OpenPopup<StoryPopup>(index); return; }
            CurrentLevel = index;
            RunTransition(() =>
            {
                CloseAllPopups();
                Services.Flow.StartLevel(index);
                EnterGameplay();
            });
        }

        public void RetryLevel()
        {
            RunTransition(() =>
            {
                CloseAllPopups();
                if (Services.Flow != null) Services.Flow.Retry();
                EnterGameplay();
            });
        }

        public void EnterGameplay()
        {
            if (Services.Flow != null && Services.Flow.IsPlaying) Show<HudScreen>();
            else Show<IntroOverlay>();
        }

        // Flow.StartLevel/Retry raise LevelStarted before the flow state is final (Menu/Crashed); showing a screen here
        // flashed the intro overlay on every retry. The caller (BeginLevel/RetryLevel) shows the right screen afterwards.
        void OnLevelStarted(int i)
        {
            CurrentLevel = i;
            CloseAllPopups();
        }

        void OnCrashed(LevelResult r)
        {
            if (!IsCurrent<HudScreen>()) Show<HudScreen>();
            if (!HasPopup<OopsPopup>()) OpenPopup<OopsPopup>(r);
        }

        void OnCompleted(LevelResult r)
        {
            if (!IsCurrent<HudScreen>()) Show<HudScreen>();
            if (!HasPopup<CompletePopup>()) OpenPopup<CompletePopup>(r);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && !transitioning)
            {
                for (int i = popups.Count - 1; i >= 0; i--)
                {
                    if (popups[i] != null) { popups[i].OnBack(); return; }
                    popups.RemoveAt(i);
                }
                if (current != null) current.OnBack();
            }
        }
    }
}
