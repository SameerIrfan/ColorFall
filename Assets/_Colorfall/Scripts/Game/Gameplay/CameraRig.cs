using Colorfall.Visual;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Colorfall.Gameplay
{
    /// <summary>
    /// Fixed three-quarter orthographic camera (GDD 6.4). Fits the whole diorama into the free screen area
    /// between the HUD bars on any aspect ratio, plus the stylised backdrop, light and post effects.
    /// </summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public Camera Cam { get; private set; }
        public float Pitch = PieceBuilder.CameraPitch;
        public float Yaw = 0f;
        Bounds fitBounds;
        float topFrac, bottomFrac;
        Vector2Int lastScreen;
        Material bg;
        Light sun;

        public static CameraRig Create(Transform parent)
        {
            var go = new GameObject("CameraRig");
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<CameraRig>();
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(go.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Cream;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 60f;
            cam.allowMSAA = true;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = QualitySettings.GetQualityLevel() > 0;
            data.antialiasing = AntialiasingMode.None;
            camGo.AddComponent<AudioListener>();
            rig.Cam = cam;
            rig.BuildBackdrop();
            rig.BuildLight();
            rig.BuildPost();
            return rig;
        }

        void BuildBackdrop()
        {
            var go = new GameObject("Backdrop");
            go.transform.SetParent(Cam.transform, false);
            go.transform.localPosition = new Vector3(0, 0, 50f);
            var mf = go.AddComponent<MeshFilter>();
            var b = new MeshBuilder();
            int s = b.Add(new Vector3(-0.5f, -0.5f, 0), Vector3.back, new Vector2(0, 0));
            b.Add(new Vector3(-0.5f, 0.5f, 0), Vector3.back, new Vector2(0, 1));
            b.Add(new Vector3(0.5f, 0.5f, 0), Vector3.back, new Vector2(1, 1));
            b.Add(new Vector3(0.5f, -0.5f, 0), Vector3.back, new Vector2(1, 0));
            b.Quad(s, s + 1, s + 2, s + 3);
            var mesh = b.ToMesh("backdrop");
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 10000f);
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            bg = new Material(Mats.Background);
            mr.sharedMaterial = bg;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        void BuildLight()
        {
            var go = new GameObject("Sun");
            go.transform.SetParent(transform, false);
            go.transform.rotation = Quaternion.Euler(52f, -38f, 0f);
            sun = go.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.35f;
            sun.shadows = QualitySettings.GetQualityLevel() > 0 ? LightShadows.Soft : LightShadows.None;
            sun.shadowStrength = 0.7f;
            sun.shadowBias = 0.03f;
            sun.shadowNormalBias = 0.3f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
        }

        void BuildPost()
        {
            if (QualitySettings.GetQualityLevel() == 0) return;
            var go = new GameObject("PostFX");
            go.transform.SetParent(transform, false);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.92f);
            bloom.intensity.Override(0.45f);
            bloom.scatter.Override(0.6f);
            bloom.highQualityFiltering.Override(false);
            var tm = profile.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.Neutral);
            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.16f);
            vig.smoothness.Override(0.5f);
            var ca = profile.Add<ColorAdjustments>(true);
            ca.saturation.Override(6f);
            ca.contrast.Override(4f);
            vol.profile = profile;
        }

        public void SetTheme(WorldTheme theme)
        {
            if (theme == WorldTheme.Garden)
            {
                bg.SetColor("_Top", new Color(0.55f, 0.74f, 0.82f));
                bg.SetColor("_Bottom", new Color(0.95f, 0.88f, 0.76f));
                bg.SetColor("_GlowColor", new Color(1f, 0.97f, 0.88f));
                Mats.SetAmbient(new Color(0.70f, 0.78f, 0.86f), new Color(0.46f, 0.40f, 0.36f), new Color(0.96f, 0.93f, 0.88f));
                RenderSettings.ambientSkyColor = new Color(0.78f, 0.84f, 0.9f);
                RenderSettings.ambientEquatorColor = new Color(0.75f, 0.74f, 0.7f);
                RenderSettings.ambientGroundColor = new Color(0.58f, 0.52f, 0.46f);
                sun.color = new Color(1f, 0.95f, 0.86f);
            }
            else if (theme == WorldTheme.Isles)
            {
                // open sky: clear blue above, warm haze at the horizon
                bg.SetColor("_Top", new Color(0.22f, 0.52f, 0.95f));
                bg.SetColor("_Bottom", new Color(0.80f, 0.90f, 0.98f));
                bg.SetColor("_GlowColor", new Color(1f, 0.96f, 0.86f));
                Mats.SetAmbient(new Color(0.74f, 0.82f, 0.94f), new Color(0.50f, 0.46f, 0.40f), new Color(0.98f, 0.95f, 0.90f));
                RenderSettings.ambientSkyColor = new Color(0.8f, 0.87f, 0.96f);
                RenderSettings.ambientEquatorColor = new Color(0.8f, 0.8f, 0.78f);
                RenderSettings.ambientGroundColor = new Color(0.6f, 0.55f, 0.5f);
                sun.color = new Color(1f, 0.96f, 0.88f);
            }
            else if (theme == WorldTheme.Caverns)
            {
                // deep indigo vault above, warm crystal glow below
                bg.SetColor("_Top", new Color(0.24f, 0.23f, 0.46f));
                bg.SetColor("_Bottom", new Color(0.74f, 0.60f, 0.78f));
                bg.SetColor("_GlowColor", new Color(1f, 0.8f, 0.86f));
                Mats.SetAmbient(new Color(0.66f, 0.66f, 0.86f), new Color(0.40f, 0.34f, 0.42f), new Color(0.94f, 0.90f, 0.92f));
                RenderSettings.ambientSkyColor = new Color(0.72f, 0.72f, 0.9f);
                RenderSettings.ambientEquatorColor = new Color(0.72f, 0.68f, 0.76f);
                RenderSettings.ambientGroundColor = new Color(0.5f, 0.44f, 0.52f);
                sun.color = new Color(1f, 0.94f, 0.92f);
            }
            else
            {
                bg.SetColor("_Top", new Color(0.64f, 0.58f, 0.78f));
                bg.SetColor("_Bottom", new Color(0.96f, 0.83f, 0.64f));
                bg.SetColor("_GlowColor", new Color(1f, 0.92f, 0.76f));
                Mats.SetAmbient(new Color(0.74f, 0.71f, 0.84f), new Color(0.46f, 0.36f, 0.30f), new Color(0.96f, 0.91f, 0.84f));
                RenderSettings.ambientSkyColor = new Color(0.8f, 0.78f, 0.88f);
                RenderSettings.ambientEquatorColor = new Color(0.76f, 0.7f, 0.64f);
                RenderSettings.ambientGroundColor = new Color(0.56f, 0.46f, 0.38f);
                sun.color = new Color(1f, 0.92f, 0.8f);
            }
        }

        public void SetBackdropSaturation(float s) => bg.SetFloat("_Saturation", s);

        /// <summary>Frame <paramref name="b"/> inside the screen minus the HUD fractions at top and bottom.</summary>
        public void Fit(Bounds b, float topFraction, float bottomFraction)
        {
            fitBounds = b;
            topFrac = topFraction;
            bottomFrac = bottomFraction;
            Refit();
        }

        void LateUpdate()
        {
            if (Screen.width != lastScreen.x || Screen.height != lastScreen.y) Refit();
        }

        void Refit()
        {
            lastScreen = new Vector2Int(Screen.width, Screen.height);
            var rot = Quaternion.Euler(Pitch, Yaw, 0);
            var right = rot * Vector3.right;
            var up = rot * Vector3.up;
            var fwd = rot * Vector3.forward;
            var c = fitBounds.center;
            var e = fitBounds.extents;
            float maxX = 0, maxY = 0;
            for (int i = 0; i < 8; i++)
            {
                var corner = c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z);
                var d = corner - c;
                maxX = Mathf.Max(maxX, Mathf.Abs(Vector3.Dot(d, right)));
                maxY = Mathf.Max(maxY, Mathf.Abs(Vector3.Dot(d, up)));
            }
            float aspect = Screen.height > 0 ? Screen.width / (float)Screen.height : 0.5f;
            float usable = Mathf.Max(0.3f, 1f - topFrac - bottomFrac);
            float sizeForH = maxY / usable;
            float sizeForW = maxX / (aspect * 0.97f);
            float size = Mathf.Max(sizeForH, sizeForW);
            Cam.orthographicSize = size;
            var pos = c - up * (bottomFrac - topFrac) * size - fwd * 30f;
            Cam.transform.SetPositionAndRotation(pos, rot);
            var bd = Cam.transform.Find("Backdrop");
            if (bd != null) bd.localScale = new Vector3(size * 2f * aspect * 1.2f + 1, size * 2.4f + 1, 1);
        }

        public Ray ScreenRay(Vector2 screen) => Cam.ScreenPointToRay(screen);

        /// <summary>Intersect the pointer ray with the horizontal plane at <paramref name="y"/>.</summary>
        public bool PlanePoint(Vector2 screen, float y, out Vector3 point)
        {
            var ray = ScreenRay(screen);
            var plane = new Plane(Vector3.up, new Vector3(0, y, 0));
            if (plane.Raycast(ray, out float t)) { point = ray.GetPoint(t); return true; }
            point = default;
            return false;
        }
    }
}
