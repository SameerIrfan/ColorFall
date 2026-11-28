using System;
using Colorfall.Visual;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Colorfall.UI
{
    /// <summary>App-wide top layer: scene fades, splash, toasts and the test-ad card. Survives scene loads.</summary>
    public sealed class Overlay : MonoBehaviour
    {
        Canvas canvas;
        CanvasGroup fade;
        RectTransform toastRoot;
        RectTransform splash;
        bool loading;

        public static Overlay Create(Transform parent)
        {
            var canvas = UIKit.CreateCanvas("[Overlay]", 1000, parent);
            var o = canvas.gameObject.AddComponent<Overlay>();
            o.canvas = canvas;
            var f = UIKit.Img(canvas.transform, null, Palette.DeepTeal, "Fade", true);
            UIKit.Stretch(f.rectTransform);
            o.fade = f.gameObject.AddComponent<CanvasGroup>();
            o.fade.alpha = 0f;
            o.fade.blocksRaycasts = false;
            o.toastRoot = UIKit.Rect(canvas.transform, "Toasts");
            UIKit.Stretch(o.toastRoot);
            return o;
        }

        public void ShowSplash()
        {
            if (splash != null) return;
            splash = UIKit.Rect(fade.transform, "Splash");
            UIKit.Stretch(splash);
            fade.alpha = 1f;
            fade.blocksRaycasts = true;
            var logo = UIKit.Img(splash, "logo", Color.white, "logo");
            UIKit.Place(logo.rectTransform, new Vector2(0.5f, 0.55f), Vector2.zero, new Vector2(860, 260));
            var tag = UIKit.Text(splash, "The Art of Flow", 50, Palette.LightMint, UIKit.FontTitle);
            UIKit.Place(tag.rectTransform, new Vector2(0.5f, 0.55f), new Vector2(0, -190), new Vector2(900, 80));
            logo.transform.localScale = Vector3.one * 0.9f;
            Tween.Scale(logo.transform, Vector3.one, 0.9f, Ease.OutBack);
        }

        /// <summary>Fade out, load the scene, fade back in.</summary>
        public void FadeToScene(string scene, float extraHold = 0f)
        {
            if (loading) return;
            loading = true;
            fade.blocksRaycasts = true;
            Tween.KillOwner(fade);
            Tween.Fade(fade, 1f, 0.3f, Ease.OutCubic, 0f, () =>
            {
                var op = SceneManager.LoadSceneAsync(scene);
                op.completed += _ =>
                {
                    Tween.Delayed(0.08f + extraHold, () =>
                    {
                        if (splash != null) { Destroy(splash.gameObject); splash = null; }
                        Tween.Fade(fade, 0f, 0.45f, Ease.OutCubic, 0f, () =>
                        {
                            fade.blocksRaycasts = false;
                            loading = false;
                        });
                    });
                };
            });
        }

        public bool IsBusy => loading;

        public void Toast(string message, float seconds = 2.2f)
        {
            // One toast at a time: the newest replaces any that is still showing.
            for (int i = toastRoot.childCount - 1; i >= 0; i--)
            {
                var old = toastRoot.GetChild(i);
                Tween.KillOwner(old);
                var og = old.GetComponent<CanvasGroup>();
                if (og != null) Tween.KillOwner(og);
                Destroy(old.gameObject);
            }
            var rt = UIKit.Rect(toastRoot, "Toast");
            UIKit.Place(rt, new Vector2(0.5f, 0.82f), Vector2.zero, new Vector2(860, 120));
            var bg = UIKit.Img(rt, "pill_rim", Palette.DeepTeal.WithAlpha(0.92f), "bg");
            UIKit.Stretch(bg.rectTransform);
            var t = UIKit.Text(rt, message, 42, Color.white, UIKit.FontHeavy);
            UIKit.Stretch(t.rectTransform, 40, 40, 0, 0);
            var cg = rt.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            rt.localScale = Vector3.one * 0.9f;
            Tween.Fade(cg, 1f, 0.25f);
            Tween.Scale(rt, Vector3.one, 0.3f, Ease.OutBack);
            Tween.Fade(cg, 0f, 0.4f, Ease.OutCubic, seconds, () => Destroy(rt.gameObject));
        }

        /// <summary>Test-ad card used by FakeAdService (editor & development builds).</summary>
        public void ShowFakeAd(string label, float seconds, Action<bool> done)
        {
            var root = UIKit.Rect(canvas.transform, "FakeAd");
            UIKit.Stretch(root);
            var dim = UIKit.Dim(root, 0.92f);
            var card = UIKit.Panel(root, "Card");
            UIKit.Place(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860, 620));
            var icon = UIKit.Img(card, "icon_video", Palette.Cyan, "icon");
            UIKit.Place(icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -150), new Vector2(150, 150));
            var t = UIKit.Text(card, label, 44, Palette.Ink, UIKit.FontHeavy);
            UIKit.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(760, 120));
            var sub = UIKit.Text(card, "This stands in for a rewarded video during development.", 34, Palette.InkSoft);
            UIKit.Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -110), new Vector2(740, 100));
            var barBg = UIKit.Img(card, "pill_rim", new Color(0, 0, 0, 0.08f), "bar");
            UIKit.Place(barBg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(680, 34));
            var bar = UIKit.Img(barBg.rectTransform, "pill_rim", Palette.Cyan, "fill");
            bar.rectTransform.anchorMin = new Vector2(0, 0);
            bar.rectTransform.anchorMax = new Vector2(0, 1);
            bar.rectTransform.pivot = new Vector2(0, 0.5f);
            bar.rectTransform.offsetMin = bar.rectTransform.offsetMax = Vector2.zero;
            bool finished = false;
            CFButton skip = null;
            skip = UIKit.IconButton(card, "close", BtnStyle.Secondary, () =>
            {
                if (finished) return;
                finished = true;
                Destroy(root.gameObject);
                done?.Invoke(false);
            }, 110);
            UIKit.Place((RectTransform)skip.transform, new Vector2(1, 1), new Vector2(-40, -40), new Vector2(110, 110));
            Tween.Run(seconds, k => { if (bar) bar.rectTransform.sizeDelta = new Vector2(680 * k, 0); }, Ease.Linear, () =>
            {
                if (finished) return;
                finished = true;
                Destroy(root.gameObject);
                done?.Invoke(true);
            });
        }
    }

    /// <summary>Base for modal popups: dimmed background + porcelain card that pops in.</summary>
    public class Popup : MonoBehaviour
    {
        public RectTransform Card { get; private set; }
        public RectTransform Content { get; private set; }
        protected CanvasGroup group;
        public Action Closed;
        bool closing;
        public bool IsClosing => closing;

        public static T Open<T>(Transform canvas, Vector2 size, string title = null) where T : Popup
        {
            var root = UIKit.Rect(canvas, typeof(T).Name);
            UIKit.Stretch(root);
            var p = root.gameObject.AddComponent<T>();
            p.group = root.gameObject.AddComponent<CanvasGroup>();
            UIKit.Dim(root, 0.69f);
            var safe = UIKit.SafeArea(root);
            var fit = UIKit.Rect(safe, "Popup frame");
            UIKit.Place(fit, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            Canvas.ForceUpdateCanvases();
            float scale = Mathf.Min(1f, (safe.rect.width - 38f) / size.x, (safe.rect.height - 38f) / size.y);
            fit.localScale = Vector3.one * Mathf.Max(0.1f, scale);
            p.Card = UIKit.Panel(fit, "Card");
            UIKit.Place(p.Card, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            p.Content = UIKit.Rect(p.Card, "Content");
            UIKit.Stretch(p.Content, 60, 60, 60, 60);
            if (!string.IsNullOrEmpty(title))
            {
                var t = UIKit.Title(p.Card, title, 76);
                UIKit.HBand(t.rectTransform, 1f, -106, 104, 125);
                t.enableAutoSizing = true;
                t.fontSizeMin = 47;
                t.fontSizeMax = 76;
                var fl = UIKit.Img(p.Card, "flourish", Color.white, "flourish");
                UIKit.Place(fl.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -173), new Vector2(320, 35));
                UIKit.Stretch(p.Content, 60, 60, 210, 60);
            }
            p.group.alpha = 0f;
            Tween.Fade(p.group, 1f, 0.2f);
            p.Card.localScale = Vector3.one * 0.85f;
            Tween.Scale(p.Card, Vector3.one, 0.35f, Ease.OutBack);
            if (Shell.App.I != null) Shell.App.I.Audio.Play("ui_popup", 0.7f);
            p.Build();
            return p;
        }

        protected virtual void Build() { }

        public void Close()
        {
            if (closing) return;
            closing = true;
            Tween.Scale(Card, Vector3.one * 0.9f, 0.18f, Ease.InCubic);
            Tween.Fade(group, 0f, 0.18f, Ease.InCubic, 0f, () =>
            {
                Closed?.Invoke();
                Destroy(gameObject);
            });
        }

        protected CFButton CloseButton()
        {
            var b = UIKit.IconButton(Card, "close", BtnStyle.Secondary, Close, 110);
            UIKit.Place((RectTransform)b.transform, new Vector2(1, 1), new Vector2(-20, -20), new Vector2(110, 110));
            return b;
        }
    }
}
