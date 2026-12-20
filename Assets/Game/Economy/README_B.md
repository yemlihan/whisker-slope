# Agent B modules (Economy / Monetization / Meta / Analytics / Localization)
Entry point: `WhiskerSlope.Economy.ServiceInstaller.Install(root)` (idempotent) builds all Services.* and ServicesExt.*.
All SDK code is stubbed. Real SDKs go behind scripting define symbols (Player Settings > Scripting Define Symbols):
- `WS_ADMOB`  -> Monetization/AdService.cs (skeleton in `Initialize`; AppLovin MAX or AdMob). Call after Consent. Rewarded stub only succeeds in Editor/dev builds.
- `WS_UNITY_IAP` -> Monetization/IapService.cs (com.unity.purchasing). Without it, release builds REFUSE purchases (stub grants only in Editor/DEVELOPMENT_BUILD).
- `WS_FIREBASE` -> Analytics/AnalyticsService.cs (commented LogEvent mapping). Remote Config: set `GameConfig.RemoteJsonProvider` or call `ApplyRemoteJson` ({"interstitialEveryNLevels":4,...}).
- SDK callbacks from other threads: always wrap in `MainThread.Post(...)`.
Tuning tables:
- Level reward = 100 + 10*level coins (Meta/Progress.cs). Interstitial: every 3rd completion, >=90 s apart, none until 5 levels done, never with removeAds (Economy/GameConfig.cs).
- Daily (Meta/DailyReward.cs): d0 250c, d1 25g, d2 500c, d3 50g, d4 750c, d5 75g, d6 150g + 2000c. Streak resets after 2 missed UTC days.
- Prices (Economy/Inventory.cs): skate 100g, carpet 150g, pizza 150g; chef 3000c, sunglasses 4000c, blue scarf 2500c.
- Tray upgrade coin costs 300/700/1500/3000 (levels 1-4); TrayStats: turbo duration +5%/lvl (max +20%), steering +4%/lvl (max +16%).
- IAP grants (Monetization/ProductGrants.cs): gems 50/110/250/600; coins 2000/12000; starter = 500g+5000c+tray_skate (once, marker "iap_starter_pack" in ownedItems); remove_ads sets SaveData.removeAds.
Save: persistentDataPath/save.json (+.bak, .tmp), debounced 0.5 s, flushed on pause/focus-loss/quit. Bump `SaveService.CurrentVersion` and edit `Migrate`.
Localization: Resources/Localization/<module>.<lang>.json; fallback lang -> en -> key. Non-EN/TR translations are machine-quality: native review needed before release.
