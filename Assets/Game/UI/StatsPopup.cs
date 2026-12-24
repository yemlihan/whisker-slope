using UnityEngine;
using UnityEngine.UI;
using WhiskerSlope.Core;

namespace WhiskerSlope.UI
{
    /// Hidden, device-only usage counters (open: Settings, tap the title 7 times).
    public class StatsPopup : PopupBase
    {
        protected override Vector2 CardSize { get { return new Vector2(960, 1400); } }
        protected override void Build(RectTransform card)
        {
            var close = GlossyButton.Create(card, "Close", BtnColor.Red, null, 100, 100, 40, "x", Close, false);
            UIB.At(close.GetComponent<RectTransform>(), 1f, 1f, 10, 30, 100, 100);
            var t = UIB.Txt(card, "Report", "Stats\n\n" + WhiskerSlope.Analytics.AnalyticsService.Report(), 34, UIC.Navy, TextAnchor.UpperLeft, false);
            UIB.At(t.rectTransform, 0.5f, 1f, 0, -60, 860, 1280);
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
        }
    }
}
