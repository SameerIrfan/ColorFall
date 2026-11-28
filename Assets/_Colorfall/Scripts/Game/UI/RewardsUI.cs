using System;
using Colorfall.Services;
using Colorfall.Shell;
using Colorfall.Visual;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Colorfall.UI
{
    /// <summary>Shared pieces for the reward screens (same card style as the Store).</summary>
    static class RewardCards
    {
        public static CFButton Row(RectTransform parent, string icon, string title, string desc, string action, BtnStyle style, Action<CFButton> onTap,
            string coloured = null, bool dot = false)
        {
            var card = UIKit.Rect(parent, "Row_" + title);
            Layout.Sized(card, 180);
            UIKit.Stretch(UIKit.Img(card, "card", Color.white, "bg").rectTransform);
            var ib = UIKit.Img(card, "circle_body", UIKit.StyleColor(style), "ibg");
            UIKit.Place(ib.rectTransform, new Vector2(0, 0.5f), new Vector2(94, 0), new Vector2(124, 124));
            var ic = UIKit.Img(card, coloured ?? "icon_" + icon, coloured != null ? Color.white : Palette.Ink, "icon");
            ic.preserveAspect = true;
            UIKit.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(94, 0), coloured != null ? new Vector2(108, 108) : new Vector2(76, 76));
            var t = UIKit.Text(card, title, 38, Palette.Ink, UIKit.FontHeavy, TextAlignmentOptions.BottomLeft);
            UIKit.Stretch(t.rectTransform, 180, 250, 16, 92);
            var d = UIKit.Text(card, desc, 28, Palette.InkSoft, UIKit.FontUI, TextAlignmentOptions.TopLeft);
            UIKit.Stretch(d.rectTransform, 180, 250, 92, 12);
            d.enableAutoSizing = true;
            d.fontSizeMin = 20;
            d.fontSizeMax = 28;
            CFButton b = null;
            b = UIKit.Button(card, action, style, () => onTap(b), null, 36);
            UIKit.Place((RectTransform)b.transform, new Vector2(1, 0.5f), new Vector2(-124, 0), new Vector2(212, 108));
            if (dot)
            {
                var red = UIKit.Img(b.transform, "circle", Palette.Danger, "dot");
                UIKit.Place(red.rectTransform, new Vector2(0.92f, 0.86f), Vector2.zero, new Vector2(34, 34));
            }
            return b;
        }

        public static string Icon(Prize p) => p.Hints > 0 && p.Coins == 0 ? "hint_token" : "coin";

        public static string Short(Prize p)
        {
            if (p.Coins > 0 && p.Hints > 0) return "+" + p.Coins + " & " + p.Hints + "H";
            if (p.Hints > 0) return "+" + p.Hints + (p.Hints == 1 ? " hint" : " hints");
            return "+" + p.Coins;
        }

        public static void Celebrate(Prize p)
        {
            var app = App.I;
            app.Audio.Play(p.Coins >= 200 ? "star" : "coins", 0.9f);
            app.Haptics.Success();
            app.Overlay.Toast("You got " + p + "!");
        }
    }

    // ------------------------------------------------------------------ hub

    /// <summary>Everything the player can collect: daily bonus, lucky spin, Flow Pass and reward videos.</summary>
    public sealed class RewardsPopup : Popup
    {
        public static void Show(Transform canvas)
        {
            var app = App.I;
            var r = app.Rewards;
            var p = Open<RewardsPopup>(canvas, new Vector2(940, 1400), "Rewards");
            p.CloseButton();
            var pill = UIKit.CurrencyPill(p.Card, "coin", app.Economy.Coins.ToString());
            UIKit.Place(pill.root, new Vector2(0, 1), new Vector2(170, -70), new Vector2(260, 92));
            Layout.Column(p.Content, 20);

            int day = r.DailyIndex + 1;
            RewardCards.Row(p.Content, "calendar", "Daily bonus",
                r.CanClaimDaily ? "Day " + day + ": " + r.Config.Daily[r.DailyIndex] + " waiting for you" : "Collected today. Come back tomorrow!",
                r.CanClaimDaily ? "Collect" : "Open", BtnStyle.Primary, b => DailyBonusPopup.Show(canvas, () => Refresh(p, canvas)), null, r.CanClaimDaily);

            string spinDesc = r.FreeSpinsLeft > 0 ? r.FreeSpinsLeft + " free spin" + (r.FreeSpinsLeft > 1 ? "s" : "") + " today" :
                r.AdSpinsLeft > 0 ? r.AdSpinsLeft + " video spins left today" : "Back tomorrow with a free spin";
            RewardCards.Row(p.Content, "wheel", "Lucky spin", spinDesc, "Spin", BtnStyle.Primary, b => SpinPopup.Show(canvas, () => Refresh(p, canvas)), null, r.FreeSpinsLeft > 0);

            RewardCards.Row(p.Content, "pass", "Flow Pass",
                r.PassActive ? "Active · " + r.PassDaysLeft + " days left" : "30 days of daily gifts and no ads",
                r.CanClaimPassDaily ? "Collect" : "View", BtnStyle.Brass, b => PassPopup.Show(canvas, () => Refresh(p, canvas)), "pass_ticket", r.CanClaimPassDaily);

            int coinsLeft = app.Economy.FreeCoinsLeftToday;
            bool coinsReady = coinsLeft > 0 && app.Ads.IsRewardedReady(AdPlacement.RewardedFreeCoins);
            RewardCards.Row(p.Content, "video", "Free coins", "+" + app.Economy.Config.FreeCoinsReward + " coins · " + coinsLeft + " left today",
                coinsLeft > 0 ? "Watch" : "Tomorrow", BtnStyle.Primary, b =>
                {
                    b.Interactable = false;
                    app.Ads.ShowRewarded(AdPlacement.RewardedFreeCoins, () =>
                    {
                        app.AdPolicy.NoteRewardedShown();
                        app.Economy.ClaimFreeCoins();
                        app.Analytics.Log("ad_rewarded_earned", "placement", "free_coins");
                        RewardCards.Celebrate(new Prize(app.Economy.Config.FreeCoinsReward, 0));
                    }, () => Refresh(p, canvas));
                }, "coin").Interactable = coinsReady;

            int hintsLeft = r.FreeHintVideosLeft;
            bool hintReady = hintsLeft > 0 && app.Ads.IsRewardedReady(AdPlacement.RewardedFreeHint);
            RewardCards.Row(p.Content, "hint", "Free hint", "+1 hint · " + hintsLeft + " left today",
                hintsLeft > 0 ? "Watch" : "Tomorrow", BtnStyle.Brass, b =>
                {
                    b.Interactable = false;
                    app.Ads.ShowRewarded(AdPlacement.RewardedFreeHint, () =>
                    {
                        app.AdPolicy.NoteRewardedShown();
                        if (r.GrantFreeHintVideo())
                        {
                            app.Analytics.Log("ad_rewarded_earned", "placement", "free_hint");
                            RewardCards.Celebrate(new Prize(0, 1));
                        }
                    }, () => Refresh(p, canvas));
                }, "hint_token").Interactable = hintReady;

            // reflect videos that finish loading while the screen is open
            Action ads = () => { if (p && !p.IsClosing && (coinsLeft > 0 && !coinsReady || hintsLeft > 0 && !hintReady)) Refresh(p, canvas); };
            app.Ads.AvailabilityChanged += ads;
            Action econ = () => { if (pill.label) pill.label.text = app.Economy.Coins.ToString(); };
            app.Economy.Changed += econ;
            p.Closed += () => { app.Ads.AvailabilityChanged -= ads; app.Economy.Changed -= econ; };
        }

        /// <summary>Rebuild in place (after something was collected).</summary>
        static void Refresh(RewardsPopup p, Transform canvas)
        {
            if (!p || p.IsClosing) return;
            var unsubscribe = p.Closed;
            p.Closed = null;
            unsubscribe?.Invoke();
            Destroy(p.gameObject);
            Show(canvas);
        }
    }

    // ------------------------------------------------------------------ daily bonus

    public sealed class DailyBonusPopup : Popup
    {
        public static void Show(Transform canvas, Action closed = null)
        {
            var app = App.I;
            var r = app.Rewards;
            var p = Open<DailyBonusPopup>(canvas, new Vector2(940, 1220), "Daily bonus");
            p.CloseButton();
            p.Closed += closed;

            var sub = UIKit.Text(p.Card, "Come back every day. Day 7 is a big gift!", 34, Palette.InkSoft);
            UIKit.HBand(sub.rectTransform, 1f, -232, 50, 60);

            var tiles = new RectTransform[7];
            for (int i = 0; i < 7; i++)
            {
                bool big = i == 6;
                float x = i < 4 ? -315 + i * 210 : big ? 210 : -315 + (i - 4) * 210;
                float y = i < 4 ? -400 : -660;
                tiles[i] = UIKit.Rect(p.Card, "Day" + (i + 1));
                UIKit.Place(tiles[i], new Vector2(0.5f, 1), new Vector2(x, y), new Vector2(big ? 400 : 190, 240));
            }

            var claim = UIKit.Button(p.Card, "Collect", BtnStyle.Primary, null, "check", 50);
            UIKit.Place((RectTransform)claim.transform, new Vector2(0.5f, 0), new Vector2(0, 280), new Vector2(620, 150));
            var twice = UIKit.Button(p.Card, "Video: collect ×2", BtnStyle.Brass, null, "video", 40);
            UIKit.Place((RectTransform)twice.transform, new Vector2(0.5f, 0), new Vector2(0, 120), new Vector2(620, 130));

            void Draw()
            {
                int collected = r.DailyCollectedInCycle;
                int today = r.DailyIndex;
                bool canClaim = r.CanClaimDaily;
                for (int i = 0; i < 7; i++)
                {
                    var t = tiles[i];
                    for (int k = t.childCount - 1; k >= 0; k--) Destroy(t.GetChild(k).gameObject);
                    bool isToday = i == today;
                    bool done = i < collected;
                    var prize = r.Config.Daily[i];
                    if (isToday && canClaim)
                    {
                        var glow = UIKit.Img(t, "glow", Palette.ActionMint.WithAlpha(0.9f), "glow");
                        UIKit.Stretch(glow.rectTransform, -40, -40, -40, -40);
                        Wobble.Add(glow.gameObject, Wobble.Kind.Glow, 0.3f, 3f);
                    }
                    UIKit.Stretch(UIKit.Img(t, "card", isToday && canClaim ? Palette.LightMint : Color.white, "bg").rectTransform);
                    var label = UIKit.Text(t, "Day " + (i + 1), 32, Palette.Ink, UIKit.FontHeavy);
                    UIKit.HBand(label.rectTransform, 1f, -34, 44, 8);
                    var art = UIKit.Img(t, i == 6 ? "gift_box" : RewardCards.Icon(prize), Color.white, "art");
                    art.preserveAspect = true;
                    UIKit.Place(art.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 4), i == 6 ? new Vector2(130, 130) : new Vector2(96, 96));
                    var amt = UIKit.Text(t, i == 6 ? prize.Coins + " coins + " + prize.Hints + " hints" : RewardCards.Short(prize), 30, Palette.BrassInk, UIKit.FontHeavy);
                    UIKit.HBand(amt.rectTransform, 0f, 34, 44, 6, 0.5f);
                    amt.enableAutoSizing = true;
                    amt.fontSizeMin = 20;
                    amt.fontSizeMax = 30;
                    if (done)
                    {
                        var veil = UIKit.Img(t, "card", Palette.DeepTeal.WithAlpha(0.38f), "veil");
                        UIKit.Stretch(veil.rectTransform);
                        var ok = UIKit.Img(t, "circle_body", Palette.ActionMint, "okbg");
                        UIKit.Place(ok.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(92, 92));
                        var tick = UIKit.Img(ok.rectTransform, "icon_check", Palette.Ink, "tick");
                        UIKit.Stretch(tick.rectTransform, 18, 18, 18, 18);
                    }
                }
                claim.gameObject.SetActive(canClaim);
                bool adReady = app.Ads.IsRewardedReady(AdPlacement.RewardedDailyDouble);
                if (canClaim)
                {
                    twice.SetLabel(adReady ? "Video: collect ×2" : "Video not ready");
                    twice.Interactable = adReady;
                    twice.gameObject.SetActive(true);
                }
                else if (r.CanDoubleDaily)
                {
                    twice.SetLabel(adReady ? "Video: double it" : "Video not ready");
                    twice.Interactable = adReady;
                    twice.gameObject.SetActive(true);
                }
                else
                {
                    twice.SetLabel("Come back tomorrow");
                    twice.Interactable = false;
                    twice.gameObject.SetActive(true);
                }
            }

            claim.OnClick = () =>
            {
                if (!r.CanClaimDaily) return;
                var prize = r.ClaimDaily();
                RewardCards.Celebrate(prize);
                Tween.Punch(tiles[r.DailyIndex], 0.15f, 0.4f);
                Draw();
            };
            twice.OnClick = () =>
            {
                if (r.CanClaimDaily)
                {
                    // collect the day's prize now, the video adds it a second time
                    var prize = r.ClaimDaily();
                    RewardCards.Celebrate(prize);
                    Draw();
                }
                if (!r.CanDoubleDaily) return;
                twice.Interactable = false;
                app.Ads.ShowRewarded(AdPlacement.RewardedDailyDouble, () =>
                {
                    app.AdPolicy.NoteRewardedShown();
                    var bonus = r.DoubleDaily();
                    app.Analytics.Log("ad_rewarded_earned", "placement", "daily_double");
                    RewardCards.Celebrate(bonus);
                }, () => { if (p) Draw(); });
            };
            Draw();
            Action ads = () => { if (p && !p.IsClosing) Draw(); };
            app.Ads.AvailabilityChanged += ads;
            p.Closed += () => app.Ads.AvailabilityChanged -= ads;
        }
    }

    // ------------------------------------------------------------------ lucky spin

    public sealed class SpinPopup : Popup
    {
        bool spinning;

        public static void Show(Transform canvas, Action closed = null)
        {
            var app = App.I;
            var r = app.Rewards;
            var p = Open<SpinPopup>(canvas, new Vector2(940, 1560), "Lucky spin");
            var close = p.CloseButton();
            p.Closed += closed;

            // wheel: segment i is centred i × 45° clockwise from the top (matches the wheel sprite)
            var wheelRoot = UIKit.Rect(p.Card, "Wheel");
            UIKit.Place(wheelRoot, new Vector2(0.5f, 1), new Vector2(0, -650), new Vector2(680, 680));
            var spinner = UIKit.Rect(wheelRoot, "Spinner");
            UIKit.Stretch(spinner);
            UIKit.Stretch(UIKit.Img(spinner, "wheel", Color.white, "wheel").rectTransform);
            for (int i = 0; i < 8; i++)
            {
                var prize = r.Config.Wheel[i];
                float ang = i * 45f;
                var slot = UIKit.Rect(spinner, "Prize" + i);
                slot.anchorMin = slot.anchorMax = new Vector2(0.5f, 0.5f);
                slot.sizeDelta = new Vector2(150, 190);
                slot.localRotation = Quaternion.Euler(0, 0, -ang);
                slot.anchoredPosition = Quaternion.Euler(0, 0, -ang) * new Vector3(0, 205, 0);
                var icon = UIKit.Img(slot, RewardCards.Icon(prize), Color.white, "icon");
                icon.preserveAspect = true;
                UIKit.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 28), new Vector2(i == 7 ? 96 : 78, i == 7 ? 96 : 78));
                var txt = UIKit.Text(slot, prize.Hints > 0 ? "×" + prize.Hints : prize.Coins.ToString(), i == 7 ? 44 : 38, Palette.Ink, UIKit.FontHeavy);
                UIKit.Place(txt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -44), new Vector2(150, 54));
            }
            var hub = UIKit.Img(wheelRoot, "wheel_hub", Color.white, "hub");
            UIKit.Place(hub.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150, 150));
            var pointer = UIKit.Img(wheelRoot, "wheel_pointer", Color.white, "pointer");
            UIKit.Place(pointer.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, 40), new Vector2(104, 136));

            var info = UIKit.Text(p.Card, "", 34, Palette.InkSoft);
            UIKit.HBand(info.rectTransform, 0f, 330, 50, 60);
            var btn = UIKit.Button(p.Card, "Spin", BtnStyle.Primary, null, "wheel", 54);
            UIKit.Place((RectTransform)btn.transform, new Vector2(0.5f, 0), new Vector2(0, 190), new Vector2(640, 160));

            void Draw()
            {
                int free = r.FreeSpinsLeft, viaAd = r.AdSpinsLeft;
                bool adReady = app.Ads.IsRewardedReady(AdPlacement.RewardedSpin);
                info.text = free > 0 ? free + " free spin" + (free > 1 ? "s" : "") + " today · then " + viaAd + " with videos"
                    : viaAd > 0 ? viaAd + " video spin" + (viaAd > 1 ? "s" : "") + " left today" : "A new free spin arrives tomorrow";
                if (free > 0) { btn.SetLabel("Spin"); btn.Icon.sprite = UIKit.S("icon_wheel"); btn.Interactable = !p.spinning; }
                else if (viaAd > 0) { btn.SetLabel(adReady ? "Video spin" : "Video not ready"); btn.Icon.sprite = UIKit.S("icon_video"); btn.Interactable = adReady && !p.spinning; }
                else { btn.SetLabel("Come back tomorrow"); btn.Interactable = false; }
            }

            void Run(bool viaAd)
            {
                int seg = r.Spin(viaAd);
                if (seg < 0) { Draw(); return; }
                p.spinning = true;
                close.Interactable = false;
                Draw();
                var prize = r.Config.Wheel[seg];
                float start = spinner.localEulerAngles.z;
                float target = seg * 45f + UnityEngine.Random.Range(-14f, 14f);
                float delta = Mathf.Repeat(target - start, 360f) + 360f * 5;
                int lastTick = -1;
                Tween.Run(4.2f, k =>
                {
                    if (!spinner) return;
                    float z = start + delta * k;
                    spinner.localRotation = Quaternion.Euler(0, 0, z);
                    int tick = Mathf.FloorToInt((z + 22.5f) / 45f);
                    if (tick != lastTick) { lastTick = tick; app.Audio.Play("rotate", 0.35f, 0.04f, 1.2f, 0.02f); }
                }, Ease.OutCubic, () =>
                {
                    if (!p) return;
                    p.spinning = false;
                    close.Interactable = true;
                    Tween.Punch(pointer.transform, 0.25f, 0.4f);
                    RewardCards.Celebrate(prize);
                    Draw();
                });
            }

            btn.OnClick = () =>
            {
                if (p.spinning) return;
                if (r.FreeSpinsLeft > 0) { Run(false); return; }
                if (r.AdSpinsLeft <= 0) return;
                btn.Interactable = false;
                app.Ads.ShowRewarded(AdPlacement.RewardedSpin, () =>
                {
                    app.AdPolicy.NoteRewardedShown();
                    app.Analytics.Log("ad_rewarded_earned", "placement", "lucky_spin");
                    if (p) Run(true);
                    else r.Spin(true); // screen closed while the video played: still give the prize
                }, () => { if (p) Draw(); });
            };
            Draw();
            Action ads = () => { if (p && !p.IsClosing) Draw(); };
            app.Ads.AvailabilityChanged += ads;
            p.Closed += () => app.Ads.AvailabilityChanged -= ads;
        }
    }

    // ------------------------------------------------------------------ Flow Pass

    public sealed class PassPopup : Popup
    {
        public static void Show(Transform canvas, Action closed = null)
        {
            var app = App.I;
            var r = app.Rewards;
            var p = Open<PassPopup>(canvas, new Vector2(920, 1500), "Flow Pass");
            p.CloseButton();
            p.Closed += closed;
            Layout.Column(p.Content, 18);

            var ticket = UIKit.Img(p.Content, "pass_ticket", Color.white, "ticket");
            ticket.preserveAspect = true;
            Layout.Sized(ticket, 200);
            var status = UIKit.Text(p.Content, r.PassActive ? "Active · " + r.PassDaysLeft + (r.PassDaysLeft == 1 ? " day left" : " days left") : "30 days of rewards",
                44, r.PassActive ? Palette.Success : Palette.Ink, UIKit.FontHeavy);
            Layout.Sized(status, 64);

            var cfg = r.Config;
            Perk(p.Content, "coin", "500 coins right away", true);
            Perk(p.Content, "hint_token", cfg.PassDaily.Coins + " coins + " + cfg.PassDaily.Hints + " hint every day", true);
            Perk(p.Content, "icon_shield", "No ads between levels", false);
            Perk(p.Content, "icon_wheel", "+" + cfg.PassExtraSpins + " free lucky spin every day", false);
            Layout.Spacer(p.Content, 6);

            if (r.PassActive)
            {
                var gift = UIKit.Button(p.Content, r.CanClaimPassDaily ? "Collect today's gift" : "Today's gift collected", BtnStyle.Primary, null, "gift", 44);
                gift.Interactable = r.CanClaimPassDaily;
                gift.OnClick = () =>
                {
                    var prize = r.ClaimPassDaily();
                    RewardCards.Celebrate(prize);
                    gift.SetLabel("Today's gift collected");
                    gift.Interactable = false;
                };
                Layout.Sized(gift, 140);
            }

            string price = app.Store.PriceOf(Catalog.FlowPass);
            var buy = UIKit.Button(p.Content, (r.PassActive ? "Add 30 days · " : "Get the pass · ") + price, BtnStyle.Success, null, "pass", 42);
            Layout.Sized(buy, 140);
            buy.OnClick = () =>
            {
                buy.Interactable = false;
                app.Store.Purchase(Catalog.FlowPass, res =>
                {
                    switch (res)
                    {
                        case PurchaseResult.Success:
                            app.Analytics.Log("iap_purchase", "product", Catalog.FlowPass);
                            RewardCards.Celebrate(new Prize(500, 0));
                            if (p)
                            {
                                p.Closed = null;
                                Destroy(p.gameObject);
                                Show(canvas, closed);
                            }
                            return;
                        case PurchaseResult.Pending: app.Overlay.Toast("Payment pending"); break;
                        case PurchaseResult.Unavailable: app.Overlay.Toast("The store isn't available on this device"); break;
                    }
                    if (buy) buy.Interactable = true;
                });
            };
            var note = UIKit.Text(p.Content, "One-time purchase, not a subscription. Collect each day's gift in Rewards.", 26, Palette.InkSoft);
            Layout.Sized(note, 70);
        }

        static void Perk(RectTransform parent, string sprite, string text, bool coloured)
        {
            var row = UIKit.Rect(parent, "Perk");
            Layout.Sized(row, 84);
            UIKit.Stretch(UIKit.Img(row, "rounded", Palette.LightMint.WithAlpha(0.48f), "bg").rectTransform);
            var ic = UIKit.Img(row, sprite, coloured ? Color.white : Palette.Ink, "icon");
            ic.preserveAspect = true;
            UIKit.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(56, 0), new Vector2(60, 60));
            var t = UIKit.Text(row, text, 34, Palette.Ink, UIKit.FontHeavy, TextAlignmentOptions.MidlineLeft);
            UIKit.Stretch(t.rectTransform, 106, 70, 0, 0);
            t.enableAutoSizing = true;
            t.fontSizeMin = 24;
            t.fontSizeMax = 34;
            var tick = UIKit.Img(row, "icon_check", Palette.Success, "tick");
            UIKit.Place(tick.rectTransform, new Vector2(1, 0.5f), new Vector2(-44, 0), new Vector2(44, 44));
        }
    }
}
