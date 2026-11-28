using System;
using System.Collections.Generic;
using Colorfall.Shell;
using Colorfall.Visual;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Colorfall.UI
{
    public enum BtnStyle { Primary, Secondary, Brass, Danger, Success, Ghost }

    /// <summary>
    /// Code-built uGUI toolkit in the Luminous Ceramic style: porcelain cards, brass-rimmed glossy buttons,
    /// Fraunces titles and Nunito text. Every screen in the game is assembled from these helpers.
    /// </summary>
    public static class UIKit
    {
        public const float RefWidth = 1080f, RefHeight = 1920f;

        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static TMP_FontAsset fontUI, fontHeavy, fontTitle;

        public static Sprite S(string name)
        {
            if (sprites.TryGetValue(name, out var s) && s != null) return s;
            s = Resources.Load<Sprite>("UI/" + name);
            if (s == null) Debug.LogWarning("[UI] Missing sprite " + name);
            sprites[name] = s;
            return s;
        }

        public static TMP_FontAsset FontUI => fontUI ? fontUI : (fontUI = Resources.Load<TMP_FontAsset>("Fonts/UI SDF"));
        public static TMP_FontAsset FontHeavy => fontHeavy ? fontHeavy : (fontHeavy = Resources.Load<TMP_FontAsset>("Fonts/UIHeavy SDF"));
        public static TMP_FontAsset FontTitle => fontTitle ? fontTitle : (fontTitle = Resources.Load<TMP_FontAsset>("Fonts/Title SDF"));

        // ------------------------------------------------------------ canvas

        public static Canvas CreateCanvas(string name, int sortOrder, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            canvas.pixelPerfect = false;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(RefWidth, RefHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            EnsureEventSystem();
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
            UnityEngine.Object.DontDestroyOnLoad(es);
        }

        /// <summary>Full-screen child that respects the device safe area (notches, gesture bars).</summary>
        public static RectTransform SafeArea(Transform canvas)
        {
            var rt = Rect(canvas, "SafeArea");
            Stretch(rt);
            rt.gameObject.AddComponent<SafeAreaFitter>();
            return rt;
        }

        // ------------------------------------------------------------ rect helpers

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.layer = 5;
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(RectTransform rt, float l = 0, float r = 0, float t = 0, float b = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        /// <summary>Anchor at a single point (0..1 of parent) with a fixed size.</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>Stretch horizontally across the parent at a vertical anchor.</summary>
        public static RectTransform HBand(RectTransform rt, float anchorY, float y, float height, float pad = 0f, float pivotY = 0.5f)
        {
            rt.anchorMin = new Vector2(0, anchorY);
            rt.anchorMax = new Vector2(1, anchorY);
            rt.pivot = new Vector2(0.5f, pivotY);
            rt.offsetMin = new Vector2(pad, 0);
            rt.offsetMax = new Vector2(-pad, 0);
            rt.anchoredPosition = new Vector2(0, y);
            rt.sizeDelta = new Vector2(-pad * 2, height);
            return rt;
        }

        // ------------------------------------------------------------ primitives

        public static Image Img(Transform parent, string sprite, Color? color = null, string name = null, bool raycast = false)
        {
            var rt = Rect(parent, name ?? sprite);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite != null ? S(sprite) : null;
            img.color = color ?? Color.white;
            img.raycastTarget = raycast;
            if (img.sprite != null && img.sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
            img.preserveAspect = img.type == Image.Type.Simple && sprite != null;
            return img;
        }

        public static TextMeshProUGUI Text(Transform parent, string text, float size, Color? color = null, TMP_FontAsset font = null,
            TextAlignmentOptions align = TextAlignmentOptions.Center, string name = "Text")
        {
            var rt = Rect(parent, name);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = font ?? FontUI;
            t.text = text;
            t.fontSize = size;
            t.color = color ?? Palette.Ink;
            t.alignment = align;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        public static TextMeshProUGUI Title(Transform parent, string text, float size = 84f, Color? color = null)
        {
            var t = Text(parent, text, size, color ?? Palette.Ink, FontTitle, TextAlignmentOptions.Center, "Title");
            t.characterSpacing = -1f;
            return t;
        }

        /// <summary>Porcelain card with brass inlay and a soft drop shadow.</summary>
        public static RectTransform Panel(Transform parent, string name = "Panel", bool inlay = true)
        {
            var root = Rect(parent, name);
            var sh = Img(root, "shadow", new Color(0.18f, 0.14f, 0.1f, 0.38f), "shadow");
            Stretch(sh.rectTransform, -46, -46, -40, -62);
            var body = Img(root, inlay ? "panel" : "card", Color.white, "body", true);
            Stretch(body.rectTransform);
            return root;
        }

        public static Color StyleColor(BtnStyle s)
        {
            switch (s)
            {
                case BtnStyle.Primary: return Palette.Cyan;
                case BtnStyle.Brass: return Palette.BrassLight;
                case BtnStyle.Danger: return Palette.Red;
                case BtnStyle.Success: return Palette.Green;
                case BtnStyle.Ghost: return new Color(1, 1, 1, 0.0f);
                default: return Palette.Paper;
            }
        }

        static Color StyleText(BtnStyle s) => s == BtnStyle.Secondary || s == BtnStyle.Ghost ? Palette.Ink : Color.white;

        /// <summary>Pill button: brass rim, tinted glossy body, label and optional icon.</summary>
        public static CFButton Button(Transform parent, string label, BtnStyle style, Action onClick, string icon = null, float fontSize = 52f)
        {
            var root = Rect(parent, "Btn_" + label);
            var btn = root.gameObject.AddComponent<CFButton>();
            var visual = Rect(root, "visual");
            Stretch(visual);
            if (style != BtnStyle.Ghost)
            {
                var sh = Img(visual, "pill_rim", new Color(0.2f, 0.15f, 0.1f, 0.25f), "drop");
                Stretch(sh.rectTransform, 0, 0, 10, -10);
                Stretch(Img(visual, "pill_rim", style == BtnStyle.Secondary ? Palette.BrassLight : Palette.Brass, "rim").rectTransform);
                var body = Img(visual, "pill_body", StyleColor(style), "body", true);
                Stretch(body.rectTransform);
                btn.Body = body;
                Stretch(Img(visual, "pill_gloss", new Color(1, 1, 1, 0.9f), "gloss").rectTransform);
            }
            else
            {
                var hit = Img(visual, "pill_rim", new Color(1, 1, 1, 0.001f), "hit", true);
                Stretch(hit.rectTransform);
            }

            var row = Rect(visual, "row");
            Stretch(row, 30, 30, 6, 10);
            var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.childAlignment = TextAnchor.MiddleCenter;
            hl.spacing = 16;
            hl.childControlWidth = false;
            hl.childControlHeight = false;
            hl.childForceExpandWidth = false;
            hl.childForceExpandHeight = false;
            if (!string.IsNullOrEmpty(icon))
            {
                var ic = Img(row, "icon_" + icon, StyleText(style), "icon");
                ic.rectTransform.sizeDelta = new Vector2(fontSize * 1.1f, fontSize * 1.1f);
                btn.Icon = ic;
            }
            if (!string.IsNullOrEmpty(label))
            {
                var t = Text(row, label, fontSize, StyleText(style), FontHeavy);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                var fitter = t.gameObject.AddComponent<ContentSizeFitter>();
                fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                if (style != BtnStyle.Secondary && style != BtnStyle.Ghost)
                {
                    t.fontSharedMaterial = OutlinedMaterial(FontHeavy);
                }
                btn.Label = t;
            }
            btn.OnClick = onClick;
            btn.Visual = visual;
            return btn;
        }

        /// <summary>Round icon button (back, pause, settings…).</summary>
        public static CFButton IconButton(Transform parent, string icon, BtnStyle style, Action onClick, float size = 150f)
        {
            var root = Rect(parent, "IconBtn_" + icon);
            root.sizeDelta = new Vector2(size, size);
            var btn = root.gameObject.AddComponent<CFButton>();
            var visual = Rect(root, "visual");
            Stretch(visual);
            var sh = Img(visual, "circle_rim", new Color(0.2f, 0.15f, 0.1f, 0.25f), "drop");
            Stretch(sh.rectTransform, 0, 0, 8, -8);
            Stretch(Img(visual, "circle_rim", style == BtnStyle.Secondary ? Palette.BrassLight : Palette.Brass, "rim").rectTransform);
            var body = Img(visual, "circle_body", StyleColor(style), "body", true);
            Stretch(body.rectTransform);
            btn.Body = body;
            Stretch(Img(visual, "circle_gloss", new Color(1, 1, 1, 0.85f), "gloss").rectTransform);
            var ic = Img(visual, "icon_" + icon, StyleText(style), "icon");
            Stretch(ic.rectTransform, size * 0.24f, size * 0.24f, size * 0.24f, size * 0.24f);
            btn.Icon = ic;
            btn.OnClick = onClick;
            btn.Visual = visual;
            return btn;
        }

        /// <summary>Small round badge with a number (counts on inventory slots, hint tokens…).</summary>
        public static TextMeshProUGUI Badge(Transform parent, string text, Color color, Vector2 anchor, float size = 64f)
        {
            var rt = Rect(parent, "Badge");
            Place(rt, anchor, Vector2.zero, new Vector2(size, size));
            Stretch(Img(rt, "circle_rim", Palette.Paper, "rim").rectTransform, -5, -5, -5, -5);
            Stretch(Img(rt, "circle", color, "fill").rectTransform);
            var t = Text(rt, text, size * 0.56f, Color.white, FontHeavy);
            Stretch(t.rectTransform);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        static Material outlined;

        /// <summary>White text with a soft dark outline so it reads on any tinted button.</summary>
        public static Material OutlinedMaterial(TMP_FontAsset font)
        {
            if (outlined != null) return outlined;
            outlined = new Material(font.material);
            outlined.EnableKeyword("OUTLINE_ON");
            outlined.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.12f);
            outlined.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.1f, 0.12f, 0.18f, 0.35f));
            outlined.SetFloat(ShaderUtilities.ID_FaceDilate, 0.05f);
            return outlined;
        }

        public static Image Dim(Transform parent, float alpha = 0.55f)
        {
            var img = Img(parent, null, new Color(0.13f, 0.14f, 0.2f, alpha), "Dim", true);
            Stretch(img.rectTransform);
            return img;
        }

        /// <summary>Coin icon + amount pill used in headers.</summary>
        public static (RectTransform root, TextMeshProUGUI label) CurrencyPill(Transform parent, string sprite, string text)
        {
            var root = Rect(parent, "Currency");
            root.sizeDelta = new Vector2(260, 92);
            Stretch(Img(root, "pill_rim", new Color(1, 1, 1, 0.85f), "bg").rectTransform);
            var ic = Img(root, sprite, Color.white, "icon");
            Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(46, 2), new Vector2(84, 84));
            var t = Text(root, text, 46, Palette.Ink, FontHeavy, TextAlignmentOptions.MidlineRight);
            Stretch(t.rectTransform, 90, 30, 0, 0);
            return (root, t);
        }
    }

    /// <summary>Button behaviour: press squash, click sound + haptic, disabled state.</summary>
    public sealed class CFButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, IPointerExitHandler
    {
        public Action OnClick;
        public Image Body, Icon;
        public TextMeshProUGUI Label;
        public RectTransform Visual;
        public string Sound = "ui_tap";
        bool interactable = true;
        bool pressed;

        public bool Interactable
        {
            get => interactable;
            set
            {
                interactable = value;
                var cg = GetComponent<CanvasGroup>();
                if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
                cg.alpha = value ? 1f : 0.5f;
            }
        }

        public void SetLabel(string s) { if (Label != null) Label.text = s; }

        public void OnPointerDown(PointerEventData e)
        {
            if (!interactable) return;
            pressed = true;
            Tween.KillOwner(Visual);
            Tween.Scale(Visual, Vector3.one * 0.93f, 0.08f, Ease.OutQuad);
        }

        public void OnPointerUp(PointerEventData e) => Release();
        public void OnPointerExit(PointerEventData e) { if (pressed) Release(); }

        void Release()
        {
            if (!pressed) return;
            pressed = false;
            Tween.KillOwner(Visual);
            Tween.Scale(Visual, Vector3.one, 0.25f, Ease.OutBack);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (!interactable) return;
            var app = App.I;
            if (app != null)
            {
                app.Audio.Play(Sound, 0.8f);
                app.Haptics.Light();
            }
            OnClick?.Invoke();
        }
    }

    /// <summary>Keeps a RectTransform inside Screen.safeArea.</summary>
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        Rect last;
        Vector2Int lastSize;

        void OnEnable() => Apply();
        void Update() { if (Screen.safeArea != last || lastSize.x != Screen.width || lastSize.y != Screen.height) Apply(); }

        void Apply()
        {
            last = Screen.safeArea;
            lastSize = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0) return;
            var rt = (RectTransform)transform;
            var min = last.position;
            var max = last.position + last.size;
            min.x /= Screen.width; max.x /= Screen.width;
            min.y /= Screen.height; max.y /= Screen.height;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}

namespace Colorfall.UI
{
    /// <summary>Endless idle motion for UI elements (bobbing logo, breathing Play button, glowing node).</summary>
    public sealed class Wobble : MonoBehaviour
    {
        public enum Kind { Bob, Pulse, Glow }
        Kind kind;
        float amount, speed;
        Vector2 basePos;
        Vector3 baseScale;
        UnityEngine.UI.Graphic graphic;
        float baseAlpha;

        public static Wobble Add(GameObject go, Kind kind, float amount, float speed)
        {
            var w = go.AddComponent<Wobble>();
            w.kind = kind; w.amount = amount; w.speed = speed;
            var rt = go.transform as RectTransform;
            if (rt != null) w.basePos = rt.anchoredPosition;
            w.baseScale = go.transform.localScale;
            w.graphic = go.GetComponent<UnityEngine.UI.Graphic>();
            if (w.graphic != null) w.baseAlpha = w.graphic.color.a;
            return w;
        }

        void Update()
        {
            float s = Mathf.Sin(Time.unscaledTime * speed);
            switch (kind)
            {
                case Kind.Bob: ((RectTransform)transform).anchoredPosition = basePos + new Vector2(0, s * amount); break;
                case Kind.Pulse: transform.localScale = baseScale * (1f + s * amount); break;
                case Kind.Glow:
                    if (graphic != null) { var c = graphic.color; c.a = Mathf.Clamp01(baseAlpha - amount + s * amount); graphic.color = c; }
                    break;
            }
        }
    }
}
