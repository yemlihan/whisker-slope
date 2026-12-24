// Whisker Slope - reusable UI widgets built entirely in code (uGUI, legacy Text).
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WhiskerSlope.Core;

namespace WhiskerSlope.UI
{
    // ---------- builder helpers ----------
    public static class UIB
    {
        public static bool Rtl { get { return Services.Loc != null && Services.Loc.IsRtl; } }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
        }

        /// Anchor+pivot at (ax,ay); x,y = offset from that anchor point; w,h = size.
        public static void At(RectTransform rt, float ax, float ay, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(ax, ay);
            rt.anchorMax = new Vector2(ax, ay);
            rt.pivot = new Vector2(ax, ay);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        public static void MirrorIfRtl(RectTransform rt)
        {
            if (!Rtl) return;
            Vector2 amin = rt.anchorMin, amax = rt.anchorMax, p = rt.pivot, ap = rt.anchoredPosition;
            rt.anchorMin = new Vector2(1f - amax.x, amin.y);
            rt.anchorMax = new Vector2(1f - amin.x, amax.y);
            rt.pivot = new Vector2(1f - p.x, p.y);
            rt.anchoredPosition = new Vector2(-ap.x, ap.y);
        }

        public static Image Img(Transform parent, string name, Sprite s, Color c, bool raycast)
        {
            var rt = Rect(name, parent);
            var im = rt.gameObject.AddComponent<Image>();
            im.sprite = s;
            im.color = c;
            im.raycastTarget = raycast;
            im.type = (s != null && s.border.sqrMagnitude > 0.5f) ? Image.Type.Sliced : Image.Type.Simple;
            return im;
        }

        public static Text Txt(Transform parent, string name, string raw, int size, Color col, TextAnchor anchor, bool outline)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = size >= UIType.H2 ? UISprites.TitleFont : UISprites.Font;
            t.fontSize = size;
            t.fontStyle = FontStyle.Normal;   // UI/Font.ttf is already ExtraBold
            t.alignment = anchor;
            t.color = col;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Max(10, size / 2);
            t.resizeTextMaxSize = size;
            t.supportRichText = false;
            t.text = raw ?? "";
            if (outline)
            {
                var ol = rt.gameObject.AddComponent<Outline>();
                ol.effectColor = new Color(0.07f, 0.15f, 0.30f, 0.9f);
                float d = Mathf.Max(1.5f, size * 0.032f);
                ol.effectDistance = new Vector2(d, -d);
            }
            return t;
        }

        public static LocText LText(Transform parent, string name, string key, int size, Color col, TextAnchor anchor, bool outline, params object[] args)
        {
            var t = Txt(parent, name, "", size, col, anchor, outline);
            var lt = t.gameObject.AddComponent<LocText>();
            lt.SetKey(key, args);
            return lt;
        }

        public static Image Panel(Transform parent, string name, float w, float h)
        {
            var im = Img(parent, name, UISprites.CreamPanel(), Color.white, true);
            im.rectTransform.sizeDelta = new Vector2(w, h);
            return im;
        }

        public static Image Banner(Transform parent, string name, string key, float w, float h, Color baseColor, int fontSize)
        {
            var im = Img(parent, name, UISprites.Soft("sban_" + ColorUtility.ToHtmlStringRGB(baseColor), 36, baseColor, false), Color.white, false);
            im.rectTransform.sizeDelta = new Vector2(w, h);
            var sd = im.gameObject.AddComponent<Shadow>();
            sd.effectColor = new Color(0, 0, 0, 0.2f);
            sd.effectDistance = new Vector2(0, -5);
            if (key != null)
            {
                var lt = LText(im.transform, "Label", key, fontSize, Color.white, TextAnchor.MiddleCenter, true);
                Stretch(lt.GetComponent<RectTransform>());
                lt.GetComponent<RectTransform>().offsetMin = new Vector2(20, 8);
                lt.GetComponent<RectTransform>().offsetMax = new Vector2(-20, -8);
            }
            return im;
        }

        public static ScrollRect Scroll(Transform parent, string name, bool vertical)
        {
            var rt = Rect(name, parent);
            var sr = rt.gameObject.AddComponent<ScrollRect>();
            var vp = Rect("Viewport", rt);
            Stretch(vp);
            var vpImg = vp.gameObject.AddComponent<Image>();
            vpImg.color = new Color(1, 1, 1, 0.003f);
            vpImg.raycastTarget = true;
            vp.gameObject.AddComponent<RectMask2D>();
            var content = Rect("Content", vp);
            if (vertical)
            {
                content.anchorMin = new Vector2(0, 1);
                content.anchorMax = new Vector2(1, 1);
                content.pivot = new Vector2(0.5f, 1f);
                content.offsetMin = new Vector2(0, 0);
                content.offsetMax = new Vector2(0, 0);
            }
            sr.viewport = vp;
            sr.content = content;
            sr.horizontal = !vertical;
            sr.vertical = vertical;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 40f;
            sr.inertia = true;
            return sr;
        }

        public static Image GradientBg(Transform parent, Color top, Color bottom, float alpha)
        {
            var im = Img(parent, "Bg", UISprites.Gradient(top, bottom), new Color(1, 1, 1, alpha), true);
            Stretch(im.rectTransform);
            im.rectTransform.SetAsFirstSibling();   // draw behind the Safe layer content
            return im;
        }
    }

    // ---------- localized text ----------
    public class LocText : MonoBehaviour
    {
        string key;
        object[] args;
        bool raw;
        string rawText;
        Text txt;

        public Text Text { get { if (txt == null) txt = GetComponent<Text>(); return txt; } }

        public void SetKey(string k, params object[] a)
        {
            key = k; args = a; raw = false;
            Apply();
        }

        public void SetRaw(string s)
        {
            raw = true; rawText = s;
            Apply();
        }

        void OnEnable()
        {
            if (Services.Loc != null) Services.Loc.OnLanguageChanged += Apply;
            Apply();
        }

        void OnDisable()
        {
            if (Services.Loc != null) Services.Loc.OnLanguageChanged -= Apply;
        }

        void Apply()
        {
            Text t = Text;
            if (t == null) return;
            if (raw) t.text = rawText ?? "";
            else if (!string.IsNullOrEmpty(key))
            {
                if (args != null && args.Length > 0) t.text = Services.T(key, args);
                else t.text = Services.T(key);
            }
        }
    }

    // ---------- safe area ----------
    public class SafeAreaFitter : MonoBehaviour
    {
        Rect last;
        Vector2Int lastScreen;

        void Update()
        {
            Rect sa = Screen.safeArea;
            var scr = new Vector2Int(Screen.width, Screen.height);
            if (sa == last && scr == lastScreen) return;
            last = sa; lastScreen = scr;
            if (scr.x <= 0 || scr.y <= 0) return;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(sa.xMin / scr.x, sa.yMin / scr.y);
            rt.anchorMax = new Vector2(sa.xMax / scr.x, sa.yMax / scr.y);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }

    public class ClickCatcher : MonoBehaviour, IPointerClickHandler
    {
        public Action OnClick;
        public void OnPointerClick(PointerEventData e) { if (OnClick != null) OnClick(); }
    }

    // ---------- glossy button ----------
    public class GlossyButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IPointerClickHandler
    {
        public static event Action ClickSound;   // raised on every button press (Sfx plays the click)
        public static void RaiseClick() { if (ClickSound != null) ClickSound(); }

        public Action OnClick;
        public Image Bg;
        public LocText Label;
        public bool Pulse;
        Color baseColor = Color.white;
        bool interactable = true;
        bool down;
        float pulseT;

        public bool Interactable
        {
            get { return interactable; }
            set
            {
                interactable = value;
                if (Bg != null) Bg.color = value ? baseColor : new Color(baseColor.r * 0.6f, baseColor.g * 0.6f, baseColor.b * 0.6f, baseColor.a);
            }
        }

        public void SetSprite(Sprite s) { if (Bg != null) { Bg.sprite = s; } }
        public void SetRaw(string s) { if (Label != null) Label.SetRaw(s); }
        public void SetKey(string k, params object[] a) { if (Label != null) Label.SetKey(k, a); }

        public static GlossyButton Attach(Image bg, Action onClick)
        {
            var b = bg.gameObject.AddComponent<GlossyButton>();
            b.Bg = bg;
            b.baseColor = bg.color;
            b.OnClick = onClick;
            bg.raycastTarget = true;
            return b;
        }

        public static GlossyButton Create(Transform parent, string name, BtnColor color, string key, float w, float h,
            int fontSize, string icon, Action onClick, bool iconTop)
        {
            // round pause / close buttons come with the glyph already drawn in the art
            Sprite roundArt = null;
            if (key == null && (icon == "pause" || icon == "x"))
                roundArt = Resources.Load<Sprite>("UI/round_" + (icon == "x" ? "close" : "pause"));
            var im = UIB.Img(parent, name, roundArt != null ? roundArt : UISprites.Button(color), Color.white, true);
            im.rectTransform.sizeDelta = new Vector2(w, h);
            var sd = im.gameObject.AddComponent<Shadow>();
            sd.effectColor = new Color(0, 0, 0, 0.2f);
            sd.effectDistance = new Vector2(0, -5);
            var btn = Attach(im, onClick);
            var rt = im.rectTransform;

            if (icon != null && roundArt == null)
            {
                if (key == null)
                {
                    float s = Mathf.Min(w, h) * 0.62f;
                    var ic = UIIcons.Make(icon, rt, s);
                    UIB.At(ic, 0.5f, 0.5f, 0, 0, s, s);
                }
                else if (iconTop)
                {
                    float s = Mathf.Min(w, h * 0.6f) * 0.8f;
                    var ic = UIIcons.Make(icon, rt, s);
                    UIB.At(ic, 0.5f, 1f, 0, -h * 0.07f, s, s);
                }
                else
                {
                    float s = h * 0.55f;
                    var ic = UIIcons.Make(icon, rt, s);
                    UIB.At(ic, 0f, 0.5f, h * 0.22f, 0, s, s);
                }
            }
            if (key != null)
            {
                var lt = UIB.LText(rt, "Label", key, fontSize, Color.white, TextAnchor.MiddleCenter, true);
                var lrt = lt.GetComponent<RectTransform>();
                UIB.Stretch(lrt);
                if (iconTop) { lrt.offsetMin = new Vector2(8, 6); lrt.offsetMax = new Vector2(-8, -h * 0.62f); }
                else if (icon != null) { lrt.offsetMin = new Vector2(h * 0.85f, 6); lrt.offsetMax = new Vector2(-16, -6); }
                else { lrt.offsetMin = new Vector2(16, 6); lrt.offsetMax = new Vector2(-16, -6); }
                btn.Label = lt;
            }
            return btn;
        }

        void Update()
        {
            float target = down ? 0.92f : 1f;
            if (Pulse && interactable && !down)
            {
                pulseT += Time.unscaledDeltaTime;
                target = 1f + 0.04f * Mathf.Sin(pulseT * 5f);
            }
            float s = Mathf.Lerp(transform.localScale.x, target, Mathf.Clamp01(Time.unscaledDeltaTime * 18f));
            transform.localScale = new Vector3(s, s, 1f);
        }

        public void OnPointerDown(PointerEventData e) { if (interactable) down = true; }
        public void OnPointerUp(PointerEventData e) { down = false; }
        public void OnPointerExit(PointerEventData e) { down = false; }
        public void OnPointerClick(PointerEventData e)
        {
            if (!interactable) return;
            if (ClickSound != null) ClickSound();
            if (Services.Analytics != null)
            {
                var pop = GetComponentInParent<PopupBase>();
                var scr = GetComponentInParent<ScreenBase>();
                string where = pop != null ? pop.GetType().Name : (scr != null ? scr.GetType().Name : "hud");
                Services.Analytics.Event(WhiskerSlope.Analytics.AnalyticsEvents.Tap, ("button", gameObject.name), ("screen", where));
            }
            if (OnClick != null) OnClick();
        }
    }

    // ---------- progress bar ----------
    public class ProgressBar : MonoBehaviour
    {
        RectTransform fill;
        float v;

        public float Value
        {
            get { return v; }
            set
            {
                v = Mathf.Clamp01(value);
                if (fill == null) return;
                fill.gameObject.SetActive(v > 0.02f);
                fill.anchorMax = new Vector2(v, 1f);
            }
        }

        public static ProgressBar Create(Transform parent, string name, float w, float h, Color fillColor)
        {
            var bg = UIB.Img(parent, name, UISprites.BarBg(), Color.white, false);
            bg.rectTransform.sizeDelta = new Vector2(w, h);
            var pb = bg.gameObject.AddComponent<ProgressBar>();
            var f = UIB.Img(bg.transform, "Fill", UISprites.BarFill(fillColor), Color.white, false);
            pb.fill = f.rectTransform;
            pb.fill.anchorMin = new Vector2(0, 0);
            pb.fill.anchorMax = new Vector2(0, 1);
            pb.fill.pivot = new Vector2(0, 0.5f);
            pb.fill.offsetMin = new Vector2(4, 4);
            pb.fill.offsetMax = new Vector2(-4, -4);
            pb.Value = 0f;
            return pb;
        }
    }

    // ---------- counter pill ----------
    public class CounterPill : MonoBehaviour
    {
        public Text Value;
        public string Kind;       // "coin" or "gem"
        public bool AutoWallet;
        public GlossyButton Plus;

        public static CounterPill Create(Transform parent, string name, string kind, float w, float h, bool autoWallet)
        {
            var bg = UIB.Img(parent, name, UISprites.Soft("scnt", 40, UIC.Dark, true), Color.white, false);
            bg.rectTransform.sizeDelta = new Vector2(w, h);
            var cp = bg.gameObject.AddComponent<CounterPill>();
            cp.Kind = kind;
            cp.AutoWallet = autoWallet;
            cp.Value = UIB.Txt(bg.transform, "Value", "0", (int)(h * 0.55f), Color.white, TextAnchor.MiddleCenter, true);
            var vrt = cp.Value.rectTransform;
            UIB.Stretch(vrt);
            vrt.offsetMin = new Vector2(h * 0.95f, 4);
            vrt.offsetMax = new Vector2(-h * 0.35f, -4);
            var ic = UIIcons.Make(kind, bg.transform, h * 1.1f);
            UIB.At(ic, 0f, 0.5f, -h * 0.1f, 0, h * 1.1f, h * 1.1f);
            cp.Hook();   // OnEnable already ran inside AddComponent, before AutoWallet / Value existed
            return cp;
        }

        public void SetValue(int n) { if (Value != null) Value.text = n.ToString(); }

        bool hooked;
        public void Hook()
        {
            if (!AutoWallet) return;
            if (!hooked && Services.Wallet != null) { Services.Wallet.OnChanged += Refresh; hooked = true; }
            Refresh();
        }

        void OnEnable() { Hook(); }

        void OnDisable()
        {
            if (hooked && Services.Wallet != null) Services.Wallet.OnChanged -= Refresh;
            hooked = false;
        }

        public void Refresh()
        {
            if (!AutoWallet) return;
            int n = 0;
            if (Services.Wallet != null) n = (Kind == "gem") ? Services.Wallet.Gems : Services.Wallet.Coins;
            else if (Services.Save != null && Services.Save.Data != null) n = (Kind == "gem") ? Services.Save.Data.gems : Services.Save.Data.coins;
            SetValue(n);
        }
    }

    // ---------- toggle ----------
    public class ToggleW : MonoBehaviour, IPointerClickHandler
    {
        public Action<bool> OnChanged;
        Image bg;
        RectTransform knob;
        float w, h, anim;
        bool on;

        public bool IsOn { get { return on; } }

        static readonly Color ToggleOff = new Color(0.72f, 0.78f, 0.86f, 1f);

        public static ToggleW Create(Transform parent, string name, float w, float h, bool initial)
        {
            var bg = UIB.Img(parent, name, UISprites.Soft("swpill", 64, Color.white, true), ToggleOff, true);
            bg.rectTransform.sizeDelta = new Vector2(w, h);
            var t = bg.gameObject.AddComponent<ToggleW>();
            t.bg = bg; t.w = w; t.h = h;
            var k = UIB.Img(bg.transform, "Knob", UISprites.Soft("swknob", 64, Color.white, false), Color.white, false);
            t.knob = k.rectTransform;
            t.knob.anchorMin = new Vector2(0, 0.5f);
            t.knob.anchorMax = new Vector2(0, 0.5f);
            t.knob.pivot = new Vector2(0.5f, 0.5f);
            t.knob.sizeDelta = new Vector2(h - 14, h - 14);
            t.on = initial;
            t.anim = initial ? 1f : 0f;
            t.Apply();
            return t;
        }

        public void Set(bool v) { on = v; }

        void Apply()
        {
            knob.anchoredPosition = new Vector2(Mathf.Lerp(h * 0.5f, w - h * 0.5f, anim), 0);
            bg.color = Color.Lerp(ToggleOff, UIC.Green, anim);
        }

        void Update()
        {
            float target = on ? 1f : 0f;
            if (!Mathf.Approximately(anim, target))
            {
                anim = Mathf.MoveTowards(anim, target, Time.unscaledDeltaTime * 8f);
                Apply();
            }
        }

        public void OnPointerClick(PointerEventData e)
        {
            on = !on;
            if (OnChanged != null) OnChanged(on);
        }
    }

    // ---------- slider ----------
    public class SliderW : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public Action<float> OnChanged;
        RectTransform track, fill, handle;
        float v;

        public float Value { get { return v; } set { v = Mathf.Clamp01(value); Apply(); } }

        public static SliderW Create(Transform parent, string name, float w, float h, float initial)
        {
            var bg = UIB.Img(parent, name, UISprites.Pill("wp_plain", Color.white, Color.white, Color.white), new Color(0.74f, 0.8f, 0.88f, 1f), true);
            bg.rectTransform.sizeDelta = new Vector2(w, h);
            var s = bg.gameObject.AddComponent<SliderW>();
            s.track = bg.rectTransform;
            var f = UIB.Img(bg.transform, "Fill", UISprites.Pill("wp_plain", Color.white, Color.white, Color.white), UIC.Green, false);
            s.fill = f.rectTransform;
            s.fill.anchorMin = new Vector2(0, 0);
            s.fill.anchorMax = new Vector2(0, 1);
            s.fill.pivot = new Vector2(0, 0.5f);
            s.fill.offsetMin = new Vector2(2, 2);
            s.fill.offsetMax = new Vector2(0, -2);
            var hd = UIB.Img(bg.transform, "Handle", UISprites.Circle("wc_handle", Color.white, new Color(0.93f, 0.95f, 0.98f, 1f), new Color(0.62f, 0.7f, 0.82f, 1f)), Color.white, false);
            s.handle = hd.rectTransform;
            s.handle.anchorMin = new Vector2(0, 0.5f);
            s.handle.anchorMax = new Vector2(0, 0.5f);
            s.handle.pivot = new Vector2(0.5f, 0.5f);
            s.handle.sizeDelta = new Vector2(h * 1.9f, h * 1.9f);
            s.v = Mathf.Clamp01(initial);
            s.Apply();
            return s;
        }

        void Apply()
        {
            float w = track.rect.width;
            if (w <= 1f) w = track.sizeDelta.x;
            float x = v * w;
            handle.anchoredPosition = new Vector2(x, 0);
            fill.offsetMax = new Vector2(Mathf.Max(x, 8f), -2f);
        }

        void Pick(PointerEventData e)
        {
            Vector2 local;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(track, e.position, e.pressEventCamera, out local))
            {
                v = Mathf.Clamp01(Mathf.InverseLerp(track.rect.xMin, track.rect.xMax, local.x));
                Apply();
                if (OnChanged != null) OnChanged(v);
            }
        }

        public void OnPointerDown(PointerEventData e) { Pick(e); }
        public void OnDrag(PointerEventData e) { Pick(e); }
    }

    // ---------- toast ----------
    public class ToastView : MonoBehaviour
    {
        CanvasGroup cg;
        float t;
        const float Life = 2.2f;

        public static void Show(Transform layer, string text)
        {
            var bg = UIB.Img(layer, "Toast", UISprites.Pill(null, UIC.Dark, UIC.Shade(UIC.Dark, 0.7f), UIC.Navy), Color.white, false);
            UIB.At(bg.rectTransform, 0.5f, 0.78f, 0, 0, 880, 130);
            var tx = UIB.Txt(bg.transform, "Text", text, 44, Color.white, TextAnchor.MiddleCenter, true);
            UIB.Stretch(tx.rectTransform);
            tx.rectTransform.offsetMin = new Vector2(30, 10);
            tx.rectTransform.offsetMax = new Vector2(-30, -10);
            var v = bg.gameObject.AddComponent<ToastView>();
            v.cg = bg.gameObject.AddComponent<CanvasGroup>();
            v.cg.blocksRaycasts = false;
            v.cg.interactable = false;
        }

        void Update()
        {
            t += Time.unscaledDeltaTime;
            float a = 1f;
            if (t < 0.2f) a = t / 0.2f;
            else if (t > Life - 0.4f) a = Mathf.Clamp01((Life - t) / 0.4f);
            cg.alpha = a;
            var rt = (RectTransform)transform;
            rt.anchoredPosition = new Vector2(0, Mathf.Min(t, 0.25f) * 60f);
            if (t >= Life) Destroy(gameObject);
        }
    }

    // ---------- popup base ----------
    public abstract class PopupBase : MonoBehaviour
    {
        protected UIRoot ui;
        protected RectTransform Card;
        protected object Data;
        Image dimmer;
        float t;
        bool closed;

        protected virtual Vector2 CardSize { get { return new Vector2(900, 1000); } }
        protected virtual bool DimmerCloses { get { return false; } }
        protected virtual bool CardBackground { get { return true; } }
        protected virtual float DimAlpha { get { return 0.62f; } }
        protected abstract void Build(RectTransform card);
        public virtual void OnBack() { Close(); }

        public static T Open<T>(UIRoot ui, object data) where T : PopupBase
        {
            var go = new GameObject(typeof(T).Name, typeof(RectTransform));
            go.transform.SetParent(ui.PopupLayer, false);
            UIB.Stretch((RectTransform)go.transform);
            var p = go.AddComponent<T>();
            p.ui = ui;
            p.Data = data;
            p.BuildBase();
            ui.RegisterPopup(p);
            return p;
        }

        void BuildBase()
        {
            dimmer = UIB.Img(transform, "Dimmer", UISprites.Solid(), new Color(0, 0, 0, 0f), true);
            UIB.Stretch(dimmer.rectTransform);
            if (DimmerCloses)
            {
                var cc = dimmer.gameObject.AddComponent<ClickCatcher>();
                cc.OnClick = Close;
            }
            Vector2 sz = CardSize;
            if (CardBackground)
            {
                var card = UIB.Panel(transform, "Card", sz.x, sz.y);
                Card = card.rectTransform;
            }
            else
            {
                Card = UIB.Rect("Card", transform);
            }
            UIB.At(Card, 0.5f, 0.5f, 0, 0, sz.x, sz.y);
            Card.pivot = new Vector2(0.5f, 0.5f);
            Card.localScale = Vector3.one * 0.6f;
            Build(Card);
        }

        void Update()
        {
            if (t < 1f)
            {
                t = Mathf.Min(1f, t + Time.unscaledDeltaTime / 0.28f);
                float c1 = 1.70158f, c3 = c1 + 1f;
                float x = t - 1f;
                float e = 1f + c3 * x * x * x + c1 * x * x;
                float s = Mathf.LerpUnclamped(0.6f, 1f, e);
                if (Card != null) Card.localScale = new Vector3(s, s, 1f);
                dimmer.color = new Color(0, 0, 0, DimAlpha * t);
            }
        }

        public void Close()
        {
            if (closed) return;
            closed = true;
            if (ui != null) ui.UnregisterPopup(this);
            Destroy(gameObject);
        }

        protected virtual void OnDestroy() { }
    }
}
