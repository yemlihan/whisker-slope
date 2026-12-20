// Whisker Slope - Agent B. JSON save with atomic write, backup fallback, debounce.
using System;
using System.IO;
using UnityEngine;
using WhiskerSlope.Core;

namespace WhiskerSlope.Economy
{
    public sealed class SaveService : MonoBehaviour, ISaveService
    {
        public const int CurrentVersion = 1;
        public const int LevelCount = 20;
        private const float DebounceSeconds = 0.5f;

        private SaveData _data;
        private bool _dirty;
        private float _dueTime;
        private string _path, _tmp, _bak;

        public event Action OnChanged;

        public SaveData Data
        {
            get
            {
                if (_data == null) Init();
                return _data;
            }
        }

        /// Idempotent. Called by ServiceInstaller.
        public void Init()
        {
            if (_data != null) return;
            string dir = Application.persistentDataPath;
            _path = Path.Combine(dir, "save.json");
            _tmp = _path + ".tmp";
            _bak = _path + ".bak";
            Load();
        }

        private void Load()
        {
            SaveData loaded = TryRead(_path);
            if (loaded == null)
            {
                loaded = TryRead(_bak);
                if (loaded != null) Debug.LogWarning("[Save] main save missing/corrupt, loaded backup.");
            }
            bool fresh = loaded == null;
            if (fresh) loaded = new SaveData();
            Migrate(loaded);
            Sanitize(loaded);
            _data = loaded;
            if (fresh) { _dirty = true; _dueTime = 0f; }
        }

        private static SaveData TryRead(string p)
        {
            try
            {
                if (string.IsNullOrEmpty(p) || !File.Exists(p)) return null;
                string json = File.ReadAllText(p);
                if (string.IsNullOrEmpty(json)) return null;
                if (json[0] == '\uFEFF') json = json.Substring(1);
                return JsonUtility.FromJson<SaveData>(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] read failed for " + p + ": " + e.Message);
                return null;
            }
        }

        /// Version migration hook. Add steps as the format evolves.
        private static void Migrate(SaveData d)
        {
            if (d.version < 1) d.version = 1;
            // if (d.version < 2) { ...; d.version = 2; }
            d.version = CurrentVersion;
        }

        private static void Sanitize(SaveData d)
        {
            int[] stars = new int[LevelCount];
            if (d.levelStars != null)
            {
                int n = Math.Min(d.levelStars.Length, LevelCount);
                for (int i = 0; i < n; i++) stars[i] = Mathf.Clamp(d.levelStars[i], 0, 3);
            }
            d.levelStars = stars;
            if (d.ownedItems == null) d.ownedItems = new System.Collections.Generic.List<string>();
            if (!d.ownedItems.Contains("tray_silver")) d.ownedItems.Add("tray_silver");
            if (d.upgradeLevels == null) d.upgradeLevels = new System.Collections.Generic.List<UpgradeEntry>();
            if (string.IsNullOrEmpty(d.equippedTray)) d.equippedTray = "tray_silver";
            if (d.equippedCostume == null) d.equippedCostume = "";
            if (d.language == null) d.language = "";
            d.coins = Mathf.Max(0, d.coins);
            d.gems = Mathf.Max(0, d.gems);
            d.highestUnlockedLevel = Mathf.Clamp(d.highestUnlockedLevel, 0, LevelCount - 1);
            d.controlSensitivity = Mathf.Clamp01(d.controlSensitivity);
            d.consecutiveFailsOnLevel = Mathf.Max(0, d.consecutiveFailsOnLevel);
            d.runsSinceInterstitial = Mathf.Max(0, d.runsSinceInterstitial);
        }

        /// Marks data dirty (debounced write) and raises OnChanged.
        public void Save()
        {
            if (_data == null) Init();
            if (!_dirty) _dueTime = Time.unscaledTime + DebounceSeconds;
            _dirty = true;
            if (OnChanged != null) OnChanged();
        }

        /// Immediate write if dirty.
        public void Flush()
        {
            if (_data == null || !_dirty) return;
            _dirty = false;
            try
            {
                string json = JsonUtility.ToJson(_data);
                File.WriteAllText(_tmp, json);
                if (File.Exists(_path))
                {
                    try { File.Copy(_path, _bak, true); } catch (Exception e) { Debug.LogWarning("[Save] backup failed: " + e.Message); }
                    File.Delete(_path);
                }
                File.Move(_tmp, _path);
            }
            catch (Exception e)
            {
                _dirty = true;
                _dueTime = Time.unscaledTime + 5f;
                Debug.LogWarning("[Save] write failed: " + e.Message);
            }
        }

        private void Update()
        {
            if (_dirty && Time.unscaledTime >= _dueTime) Flush();
        }

        private void OnApplicationPause(bool paused) { if (paused) Flush(); }
        private void OnApplicationFocus(bool focus) { if (!focus) Flush(); }
        private void OnApplicationQuit() { Flush(); }
        private void OnDestroy() { Flush(); }
    }
}
