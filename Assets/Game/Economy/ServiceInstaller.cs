using UnityEngine;
using WhiskerSlope.Core;
using WhiskerSlope.Analytics;
using WhiskerSlope.Monetization;
using WhiskerSlope.Localization;
using WhiskerSlope.Meta;

namespace WhiskerSlope.Economy
{
    public static class ServiceInstaller
    {
        /// Idempotent: does nothing if the services already live on this root.
        public static void Install(GameObject root)
        {
            if (root == null) return;
            if (root.GetComponent<SaveService>() != null && Services.Save != null) return;

            if (root.GetComponent<MainThread>() == null) root.AddComponent<MainThread>();

            SaveService save = root.GetComponent<SaveService>();
            if (save == null) save = root.AddComponent<SaveService>();
            save.Init();
            Services.Save = save;

            GameConfig config = new GameConfig();
            config.RefreshFromProvider();
            Services.Config = config;

            Services.Analytics = new AnalyticsService();
            if (root.GetComponent<AnalyticsHooks>() == null) root.AddComponent<AnalyticsHooks>();

            Services.Wallet = new Wallet();
            Services.Loc = new LocalizationService(save);
            Services.Consent = new ConsentService();

            AdService ads = root.GetComponent<AdService>();
            if (ads == null) ads = root.AddComponent<AdService>();
            Services.Ads = ads;
            Services.Iap = new IapService();

            ServicesExt.Inventory = new Inventory();
            ServicesExt.Daily = new WhiskerSlope.Meta.DailyReward();
            ServicesExt.Progress = new WhiskerSlope.Meta.Progress();

            Services.Ads.Initialize(null);
            Services.Iap.Initialize(null);
        }
    }
}
