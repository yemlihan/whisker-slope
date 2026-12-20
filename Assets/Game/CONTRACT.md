# Whisker Slope - Module contract (read first)

Unity 6, C#, namespaces: WhiskerSlope.Core / .Gameplay / .Track / .Economy / .Monetization / .Meta / .Analytics / .Localization / .UI / .EditorTools
No scenes are hand-authored: `Bootstrapper` (Core) builds everything at runtime. One empty scene "Main" is created by an Editor script (Agent C) and added to Build Settings.
All visuals are PLACEHOLDER PRIMITIVES now (cubes/spheres/capsules, flat colors, built-in shaders via Shader.Find("Universal Render Pipeline/Lit") with fallback "Standard"/"Sprites/Default"). 3D models come later via `ArtRegistry` (Agent A): a ScriptableObject loaded from Resources/ArtRegistry; when a slot is null the placeholder is used.
Input: legacy UnityEngine.Input touches (mouse fallback in editor). No new Input System package.
Do not edit files owned by another agent. If you need a change in Core, write it in your final report instead.

## Ownership
- Lead: Core/* (Contracts.cs, Contracts2.cs, Bootstrapper.cs)
- Agent A: Gameplay/*, Track/*, Resources/ArtRegistry slot class, level data. Provides `WhiskerSlope.Gameplay.GameFlow.Create(GameObject root)` (sets Services.Flow) and `WhiskerSlope.Gameplay.LevelCatalog` (static: `Count` = 20, `Get(int)`, `NameKey(int)`, `World(int)`).
- Agent B: Economy/*, Monetization/*, Meta/*, Analytics/*, Localization/*. Provides `WhiskerSlope.Economy.ServiceInstaller.Install(GameObject root)` that creates all Services.* and ServicesExt.* implementations (SDK-free stubs behind interfaces; define scripting symbols `WS_ADMOB`, `WS_UNITY_IAP`, `WS_FIREBASE` for future real SDK code).
- Agent C: UI/*, Editor/*, .github/*, Packages/manifest.json, ProjectSettings/*, README.md. Provides `WhiskerSlope.UI.UIRoot.Create(GameObject root)`.

## Shared ids
Trays: tray_silver(free), tray_skate, tray_carpet, tray_pizza. Costumes: cos_chef, cos_sunglasses, cos_scarf_blue. Products: see Products class.
Worlds: 20 levels. World 1 "City" = levels 0..19 for now (single world).
Currency rules: coin reward on completion = 100 + 10*level; stars: 1 = finish, 2 = collected >=60% of the level's coins, 3 = collected >=90%.

## Localization
JSON files in `Assets/Game/Resources/Localization/` named `<module>.<lang>.json` with format `{"entries":[{"k":"key","v":"text"}]}` (JsonUtility-friendly). The loader (Agent B) loads all files via Resources.LoadAll<TextAsset>("Localization"), parses `<module>.<lang>`, merges by lang. Languages: en, tr, es, pt-BR, de, fr, it, ru, ja, ko, zh-CN, zh-TW, id, pl, nl, vi, th, ar. Agent B writes `common.*.json` (settings, shop, items, daily, generic) for ALL languages; Agent A writes `game.en.json`/`game.tr.json` (HUD/world texts); Agent C writes `ui.en.json`/`ui.tr.json` (screen texts). Missing keys fall back to English. UI must never hardcode user-visible strings; use Services.T("key"). RTL (ar): UI exposes Services.Loc.IsRtl and mirrors layouts where cheap; full RTL later.

## Glossy UI placeholders
UI is built in code with Image components and solid/gradient-ish colors (palette: orange #FF8A2B, outline blue #1B365D, green #38C948, cream #FFF9F0, gold #FFC21A, blue #2E9BF0). Sprite slots go through `UISprites` (Agent C) which loads optional sprites from Resources/UI/<name>.png and falls back to generated rounded-rect sprites. This lets the final art be dropped in later without code change.

## Localization keys (exact names; owners must define them, others may rely on them)
common.* (Agent B, all 18 langs): generic.ok generic.cancel generic.close generic.back generic.loading generic.free generic.owned generic.locked generic.equip generic.equipped generic.buy generic.upgrade generic.max generic.claim generic.watch_ad
 settings.title settings.music settings.sound settings.vibration settings.language settings.sensitivity settings.privacy settings.restore settings.support settings.restore_done settings.restore_fail
 shop.title shop.tab_gems shop.tab_coins shop.tab_packs shop.tab_costumes shop.starter_pack shop.best_value shop.no_ads shop.purchase_ok shop.purchase_fail shop.not_enough_gems shop.not_enough_coins
 item.tray_silver item.tray_skate item.tray_carpet item.tray_pizza item.cos_chef item.cos_sunglasses item.cos_scarf_blue
 daily.title daily.day ("Day {0}") daily.claim daily.double daily.big_prize daily.claimed
 garage.title garage.trays garage.costumes garage.level ("LV. {0}")
 lang.en lang.tr lang.es lang.pt-BR lang.de lang.fr lang.it lang.ru lang.ja lang.ko lang.zh-CN lang.zh-TW lang.id lang.pl lang.nl lang.vi lang.th lang.ar (each = native name of that language, same in every file)
ui.* (Agent C, en+tr): splash.tagline home.play home.level ("LEVEL {0}") home.shop home.garage home.daily home.settings map.world ("WORLD 1") map.city map.go hud.turbo hud.kmh pause.title pause.resume pause.retry pause.home oops.title oops.try_again oops.continue_ad oops.progress ("{0}%") oops.help_title oops.help_shield complete.title complete.next complete.double complete.reward ("+{0}") intro.skip consent.title consent.body consent.accept tutorial.swipe_sides tutorial.swipe_up tutorial.swipe_down tutorial.turbo
game.* (Agent A, en+tr): any extra gameplay texts it needs (e.g. game.level_name.<i> optional). Level display names are optional; UI uses "LEVEL {0}".

## Flow responsibilities
- GameFlow (A) raises LevelStarted/ProgressChanged/CoinCollected/Turbo*/Speed*; on crash: calls Services.Progress.RegisterFail(level) then GameEvents.RaisePlayerCrashed(result); on finish: Services.Progress.RegisterSuccess(level), then GameEvents.RaiseLevelCompleted(result). A does NOT apply rewards.
- Result screen (C): on NEXT or x2 button or HOME: call Services.Progress... via ServicesExt.Progress.ApplyResult(result, doubled) exactly once; x2 requires Services.Ads.ShowRewarded("double_coins", ok => ...). After NEXT: Services.Ads.MaybeShowInterstitial("level_end", () => start next level).
- OOPS panel (C): TRY AGAIN => Services.Flow.Retry(); CONTINUE (WATCH AD) visible only if Services.Flow.CanContinueThisRun: ShowRewarded("continue", ok => ok ? Flow.ContinueAfterRewardedAd() : stay). If ServicesExt.Progress.ShouldOfferHelp(level) show "free shield" offer button (rewarded ad) that sets a one-hit shield for next attempt: call `Services.Flow.Retry()` after setting `GameFlow.PendingShield = true` is NOT allowed (cross-module): instead the OOPS panel calls `Services.Flow.Retry()` and A reads ServicesExt.Progress.ShouldOfferHelp itself? -> Decision: A exposes `public static bool StartWithShield` in WhiskerSlope.Gameplay.GameFlow; C may set it before calling Retry (allowed exception).
- Daily reward popup (C) uses ServicesExt.Daily. Shop (C) uses Services.Iap + Services.Wallet + ServicesExt.Inventory. Garage (C) uses ServicesExt.Inventory. Settings (C) writes Services.Save.Data and calls Services.Save.Save(); language via Services.Loc.SetLanguage.
- Products grants: Agent B `ProductGrants.Apply(id)`; Starter pack = 500 gems + 5000 coins + tray_skate; remove_ads sets SaveData.removeAds.
- Text: UnityEngine.UI.Text with builtin font Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") (no TextMeshPro, to avoid essentials import). Custom font swap later via UISprites.Font.
