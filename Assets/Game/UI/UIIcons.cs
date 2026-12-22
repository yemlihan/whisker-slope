// Whisker Slope - tiny icons composed from generated shapes (placeholder art).
using UnityEngine;
using UnityEngine.UI;

namespace WhiskerSlope.UI
{
    public static class UIIcons
    {
        /// Places an image in unit coordinates (0..1) inside the icon root.
        public static Image Shp(RectTransform root, Sprite s, float cx, float cy, float w, float h, float rot, Color tint)
        {
            var im = UIB.Img(root, "s", s, tint, false);
            var rt = im.rectTransform;
            rt.anchorMin = new Vector2(cx - w * 0.5f, cy - h * 0.5f);
            rt.anchorMax = new Vector2(cx + w * 0.5f, cy + h * 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localEulerAngles = new Vector3(0, 0, rot);
            return im;
        }

        static void Rc(RectTransform r, Color c, float cx, float cy, float w, float h, float rot)
        {
            Shp(r, UISprites.Flat(c), cx, cy, w, h, rot, Color.white);
        }

        static void Ci(RectTransform r, Color c, float cx, float cy, float d)
        {
            Shp(r, UISprites.FlatCircle(c), cx, cy, d, d, 0f, Color.white);
        }

        static void Tri(RectTransform r, Color c, float cx, float cy, float w, float h, float rot)
        {
            Shp(r, UISprites.Triangle(c), cx, cy, w, h, rot, Color.white);
        }

        // hand-drawn art (Resources/UI/icon_*.png); anything not listed falls back to the shape-built icon
        static readonly System.Collections.Generic.Dictionary<string, string> ArtIcons = new System.Collections.Generic.Dictionary<string, string>
        {
            { "coin", "icon_coin" }, { "gem", "icon_gem" }, { "gear", "icon_gear" }, { "lock", "icon_lock" },
            { "check", "icon_check" }, { "cat", "icon_cat" }, { "daily", "icon_gift" },
            { "bolt", "icon_bolt" }, { "chest", "icon_chest" }, { "rocket", "icon_rocket" }, { "calendar", "icon_calendar" }, { "snow", "icon_snow" },
            { "garage", "icon_garage" }, { "shop", "icon_shop" }, { "ad", "icon_ad" }, { "flag", "icon_flag" }, { "flame", "icon_flame" },
            { "clock", "icon_clock" }, { "sled", "icon_sled" }, { "tube", "icon_tube" }, { "skate", "icon_skate" }, { "carpet", "icon_carpet" }, { "coins", "icon_coins" }
        };

        public static RectTransform Make(string kind, Transform parent, float size)
        {
            var root = UIB.Rect("icon_" + kind, parent);
            root.sizeDelta = new Vector2(size, size);
            string artName;
            if (ArtIcons.TryGetValue(kind, out artName))
            {
                Sprite artSprite = Resources.Load<Sprite>("UI/" + artName);
                if (artSprite != null)
                {
                    var ai = UIB.Img(root, "art", artSprite, Color.white, false);
                    ai.preserveAspect = true;
                    UIB.Stretch(ai.rectTransform);
                    return root;
                }
            }
            Color W = Color.white;
            switch (kind)
            {
                case "coin":
                    Ci(root, UIC.Gold, 0.5f, 0.5f, 0.92f);
                    Ci(root, UIC.Shade(UIC.Gold, 0.85f), 0.5f, 0.5f, 0.58f);
                    break;
                case "gem":
                    Rc(root, UIC.Blue, 0.5f, 0.5f, 0.62f, 0.62f, 45f);
                    Ci(root, UIC.Lighten(UIC.Blue, 0.7f), 0.42f, 0.6f, 0.14f);
                    break;
                case "gear":
                    Rc(root, UIC.Gray, 0.5f, 0.5f, 0.95f, 0.26f, 0f);
                    Rc(root, UIC.Gray, 0.5f, 0.5f, 0.95f, 0.26f, 45f);
                    Rc(root, UIC.Gray, 0.5f, 0.5f, 0.95f, 0.26f, 90f);
                    Rc(root, UIC.Gray, 0.5f, 0.5f, 0.95f, 0.26f, 135f);
                    Ci(root, UIC.Gray, 0.5f, 0.5f, 0.68f);
                    Ci(root, UIC.Navy, 0.5f, 0.5f, 0.28f);
                    break;
                case "shop":
                    Shp(root, UISprites.Ring(UIC.Navy), 0.5f, 0.66f, 0.5f, 0.5f, 0f, W);
                    Rc(root, UIC.Orange, 0.5f, 0.38f, 0.82f, 0.62f, 0f);
                    break;
                case "garage":
                    Rc(root, UIC.Orange, 0.5f, 0.66f, 0.5f, 0.3f, 0f);
                    Rc(root, UIC.Blue, 0.5f, 0.42f, 0.95f, 0.28f, 0f);
                    Ci(root, UIC.Navy, 0.25f, 0.22f, 0.24f);
                    Ci(root, UIC.Navy, 0.75f, 0.22f, 0.24f);
                    break;
                case "daily":
                    Rc(root, UIC.Red, 0.5f, 0.36f, 0.8f, 0.5f, 0f);
                    Rc(root, UIC.Red, 0.5f, 0.66f, 0.92f, 0.2f, 0f);
                    Rc(root, UIC.Gold, 0.5f, 0.5f, 0.14f, 0.84f, 0f);
                    Ci(root, UIC.Gold, 0.38f, 0.86f, 0.22f);
                    Ci(root, UIC.Gold, 0.62f, 0.86f, 0.22f);
                    break;
                case "pause":
                    Rc(root, W, 0.33f, 0.5f, 0.22f, 0.72f, 0f);
                    Rc(root, W, 0.67f, 0.5f, 0.22f, 0.72f, 0f);
                    break;
                case "home":
                    Rc(root, W, 0.5f, 0.3f, 0.56f, 0.42f, 0f);
                    Tri(root, UIC.Cream, 0.5f, 0.7f, 0.92f, 0.5f, 0f);
                    break;
                case "play":
                    Tri(root, W, 0.55f, 0.5f, 0.8f, 0.8f, -90f);
                    break;
                case "back":
                    Tri(root, W, 0.45f, 0.5f, 0.8f, 0.8f, 90f);
                    break;
                case "retry":
                    Shp(root, UISprites.Ring(W), 0.5f, 0.5f, 0.85f, 0.85f, 0f, W);
                    Tri(root, W, 0.82f, 0.72f, 0.34f, 0.34f, -60f);
                    break;
                case "bolt":
                    Tri(root, UIC.Gold, 0.5f, 0.72f, 0.7f, 0.5f, 0f);
                    Tri(root, UIC.Gold, 0.5f, 0.32f, 0.7f, 0.5f, 0f);
                    break;
                case "flag":
                    Rc(root, UIC.Navy, 0.28f, 0.5f, 0.12f, 0.92f, 0f);
                    Tri(root, UIC.Red, 0.6f, 0.72f, 0.5f, 0.5f, -90f);
                    break;
                case "paw":
                    Ci(root, W, 0.5f, 0.34f, 0.5f);
                    Ci(root, W, 0.2f, 0.62f, 0.2f);
                    Ci(root, W, 0.4f, 0.8f, 0.2f);
                    Ci(root, W, 0.6f, 0.8f, 0.2f);
                    Ci(root, W, 0.8f, 0.62f, 0.2f);
                    break;
                case "lock":
                    Shp(root, UISprites.Ring(UIC.Navy), 0.5f, 0.66f, 0.5f, 0.55f, 0f, W);
                    Rc(root, UIC.Gray, 0.5f, 0.36f, 0.72f, 0.5f, 0f);
                    Ci(root, UIC.Navy, 0.5f, 0.36f, 0.14f);
                    break;
                case "check":
                    Rc(root, UIC.Green, 0.32f, 0.42f, 0.2f, 0.42f, -45f);
                    Rc(root, UIC.Green, 0.58f, 0.5f, 0.2f, 0.78f, 45f);
                    break;
                case "x":
                    Rc(root, W, 0.5f, 0.5f, 0.2f, 0.9f, 45f);
                    Rc(root, W, 0.5f, 0.5f, 0.2f, 0.9f, -45f);
                    break;
                case "ad":
                    Rc(root, W, 0.5f, 0.5f, 0.9f, 0.64f, 0f);
                    Tri(root, UIC.Blue, 0.54f, 0.5f, 0.36f, 0.36f, -90f);
                    break;
                case "noads":
                    Shp(root, UISprites.Ring(UIC.Red), 0.5f, 0.5f, 0.95f, 0.95f, 0f, W);
                    Rc(root, UIC.Red, 0.5f, 0.5f, 0.16f, 0.9f, 45f);
                    break;
                case "cat":
                    Tri(root, UIC.Orange, 0.2f, 0.82f, 0.34f, 0.38f, -12f);
                    Tri(root, UIC.Orange, 0.8f, 0.82f, 0.34f, 0.38f, 12f);
                    Ci(root, UIC.Orange, 0.5f, 0.46f, 0.84f);
                    Ci(root, UIC.Navy, 0.34f, 0.52f, 0.13f);
                    Ci(root, UIC.Navy, 0.66f, 0.52f, 0.13f);
                    Ci(root, new Color(1f, 0.55f, 0.65f, 1f), 0.5f, 0.38f, 0.1f);
                    Rc(root, UIC.Navy, 0.14f, 0.38f, 0.22f, 0.025f, 8f);
                    Rc(root, UIC.Navy, 0.14f, 0.3f, 0.22f, 0.025f, -8f);
                    Rc(root, UIC.Navy, 0.86f, 0.38f, 0.22f, 0.025f, -8f);
                    Rc(root, UIC.Navy, 0.86f, 0.3f, 0.22f, 0.025f, 8f);
                    break;
                default:
                    Ci(root, UIC.Gray, 0.5f, 0.5f, 0.8f);
                    break;
            }
            return root;
        }
    }
}
