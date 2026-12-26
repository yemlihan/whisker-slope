using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WhiskerSlope.Gameplay
{
    /// Lifts the overall picture: soft bloom, a touch of contrast/saturation, light vignette. Own code, no plugin.
    public sealed class PostFx : MonoBehaviour
    {
        static PostFx inst;
        float t;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (inst != null) return;
            GameObject g = new GameObject("WS_PostFx");
            DontDestroyOnLoad(g);
            inst = g.AddComponent<PostFx>();
            inst.Build(g);
        }

        void Build(GameObject g)
        {
            VolumeProfile prof = ScriptableObject.CreateInstance<VolumeProfile>();
            Bloom b = prof.Add<Bloom>(true);
            b.threshold.Override(0.92f); b.intensity.Override(0.22f); b.scatter.Override(0.6f);
            ColorAdjustments ca = prof.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.12f); ca.contrast.Override(10f); ca.saturation.Override(14f);
            Vignette v = prof.Add<Vignette>(true);
            v.intensity.Override(0.16f); v.smoothness.Override(0.5f);
            Volume vol = g.AddComponent<Volume>();
            vol.isGlobal = true; vol.priority = 10f; vol.sharedProfile = prof;
        }

        void Update()
        {
            t -= Time.unscaledDeltaTime;
            if (t > 0f) return;
            t = 1f;
            foreach (Camera c in Camera.allCameras)
            {
                UniversalAdditionalCameraData d = c.GetUniversalAdditionalCameraData();
                if (d != null && !d.renderPostProcessing) d.renderPostProcessing = true;
            }
        }
    }
}
