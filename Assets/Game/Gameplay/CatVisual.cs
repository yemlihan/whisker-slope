using System.Collections.Generic;
using UnityEngine;

namespace WhiskerSlope.Gameplay
{
    /// Placeholder cat + tray built from primitives. Swappable through ArtRegistry (cat, trays, costumes).
    public class CatVisual
    {
        public readonly Transform Root;       // lean / squash applied here
        public readonly Transform CatRoot;    // the cat itself (hop animation)
        readonly Transform trayHolder;
        readonly Transform starsRoot;
        readonly GameObject shieldDisc;
        readonly GameObject chefHat;
        readonly GameObject goggles;
        readonly GameObject sunglasses;
        readonly GameObject scarfModel;
        readonly List<Renderer> body = new List<Renderer>();
        readonly List<Renderer> lenses = new List<Renderer>();
        readonly List<Renderer> scarf = new List<Renderer>();
        GameObject trayObj;
        string curTray = "";
        string curCostume = "#";
        bool customCat;
        Animator anim;
        string animState;
        static readonly Vector3 hopStart = new Vector3(2.2f, 0f, 0.8f);
        static readonly Vector3 restPos = new Vector3(0f, 0.12f, 0f);

        public CatVisual(Transform parent)
        {
            GameObject r = new GameObject("CatVisual");
            Root = r.transform;
            Root.SetParent(parent, false);

            trayHolder = new GameObject("TrayHolder").transform;
            trayHolder.SetParent(Root, false);

            CatRoot = new GameObject("Cat").transform;
            CatRoot.SetParent(Root, false);
            CatRoot.localPosition = restPos;

            GameObject custom = Art.SpawnCat();
            Color fur = Art.Rgb(245, 154, 60);
            Color cream = Art.Rgb(255, 238, 205);
            Color red = Art.Rgb(225, 50, 55);
            if (custom != null)
            {
                customCat = true;
                custom.transform.SetParent(CatRoot, false);
                anim = custom.GetComponentInChildren<Animator>();
            }
            else
            {
                Art.Caps(CatRoot, fur, new Vector3(0, 0.5f, 0), new Vector3(0.62f, 0.45f, 0.62f), Vector3.zero);
                Art.Sphere(CatRoot, cream, new Vector3(0, 0.5f, 0.2f), new Vector3(0.42f, 0.55f, 0.3f));
                Art.Sphere(CatRoot, fur, new Vector3(0, 1.15f, 0.1f), new Vector3(0.66f, 0.6f, 0.62f));
                Art.Cone(CatRoot, fur, new Vector3(-0.2f, 1.38f, 0.08f), new Vector3(0.24f, 0.32f, 0.14f), new Vector3(0, 0, 12f));
                Art.Cone(CatRoot, fur, new Vector3(0.2f, 1.38f, 0.08f), new Vector3(0.24f, 0.32f, 0.14f), new Vector3(0, 0, -12f));
                Art.Box(CatRoot, Art.Rgb(30, 50, 90), new Vector3(0, 1.2f, 0.33f), new Vector3(0.7f, 0.1f, 0.1f));
                lenses.Add(Art.Sphere(CatRoot, Art.Rgb(120, 210, 250), new Vector3(-0.17f, 1.2f, 0.36f), new Vector3(0.22f, 0.22f, 0.12f)).GetComponent<Renderer>());
                lenses.Add(Art.Sphere(CatRoot, Art.Rgb(120, 210, 250), new Vector3(0.17f, 1.2f, 0.36f), new Vector3(0.22f, 0.22f, 0.12f)).GetComponent<Renderer>());
                Art.Sphere(CatRoot, Art.Rgb(240, 130, 150), new Vector3(0, 1.06f, 0.4f), new Vector3(0.09f, 0.07f, 0.07f));
                scarf.Add(Art.Box(CatRoot, red, new Vector3(0, 0.88f, 0.05f), new Vector3(0.72f, 0.15f, 0.64f)).GetComponent<Renderer>());
                scarf.Add(Art.Box(CatRoot, red, new Vector3(0.2f, 0.84f, -0.45f), new Vector3(0.14f, 0.12f, 0.7f)).GetComponent<Renderer>());
                Art.Caps(CatRoot, fur, new Vector3(0, 0.5f, -0.45f), new Vector3(0.13f, 0.35f, 0.13f), new Vector3(60f, 0, 0));
                Art.Sphere(CatRoot, cream, new Vector3(-0.2f, 0.15f, 0.4f), new Vector3(0.2f, 0.16f, 0.26f));
                Art.Sphere(CatRoot, cream, new Vector3(0.2f, 0.15f, 0.4f), new Vector3(0.2f, 0.16f, 0.26f));
            }
            chefHat = Art.Cyl(CatRoot, Art.Rgb(250, 250, 250), new Vector3(0, 1.62f, 0.08f), new Vector3(0.38f, 0.18f, 0.38f));
            chefHat.SetActive(false);
            scarfModel = Art.SpawnBaked("Scarf");
            if (scarfModel != null)
            {
                scarfModel.transform.SetParent(CatRoot, false);
                scarfModel.transform.localPosition = customCat ? new Vector3(0f, 0.62f, -0.4f) : new Vector3(0f, 0.9f, 0f);
                scarfModel.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                scarfModel.transform.localScale = Vector3.one * (customCat ? 1.3f : 2.0f);
                scarfModel.SetActive(false);
            }
            sunglasses = Art.SpawnBaked("Sunglasses");
            if (sunglasses != null)
            {
                sunglasses.transform.SetParent(CatRoot, false);
                sunglasses.transform.localPosition = customCat ? new Vector3(0f, 0.93f, -0.6f) : new Vector3(0f, 1.2f, 0.4f);
                sunglasses.transform.localRotation = customCat ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
                sunglasses.transform.localScale = Vector3.one * 0.6f;
                sunglasses.SetActive(false);
            }
            goggles = Art.SpawnBaked("Goggles");
            if (goggles != null)
            {
                goggles.transform.SetParent(CatRoot, false);
                goggles.transform.localPosition = customCat ? new Vector3(0f, 0.92f, -0.56f) : new Vector3(0f, 1.2f, 0.4f);
                goggles.transform.localRotation = customCat ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
                goggles.transform.localScale = Vector3.one * (customCat ? 1.35f : 1.4f);
                goggles.SetActive(false);
            }

            starsRoot = new GameObject("DizzyStars").transform;
            starsRoot.SetParent(Root, false);
            starsRoot.localPosition = new Vector3(0, 1.75f, 0.1f);
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f;
                Art.Sphere(starsRoot, Art.Rgb(255, 225, 40), new Vector3(Mathf.Cos(a) * 0.55f, 0, Mathf.Sin(a) * 0.55f), new Vector3(0.2f, 0.2f, 0.2f));
            }
            starsRoot.gameObject.SetActive(false);

            shieldDisc = Art.Cyl(Root, Art.Rgb(90, 220, 255), new Vector3(0, 0.03f, 0), new Vector3(2.3f, 0.03f, 2.3f));
            shieldDisc.SetActive(false);
        }

        /// Plays a state of the cat's animator controller (no-op for the primitive placeholder cat).
        /// Pose while riding the tray. Alternatives from the sample: Cat_Idle1, Cat_Idle2, Cat_IdleHappy, Cat_Slide.
        public const string RidePose = "Cat_Idle4";

        public void SetAnim(string state)
        {
            if (anim == null || state == animState) return;
            animState = state;
            int h = Animator.StringToHash(state);
            if (anim.HasState(0, h)) anim.CrossFadeInFixedTime(h, 0.12f);
        }

        public void SetTray(string id)
        {
            if (string.IsNullOrEmpty(id)) id = "tray_silver";
            if (id == curTray && trayObj != null) return;
            curTray = id;
            if (trayObj != null) Object.Destroy(trayObj);
            GameObject custom = Art.SpawnTray(id);
            if (custom != null)
            {
                trayObj = custom;
                trayObj.transform.SetParent(trayHolder, false);
            }
            else
            {
                trayObj = new GameObject("Tray");
                trayObj.transform.SetParent(trayHolder, false);
                Color c = Art.TrayColor(id);
                Transform t = trayObj.transform;
                Art.Box(t, c, new Vector3(0, 0.06f, 0), new Vector3(1.5f, 0.12f, 2.0f));
                Color rim = c * 0.8f; rim.a = 1f;
                Art.Box(t, rim, new Vector3(0, 0.14f, 0.97f), new Vector3(1.5f, 0.1f, 0.08f));
                Art.Box(t, rim, new Vector3(0, 0.14f, -0.97f), new Vector3(1.5f, 0.1f, 0.08f));
                Art.Box(t, rim, new Vector3(0.71f, 0.14f, 0), new Vector3(0.08f, 0.1f, 1.9f));
                Art.Box(t, rim, new Vector3(-0.71f, 0.14f, 0), new Vector3(0.08f, 0.1f, 1.9f));
            }
            RefreshRenderers();
        }

        public void SetCostume(string id)
        {
            if (id == null) id = "";
            if (id == curCostume) return;
            curCostume = id;
            if (chefHat != null) chefHat.SetActive(id == "cos_chef");
            if (goggles != null) goggles.SetActive(id == "cos_goggles");
            if (sunglasses != null) sunglasses.SetActive(id == "cos_sunglasses");
            if (scarfModel != null) scarfModel.SetActive(id == "cos_scarf_blue");
            Color lens = id == "cos_sunglasses" ? Art.Rgb(20, 20, 25) : Art.Rgb(120, 210, 250);
            for (int i = 0; i < lenses.Count; i++) lenses[i].sharedMaterial = Art.Mat(lens);
            Color sc = id == "cos_scarf_blue" ? Art.Rgb(60, 130, 235) : Art.Rgb(225, 50, 55);
            for (int i = 0; i < scarf.Count; i++) scarf[i].sharedMaterial = Art.Mat(sc);
        }

        int catCount;

        void RefreshRenderers()
        {
            body.Clear();
            Renderer[] a = CatRoot.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < a.Length; i++) body.Add(a[i]);
            catCount = body.Count;
            Renderer[] b = trayHolder.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < b.Length; i++) body.Add(b[i]);
        }

        public void SetBodyVisible(bool v)
        {
            // only the cat blinks; the tray always stays visible
            for (int i = 0; i < body.Count; i++) if (body[i] != null) body[i].enabled = (i >= catCount) || v;
        }

        public void SetShield(bool on) { if (shieldDisc.activeSelf != on) shieldDisc.SetActive(on); }

        public void SetDizzy(bool on, float time)
        {
            if (starsRoot.gameObject.activeSelf != on) starsRoot.gameObject.SetActive(on);
            if (on) starsRoot.localRotation = Quaternion.Euler(0, time * 360f, 0);
        }

        /// t=0: cat standing beside the tray, t=1: on the tray.
        /// Extra yaw of the cat (180 = back to the gameplay camera). Set by GameFlow.
        public float BaseYaw;

        public void SetHop(float t)
        {
            t = Mathf.Clamp01(t);
            Vector3 p = Vector3.Lerp(hopStart, restPos, t);
            p.y += Mathf.Sin(t * Mathf.PI) * 1.3f;
            CatRoot.localPosition = p;
            CatRoot.localRotation = Quaternion.Euler(0, BaseYaw + (1f - t) * -70f, 0);
        }

        public void ResetPose()
        {
            CatRoot.localPosition = restPos;
            CatRoot.localRotation = Quaternion.Euler(0, BaseYaw, 0);
            animState = null; SetAnim("Cat_Idle4");
            Root.localRotation = Quaternion.identity;
            Root.localScale = Vector3.one;
            SetDizzy(false, 0f);
            SetBodyVisible(true);
        }
    }
}
