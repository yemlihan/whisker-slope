# Whisker Slope

3D mobile game (Unity 6, C#) — a cat sliding on a tray down snowy city streets. iOS + Android.
Türkçe bölüm önce, English section below.

---

## 🇹🇷 Türkçe

### Proje yapısı
- Tüm oyun kodu `Assets/Game/` altında. Sahne elle kurulmaz: `Bootstrapper` her şeyi çalışma zamanında oluşturur. Boş `Assets/Game/Scenes/Main.unity` sahnesini editör scripti (`ProjectSetup`) otomatik oluşturur ve Build Settings'e ekler.
- Tüm görseller şimdilik **placeholder** (küp/küre, kod ile üretilmiş UI sprite'ları). Final 3D modeller `ArtRegistry` ile, final UI görselleri `Assets/Game/Resources/UI/<isim>.png` olarak koda dokunmadan eklenir (örn. `btn_green.png`, `panel_cream.png`, `star_on.png`, `Font` için `Resources/UI/Font`).
- UI: uGUI, tamamen kodla kuruluyor (TextMeshPro yok). Metinler `Resources/Localization/*.json` dosyalarında.

### Sahip olarak BİR KEZ yapmanız gerekenler
1. **Unity hesabı + lisans (CI için):** unity.com'da hesap açın. Unity 6 Personal lisansının CI'da etkinleştirilmesi için [game-ci dokümantasyonuna](https://game.ci/docs/github/activation) bakın; GitHub secret olarak `UNITY_LICENSE` (veya Pro/Plus için `UNITY_SERIAL`), `UNITY_EMAIL`, `UNITY_PASSWORD` ekleyin.
2. **GitHub reposu:** özel (private) bir repo açın, bu klasörü push edin. Büyük dosyalar için Git LFS önerilir.
3. **Repository Variables** (Settings → Secrets and variables → Actions → Variables):
   - `UNITY_VERSION` → bilgisayarınızda kurulu tam Unity 6 sürümü (örn. `6000.0.58f2`). Varsayılan bir değer yazılıdır, **doğrulayın**.
   - `APP_IDENTIFIER` → bundle id / package name (örn. `com.sirketiniz.whiskerslope`). Aynı değeri Apple ve Google kayıtlarında kullanın.
4. **Bundle id:** kod içinde placeholder `com.yourstudio.whiskerslope`. `WS_BUNDLE_ID` ortam değişkeni veya `APP_IDENTIFIER` ile CI'da ezilir; yerelde `Assets/Game/Editor/ProjectSetup.cs` içindeki satırı değiştirin.
5. **Android imzası:** bir upload keystore üretin (`keytool -genkey -v -keystore whiskerslope.keystore -alias whisker -keyalg RSA -keysize 2048 -validity 10000`). Keystore'u base64'e çevirip secret yapın. **Keystore'u ve şifresini kaybetmeyin, repoya koymayın.**
6. **Google Play Console:** uygulamayı oluşturun, Play App Signing'i açın, **ilk AAB'yi Play Console'dan elle yükleyin** (Google ilk yüklemeyi API'den kabul etmez). Sonra "Setup → API access" ile bir Google Cloud servis hesabı bağlayın, Play Console'da ona uygulama için "Release" yetkisi verin, JSON anahtarını secret yapın. İlk sürümler için `release_status` = `draft` seçin.
7. **App Store Connect:** Apple Developer Program üyeliği (yıllık ücretli) → Identifiers'ta bundle id oluşturun → App Store Connect'te yeni uygulama kaydı açın (aynı bundle id) → Users and Access → Integrations → **App Store Connect API key** (.p8) üretin (Key ID, Issuer ID, .p8 içeriği).
8. **iOS imzalama (iki yol):**
   - *fastlane match (önerilen):* özel bir boş git reposu açın, yerel Mac'te bir kez `fastlane match appstore` çalıştırıp sertifika+profili oraya şifreli yükleyin. `MATCH_GIT_URL`, `MATCH_PASSWORD`, `MATCH_GIT_BASIC_AUTHORIZATION` (base64 `kullanıcı:token`) secret'larını ekleyin.
   - *Elle imzalama:* Distribution sertifikası (.p12) ve App Store provisioning profile'ını base64 secret yapın, `fastlane/Fastfile` içindeki `match` adımını `import_certificate` + profil kurulumu ile değiştirin.
9. **GitHub Secrets (tam liste):**
   `UNITY_LICENSE` (veya `UNITY_SERIAL`), `UNITY_EMAIL`, `UNITY_PASSWORD`,
   `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS`,
   `PLAY_SERVICE_ACCOUNT_JSON`,
   `ASC_KEY_ID`, `ASC_ISSUER_ID`, `ASC_KEY_CONTENT`, `APPLE_TEAM_ID`,
   `MATCH_PASSWORD`, `MATCH_GIT_URL`, `MATCH_GIT_BASIC_AUTHORIZATION`.
   Gerçek değerleri **asla** repoya yazmayın.

### İlk build
1. Projeyi Unity Hub ile Unity 6 (6000.0 LTS) sürümünde açın. İlk açılışta paketler iner, `ProjectSetup` ayarları uygular (Active Input Handling değişirse editör yeniden başlatma isteyebilir). Menü: **Whisker Slope → Apply project setup**.
2. `Packages/manifest.json` içindeki paket sürümleri "makul tahmin"dir; açılışta Package Manager hata verirse sürümleri güncelleyin (özellikle `com.unity.render-pipelines.universal`).
3. GitHub → Actions → **Build (Unity)** → Run workflow. İki iş çıkar: `android-aab` ve `ios-xcode-project` artifact'leri.
4. TestFlight: Actions → **iOS TestFlight** → Run workflow, `run_id` olarak build çalışmasının numarasını girin.
5. Play: Actions → **Android Play Internal** → Run workflow (ilk elle yükleme yapıldıktan sonra).

### Placeholder olanlar
Bundle id, gizlilik/destek URL'leri (`https://example.com/privacy`, `/support`, SettingsPopup içinde `TODO`), tüm 3D ve 2D görseller, IAP fiyat yedekleri ve coin paketi miktarları (ShopScreen içinde `TODO`), SDK'sız reklam/IAP/analitik stub'ları, URP ayarları.

### Render pipeline kararı
`ProjectSetup` URP asset'ini (Assets/Game/Settings) **reflection ile** oluşturmayı dener; başarısız olursa proje yerleşik (built-in) pipeline'da kalır ve placeholder materyaller `Standard` shader'a düşer. Pembe (magenta) materyal görürseniz: Project Settings → Graphics → Default Render Pipeline alanını kontrol edin.

### Sorun giderme
- **Pembe materyaller:** yukarıdaki render pipeline notu.
- **Derleme hatası:** Console'daki ilk hatayı düzeltin; UI kodu `UnityEngine.UI` (ugui paketi) ister.
- **Input çalışmıyor:** Project Settings → Player → Active Input Handling = *Both* olmalı.
- **CI lisans hatası:** game-ci aktivasyon adımlarını ve `UNITY_*` secret'larını kontrol edin; Unity sürümü `UNITY_VERSION` ile birebir aynı olmalı.
- **Play yükleme reddi:** ilk AAB elle yüklenmeli; `versionCode` her yüklemede artmalı (`BUILD_NUMBER` = run numarası).
- **TestFlight imza hatası:** profil adı `match AppStore <bundle id>` ile uyuşmalı; `APPLE_TEAM_ID` doğru olmalı.
- **Türkçe/Japonca/Arapça karakterler kutu görünüyor:** `Resources/UI/Font` olarak CJK/Arapça destekli bir font ekleyin (UISprites.Font otomatik kullanır).

---

## 🇬🇧 English

### Layout
- All game code lives in `Assets/Game/`. No hand-made scene: `Bootstrapper` builds everything at runtime. The editor script `ProjectSetup` creates an empty `Assets/Game/Scenes/Main.unity` and registers it in Build Settings.
- All art is **placeholder** (primitives, procedurally generated UI sprites). Final 3D goes through `ArtRegistry`; final UI art is dropped in as `Assets/Game/Resources/UI/<name>.png` (e.g. `btn_green`, `panel_cream`, `star_on`, `Font`) with no code change.
- UI is uGUI built fully in code (no TextMeshPro). Strings live in `Resources/Localization/*.json`.

### One-time owner checklist
1. **Unity account + CI license:** create a Unity account; follow the [game-ci activation guide](https://game.ci/docs/github/activation) and add secrets `UNITY_LICENSE` (or `UNITY_SERIAL`), `UNITY_EMAIL`, `UNITY_PASSWORD`.
2. **GitHub repo:** create a private repo and push this folder (Git LFS recommended for large assets).
3. **Repository variables:** `UNITY_VERSION` (exact Unity 6 version you use, e.g. `6000.0.58f2`; a default is baked in — verify it) and `APP_IDENTIFIER` (bundle id / package name).
4. **Bundle id:** placeholder `com.yourstudio.whiskerslope`; overridden by env `WS_BUNDLE_ID` / variable `APP_IDENTIFIER`; locally edit `ProjectSetup.cs`.
5. **Android signing:** create an upload keystore (`keytool ...`), base64 it into a secret. Never lose it, never commit it.
6. **Play Console:** create the app, enable Play App Signing, **upload the first AAB manually** (the API rejects a brand-new app's first upload), then link a Google Cloud service account (Setup → API access), grant it release permission, store its JSON key as a secret. Use `draft` release status until the first release exists.
7. **App Store Connect:** paid Apple Developer Program → create the bundle id → create the app record → create an **App Store Connect API key** (.p8, Key ID, Issuer ID).
8. **iOS signing:** either fastlane **match** (recommended; private certs repo, run `fastlane match appstore` once on a Mac) or manual signing (base64 .p12 + provisioning profile secrets, replace the `match` step in `fastlane/Fastfile`).
9. **All GitHub secrets:** `UNITY_LICENSE` (or `UNITY_SERIAL`), `UNITY_EMAIL`, `UNITY_PASSWORD`, `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS`, `PLAY_SERVICE_ACCOUNT_JSON`, `ASC_KEY_ID`, `ASC_ISSUER_ID`, `ASC_KEY_CONTENT`, `APPLE_TEAM_ID`, `MATCH_PASSWORD`, `MATCH_GIT_URL`, `MATCH_GIT_BASIC_AUTHORIZATION`. Never write real values into the repo.

### First build
1. Open with Unity Hub on Unity 6 (6000.0 LTS). `ProjectSetup` applies settings on load (menu **Whisker Slope → Apply project setup**; changing Active Input Handling may ask for an editor restart).
2. Package versions in `Packages/manifest.json` are plausible guesses for 6000.0 — **verify on first open** and bump if the Package Manager complains.
3. GitHub → Actions → **Build (Unity)** → Run workflow → artifacts `android-aab` and `ios-xcode-project`.
4. **iOS TestFlight** workflow (input: run id of the build run) signs, builds the IPA on a macOS runner and uploads to TestFlight. **Android Play Internal** workflow uploads the AAB to the internal track.

### Placeholder inventory
Bundle id; privacy/support URLs (`https://example.com/...`, marked `TODO` in `SettingsPopup`); all 3D/2D art; fallback IAP prices and coin-pack amounts (`TODO` in `ShopScreen`); SDK-free ads/IAP/analytics stubs; URP settings.

### Render pipeline decision
`ProjectSetup` tries to create a URP asset via reflection (safe if the package is absent). On failure the project stays on the built-in pipeline and placeholder materials fall back to `Standard`. Magenta materials → check Project Settings → Graphics → Default Render Pipeline.

### Troubleshooting
- Magenta materials → see above. Input not working → Active Input Handling must be *Both*.
- CI license errors → re-check game-ci activation; Unity version must equal `UNITY_VERSION`.
- Play rejects upload → first AAB must be manual; `versionCode` must increase (`BUILD_NUMBER` = run number).
- TestFlight signing errors → profile name must equal `match AppStore <bundle id>`; check `APPLE_TEAM_ID`.
- CJK/Arabic text shows boxes → add a suitable font as `Resources/UI/Font` (`UISprites.Font` picks it up).
