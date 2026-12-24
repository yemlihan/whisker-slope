using UnityEngine;
using WhiskerSlope.Gameplay;

namespace WhiskerSlope.Track
{
    /// Sky color, fog, lights and the snow particle system (all placeholder, code-built).
    public static class WorldDressing
    {
        public static readonly Color SkyColor = new Color(0.55f, 0.78f, 0.97f, 1f);

        public static void SetupEnvironment(Camera cam, Light sun)
        {
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = SkyColor;
                cam.nearClipPlane = 0.3f;
                cam.farClipPlane = 400f;
            }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = SkyColor;
            RenderSettings.fogStartDistance = 130f;
            RenderSettings.fogEndDistance = 320f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.80f, 0.82f, 0.88f, 1f);
            if (sun != null)
            {
                sun.type = LightType.Directional;
                sun.color = new Color(1f, 0.85f, 0.72f, 1f);
                sun.intensity = 1.1f;
                sun.shadows = LightShadows.None;
                sun.transform.rotation = Quaternion.Euler(38f, -30f, 0f);
            }
        }

        /// Misty mountain air for the meadow world, clear air elsewhere.
        public static void ApplyFog(int artWorld)
        {
            bool mist = artWorld == 1;
            Color c = mist ? new Color(0.70f, 0.78f, 0.82f, 1f) : SkyColor;
            RenderSettings.fogColor = c;
            RenderSettings.fogStartDistance = mist ? 25f : 130f;
            RenderSettings.fogEndDistance = mist ? 190f : 320f;
            RenderSettings.ambientLight = mist ? new Color(0.66f, 0.75f, 0.68f, 1f) : new Color(0.80f, 0.82f, 0.88f, 1f);   // greener, softer light under the canopy
            Camera cam = Camera.main;
            if (cam != null) cam.backgroundColor = c;
        }

        public static ParticleSystem CreateSnow(Transform camTransform)
        {
            GameObject go = new GameObject("WS_Snow");
            go.transform.SetParent(camTransform, false);
            go.transform.localPosition = new Vector3(0f, 9f, 14f);
            go.transform.localRotation = Quaternion.identity;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.startLifetime = 4.5f;
            main.startSpeed = 0f;
            main.startSize = 0.12f;
            main.startColor = Color.white;
            main.gravityModifier = 0.35f;
            main.maxParticles = 350;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 80f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(40f, 1f, 40f);

            ParticleSystemRenderer pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = Art.ParticleMat();
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pr.receiveShadows = false;

            ps.Play();
            return ps;
        }
    }
}
