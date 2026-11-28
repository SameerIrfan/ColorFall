using System;
using Colorfall.Services;
using Colorfall.Shell;
using Colorfall.Visual;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Colorfall.UI
{
    /// <summary>Settings (GDD 7.1): audio, haptics, accessibility, privacy, purchases, credits.</summary>
    public sealed class SettingsPopup : Popup
    {
        public static void Show(Transform canvas)
        {
            var app = App.I;
            var p = Open<SettingsPopup>(canvas, new Vector2(920, 1640), "Settings");
            p.CloseButton();
            Layout.Column(p.Content, 18);
            SliderRow(p.Content, "music", "Music", app.Audio.MusicVolume, v => app.Audio.SetMusicVolume(v));
            SliderRow(p.Content, "sound", "Sound effects", app.Audio.SfxVolume, v => app.Audio.SetSfxVolume(v));
            ToggleRow(p.Content, "vibrate", "Vibration", app.Save.Data.haptics, v => { app.Save.Data.haptics = v; app.Save.MarkDirty(); if (v) app.Haptics.Medium(); });
            ToggleRow(p.Content, "eye", "Colour names on labels", app.Save.Data.colorblindSymbols, v => { app.Save.Data.colorblindSymbols = v; app.Save.MarkDirty(); });
            ToggleRow(p.Content, "fast", "Faster liquid flow", app.Save.Data.fastFlow, v => { app.Save.Data.fastFlow = v; app.Save.MarkDirty(); });
            PlayGamesRow(p, canvas);
            Layout.Spacer(p.Content, 6);
            if (app.Ads.ConsentRequiresPrivacyOptions)
                Layout.Sized(UIKit.Button(p.Content, "Privacy options", BtnStyle.Secondary, () => app.Ads.ShowPrivacyOptions(null), "shield", 40), 116);
            // two half-width buttons share one row
            var pair = UIKit.Rect(p.Content, "Pair");
            Layout.Sized(pair, 116);
            var h = pair.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 18;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = true;
            UIKit.Button(pair, "Restore buys", BtnStyle.Secondary, () =>
            {
                app.Store.Restore(ok => app.Overlay.Toast(ok ? "Purchases restored" : "Store not available right now"));
            }, "restore", 36);
            UIKit.Button(pair, "Privacy", BtnStyle.Secondary, () =>
            {
                if (Links.HasHostedPolicy) Application.OpenURL(Links.PrivacyPolicy);
                else PrivacyPopup.Show(canvas);
            }, "info", 36);
            Layout.Sized(UIKit.Button(p.Content, "Reset progress", BtnStyle.Secondary, () =>
            {
                ConfirmPopup.Show(canvas, "Reset progress?", "All stars, coins and unlocked levels will be erased. This can't be undone.", "Erase everything", () =>
                {
                    app.Save.Wipe();
                    app.Overlay.Toast("Progress reset");
                    p.Close();
                    app.OpenMenu();
                }, "Cancel", BtnStyle.Danger);
            }, "reset", 40), 116);
            var credits = Layout.Para(p.Content, "Colorfall " + Application.version + "  ·  Fonts: Fraunces & Nunito (SIL OFL)\nArt, music and sound made for Colorfall", 28, 90);
            credits.color = Palette.InkSoft;
        }

        /// <summary>Google Play Games: status on the left, Sign in / Open on the right. Updates live.</summary>
        static void PlayGamesRow(SettingsPopup p, Transform canvas)
        {
            var app = App.I;
            var games = app.Games;
            var row = Row(p.Content, "games", "Google Play Games");
            var label = row.Find("label").GetComponent<TextMeshProUGUI>();
            label.enableAutoSizing = true;
            label.fontSizeMin = 26;
            label.fontSizeMax = 38;
            var btn = UIKit.Button(row, "Sign in", BtnStyle.Primary, null, null, 36);
            UIKit.Place((RectTransform)btn.transform, new Vector2(1, 0.5f), new Vector2(-145, 0), new Vector2(250, 104));
            Action refresh = () =>
            {
                if (!p || btn == null) return;
                if (!games.IsAvailable)
                {
                    label.text = "Google Play Games\n<size=70%><color=#5A6275>Available once Colorfall is on Google Play</color></size>";
                    btn.SetLabel("Soon");
                    btn.Interactable = false;
                }
                else if (!games.IsSignedIn)
                {
                    label.text = "Google Play Games\n<size=70%><color=#5A6275>Save progress to the cloud</color></size>";
                    btn.SetLabel("Sign in");
                    btn.Interactable = true;
                }
                else
                {
                    label.text = "Google Play Games\n<size=70%><color=#5A6275>" + (games.IsSyncing ? "Syncing…" : "Signed in as " + games.PlayerName) + "</color></size>";
                    btn.SetLabel("Open");
                    btn.Interactable = true;
                }
            };
            btn.OnClick = () =>
            {
                if (games.IsSignedIn) { PlayGamesPopup.Show(canvas); return; }
                btn.Interactable = false;
                games.SignIn(ok =>
                {
                    app.Overlay.Toast(ok ? "Signed in as " + games.PlayerName : "Couldn't sign in to Google Play Games");
                    refresh();
                });
            };
            refresh();
            games.Changed += refresh;
            p.Closed += () => games.Changed -= refresh;
        }

        static RectTransform Row(Transform parent, string icon, string label)
        {
            var row = UIKit.Rect(parent, "Row_" + label);
            Layout.Sized(row, 116);
            UIKit.Stretch(UIKit.Img(row, "rounded", Palette.LightMint.WithAlpha(0.48f), "bg").rectTransform);
            var well = UIKit.Img(row, "circle_body", Palette.Paper, "Icon well");
            UIKit.Place(well.rectTransform, new Vector2(0, 0.5f), new Vector2(60, 0), new Vector2(88, 88));
            var ic = UIKit.Img(well.transform, "icon_" + icon, Palette.Ink, "icon");
            UIKit.Stretch(ic.rectTransform, 13, 13, 13, 13);
            var t = UIKit.Text(row, label, 38, Palette.Ink, UIKit.FontHeavy, TextAlignmentOptions.MidlineLeft);
            t.name = "label";
            UIKit.Stretch(t.rectTransform, 120, 300, 0, 0);
            return row;
        }

        static void SliderRow(Transform parent, string icon, string label, float value, Action<float> changed)
        {
            var row = Row(parent, icon, label);
            var sl = UIKit.Rect(row, "Slider");
            UIKit.Place(sl, new Vector2(1, 0.5f), new Vector2(-170, 0), new Vector2(300, 60));
            var track = UIKit.Img(sl, "pill_rim", Palette.PaleRim, "track");
            UIKit.Place(track.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 22));
            var fillArea = UIKit.Rect(sl, "FillArea");
            UIKit.Place(fillArea, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 22));
            var fill = UIKit.Img(fillArea, "pill_rim", Palette.ActionRim, "fill");
            var handleArea = UIKit.Rect(sl, "HandleArea");
            UIKit.Stretch(handleArea, 20, 20, 0, 0);
            var handle = UIKit.Img(handleArea, "circle_rim", Palette.Brass, "handle", true);
            handle.rectTransform.sizeDelta = new Vector2(56, 56);
            var inner = UIKit.Img(handle.rectTransform, "circle_body", Palette.Paper, "in");
            UIKit.Stretch(inner.rectTransform, 6, 6, 6, 6);
            var s = sl.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = 0; s.maxValue = 1;
            s.value = value;
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            s.onValueChanged.AddListener(v => changed(v));
        }

        static void ToggleRow(Transform parent, string icon, string label, bool value, Action<bool> changed)
        {
            var row = Row(parent, icon, label);
            var sw = UIKit.Rect(row, "Switch");
            UIKit.Place(sw, new Vector2(1, 0.5f), new Vector2(-110, 0), new Vector2(150, 76));
            var bg = UIKit.Img(sw, "pill_rim", value ? Palette.ActionRim : Palette.PaleRim, "bg", true);
            UIKit.Stretch(bg.rectTransform);
            var knob = UIKit.Img(sw, "circle_rim", Palette.Paper, "knob");
            UIKit.Place(knob.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(value ? 37 : -37, 0), new Vector2(64, 64));
            bool state = value;
            var btn = sw.gameObject.AddComponent<CFButton>();
            btn.Visual = sw;
            btn.OnClick = () =>
            {
                state = !state;
                bg.color = state ? Palette.ActionRim : Palette.PaleRim;
                Tween.Move(knob.rectTransform, new Vector3(state ? 37 : -37, 0, 0), 0.18f, Ease.OutBack);
                changed(state);
            };
        }
    }

    public static class Links
    {
        /// <summary>Hosted privacy policy (workflow P7.7). Replace with your site's URL before release.</summary>
        public const string PrivacyPolicy = "https://example.com/colorfall/privacy";
        public static bool HasHostedPolicy => !PrivacyPolicy.Contains("example.com");
    }

    /// <summary>In-app copy of the privacy policy (used until a hosted URL is configured).</summary>
    public sealed class PrivacyPopup : Popup
    {
        public static void Show(Transform canvas)
        {
            var p = Open<PrivacyPopup>(canvas, new Vector2(920, 1500), "Privacy");
            p.CloseButton();
            var t = UIKit.Text(p.Content,
                "Your progress is saved on this device. If you sign in with Google Play Games, a copy of your progress (levels, stars, coins and purchases) is also kept in your Google account so it can be restored on another phone.\n\n" +
                "Ads are provided by Google AdMob, which may use your device's advertising ID, approximate location (from your IP address) and app interaction data to show and measure ads. Where required, we ask for your consent first; you can change it any time in Settings.\n\n" +
                "Purchases are handled by Google Play. We never see your payment details.\n\n" +
                "Colorfall is not directed at children under 13.\n\n" +
                "Uninstalling the game removes all of its data.", 34, Palette.Ink, UIKit.FontUI, TMPro.TextAlignmentOptions.TopLeft);
            UIKit.Stretch(t.rectTransform);
            t.enableAutoSizing = true;
            t.fontSizeMin = 24;
            t.fontSizeMax = 34;
        }
    }

    /// <summary>Store (GDD 10.3): starter pack, remove ads, coin packs, free coins video, hint bundle.</summary>
    public sealed class StorePopup : Popup
    {
        TextMeshProUGUI coinLabel;

        public static void Show(Transform canvas)
        {
            var app = App.I;
            var p = Open<StorePopup>(canvas, new Vector2(940, 1760), "Store");
            p.CloseButton();
            var pill = UIKit.CurrencyPill(p.Card, "coin", app.Economy.Coins.ToString());
            UIKit.Place(pill.root, new Vector2(0, 1), new Vector2(170, -70), new Vector2(260, 92));
            p.coinLabel = pill.label;
            Action refresh = () => { if (p && p.coinLabel) p.coinLabel.text = app.Economy.Coins.ToString(); };
            app.Economy.Changed += refresh;
            CFButton freeBtn = null;
            Action adsChanged = () =>
            {
                if (!p || freeBtn == null) return;
                int l = app.Economy.FreeCoinsLeftToday;
                bool ready = l > 0 && app.Ads.IsRewardedReady(AdPlacement.RewardedFreeCoins);
                freeBtn.Interactable = ready;
                freeBtn.SetLabel(ready ? "Watch" : (l > 0 ? "Not ready" : "Tomorrow"));
            };
            app.Ads.AvailabilityChanged += adsChanged;
            p.Closed += () => { app.Economy.Changed -= refresh; app.Ads.AvailabilityChanged -= adsChanged; };

            var scrollRoot = UIKit.Rect(p.Content, "Scroll");
            UIKit.Stretch(scrollRoot);
            var scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            var viewport = UIKit.Rect(scrollRoot, "Viewport");
            UIKit.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            var vpImg = viewport.gameObject.AddComponent<Image>();
            vpImg.color = new Color(1, 1, 1, 0.001f);
            var content = UIKit.Rect(viewport, "Content");
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            var col = Layout.Column(content, 22);
            col.padding = new RectOffset(4, 4, 8, 30);
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;

            // Free coins (rewarded)
            int left = app.Economy.FreeCoinsLeftToday;
            freeBtn = p.Card_(content, "gift", "Free coins", "+" + app.Economy.Config.FreeCoinsReward + " coins · " + left + " left today",
                left > 0 && app.Ads.IsRewardedReady(AdPlacement.RewardedFreeCoins) ? "Watch" : (left > 0 ? "Not ready" : "Tomorrow"),
                left > 0 && app.Ads.IsRewardedReady(AdPlacement.RewardedFreeCoins), BtnStyle.Primary, b =>
                {
                    app.Ads.ShowRewarded(AdPlacement.RewardedFreeCoins, () =>
                    {
                        app.AdPolicy.NoteRewardedShown();
                        app.Economy.ClaimFreeCoins();
                        app.Analytics.Log("ad_rewarded_earned", "placement", "free_coins");
                        app.Audio.Play("coins", 0.9f);
                    }, () => adsChanged());
                });

            // Flow Pass (opens its own screen with the perks)
            var r = app.Rewards;
            p.Card_(content, "pass", "Flow Pass", r.PassActive ? "Active · " + r.PassDaysLeft + " days left. Daily gifts, no ads between levels" : "30 days of daily gifts and no ads between levels",
                r.PassActive ? "View" : app.Store.PriceOf(Catalog.FlowPass), true, BtnStyle.Brass, b => PassPopup.Show(canvas));

            // Free hint (rewarded)
            int hintsLeft = r.FreeHintVideosLeft;
            bool hintReady = hintsLeft > 0 && app.Ads.IsRewardedReady(AdPlacement.RewardedFreeHint);
            p.Card_(content, "hint", "Free hint", "+1 hint · " + hintsLeft + " left today", hintsLeft > 0 ? (hintReady ? "Watch" : "Not ready") : "Tomorrow", hintReady, BtnStyle.Primary, b =>
            {
                b.Interactable = false;
                app.Ads.ShowRewarded(AdPlacement.RewardedFreeHint, () =>
                {
                    app.AdPolicy.NoteRewardedShown();
                    if (r.GrantFreeHintVideo()) { app.Analytics.Log("ad_rewarded_earned", "placement", "free_hint"); app.Overlay.Toast("+1 hint"); app.Audio.Play("coins"); }
                }, () =>
                {
                    int l = r.FreeHintVideosLeft;
                    b.SetLabel(l > 0 ? "Watch" : "Tomorrow");
                    b.Interactable = l > 0 && app.Ads.IsRewardedReady(AdPlacement.RewardedFreeHint);
                });
            });

            // Hint bundle (coin sink)
            p.Card_(content, "hint", "Bundle of hints", "5 hints for 150 coins", "150", true, BtnStyle.Brass, b =>
            {
                if (app.Economy.TrySpendCoins(150, "hint_bundle")) { app.Economy.AddHints(5, "hint_bundle"); app.Overlay.Toast("+5 hints"); app.Audio.Play("coins"); }
                else app.Overlay.Toast("Not enough coins");
            });

            foreach (var prod in Catalog.Products)
            {
                if (prod.PassDays > 0) continue; // shown as its own card above
                bool owned = prod.Kind == ProductKind.NonConsumable && app.Entitlements.Owns(prod.Id);
                string icon = prod.RemovesAds ? (prod.Coins > 0 ? "gift" : "shield") : "store";
                string price = owned ? "Owned" : app.Store.PriceOf(prod.Id);
                var id = prod.Id;
                p.Card_(content, icon, prod.Title + (prod.Badge != null ? "  ·  " + prod.Badge : ""), prod.Description, price, !owned, BtnStyle.Success, b =>
                {
                    b.Interactable = false;
                    app.Store.Purchase(id, res =>
                    {
                        switch (res)
                        {
                            case PurchaseResult.Success:
                                app.Overlay.Toast("Thank you!");
                                app.Audio.Play("coins");
                                app.Analytics.Log("iap_purchase", "product", id);
                                if (Catalog.Find(id).Kind == ProductKind.NonConsumable) b.SetLabel("Owned");
                                else b.Interactable = true;
                                break;
                            case PurchaseResult.Pending:
                                app.Overlay.Toast("Payment pending");
                                b.Interactable = true;
                                break;
                            case PurchaseResult.Unavailable:
                                app.Overlay.Toast("The store isn't available on this device");
                                b.Interactable = true;
                                break;
                            default:
                                b.Interactable = true;
                                break;
                        }
                    });
                }, prod.Coins > 0 && !prod.RemovesAds);
            }
        }

        CFButton Card_(RectTransform parent, string icon, string title, string desc, string price, bool enabled, BtnStyle style, Action<CFButton> buy, bool coinIcon = false)
        {
            var card = UIKit.Rect(parent, "Item_" + title);
            Layout.Sized(card, 190);
            UIKit.Stretch(UIKit.Img(card, "card", Color.white, "bg").rectTransform);
            var ib = UIKit.Img(card, "circle_body", UIKit.StyleColor(style), "ibg");
            UIKit.Place(ib.rectTransform, new Vector2(0, 0.5f), new Vector2(98, 0), new Vector2(130, 130));
            var ic = UIKit.Img(card, coinIcon ? "coin" : "icon_" + icon, coinIcon ? Color.white : Palette.Ink, "icon");
            UIKit.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(98, 0), new Vector2(coinIcon ? 110 : 80, coinIcon ? 110 : 80));
            var t = UIKit.Text(card, title, 38, Palette.Ink, UIKit.FontHeavy, TextAlignmentOptions.BottomLeft);
            UIKit.Stretch(t.rectTransform, 186, 250, 18, 98);
            var d = UIKit.Text(card, desc, 28, Palette.InkSoft, UIKit.FontUI, TextAlignmentOptions.TopLeft);
            UIKit.Stretch(d.rectTransform, 186, 250, 96, 14);
            d.enableAutoSizing = true;
            d.fontSizeMin = 19;
            d.fontSizeMax = 28;
            CFButton b = null;
            b = UIKit.Button(card, price, style, () => buy(b), null, 38);
            UIKit.Place((RectTransform)b.transform, new Vector2(1, 0.5f), new Vector2(-128, 0), new Vector2(220, 112));
            b.Interactable = enabled;
            return b;
        }
    }
}
