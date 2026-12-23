// Entry point: runs automatically in any scene, no scene wiring needed.
using UnityEngine;

namespace WhiskerSlope.Core
{
    public static class Bootstrapper
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Object.FindFirstObjectByType<BootMarker>() != null) return;
            var root = new GameObject("WhiskerSlope.Root");
            root.AddComponent<BootMarker>();
            Object.DontDestroyOnLoad(root);
            GameObject preview = GameObject.Find("WS_Preview");   // editor-only art preview group sits at the cat's spot; never show it in play mode
            if (preview != null) Object.Destroy(preview);
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            // Order matters. Each Create/Install method is static and idempotent.
            WhiskerSlope.Economy.ServiceInstaller.Install(root);   // Agent B: save, wallet, config, loc, ads, iap, analytics, consent, inventory, daily, progress
            Sfx.Ensure();
            WhiskerSlope.Meta.Notifier.Ensure();
            WhiskerSlope.Gameplay.GameFlow.Create(root);           // Agent A: sets Services.Flow, builds stage/camera, shows menu stage
            WhiskerSlope.UI.UIRoot.Create(root);                   // Agent C: canvas + all screens, shows Splash then Home
        }
        private class BootMarker : MonoBehaviour { }
    }
}
