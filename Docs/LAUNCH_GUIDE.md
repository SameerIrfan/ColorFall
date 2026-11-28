# Colorfall: enable ads and publish on Google Play

Your step-by-step checklist from "no accounts" to "live on Google Play with real ads". Work through it top to bottom.
Steps marked **→ send to Claude** are where I change the project and rebuild for you.

Google changes Console screens and policies often. If a menu name or number differs from what's written here,
follow what the Console shows and tell me what you see.

---

## 0. Decide these first (they're hard or impossible to change later)

| Decision | Current value | Notes |
|---|---|---|
| **Package name** | `com.colorfallstudio.colorfall` | **Permanent after the first upload.** Usually `com.<yourname or studio>.colorfall`, lowercase. |
| **Developer / studio name** | `Colorfall Studio` | Shown under the title on Play. Must match your Play Console developer name. |
| **Support email** | — | Public on the store listing and in the privacy policy. A separate address is fine (e.g. a new Gmail). |
| **Website** | — | Needed for the privacy policy and `app-ads.txt` (section 3). |
| **Account type** | — | **Personal** (you as a person) or **Organization** (needs a registered business and a D-U-N-S number). |

**→ send to Claude:** the package name and studio name you want (or "keep them"), plus your support email. I'll update
the project and fill in the privacy policy.

---

## 1. Google Play Console developer account (start now; verification can take days)

1. Go to **play.google.com/console** and sign in with the Google account that will own the game.
2. Choose **Personal** or **Organization**, pay the one-time **US$25** registration fee.
3. Complete **identity verification** (government ID; organizations also need D-U-N-S). Verify the contact email and
   phone number.
4. If asked, install the **Play Console app** on your Android phone and sign in there to confirm you have access to a real
   device.
5. **Personal accounts:** new personal accounts must run a **closed test with at least 12 testers who stay opted in for
   14 days in a row** before they can publish to production (section 8). Start collecting **15–20 Gmail addresses** of
   friends/family now; some people always drop out.
6. **Setup → Payments profile:** create the payments (merchant) profile and fill in your tax details. You need this to
   sell in-app purchases.

## 2. AdMob account

1. Go to **admob.google.com** and sign in with the **same Google account**.
2. Accept the terms, then fill in **Payments** (address, tax info). Your account must be approved before ads are paid.
3. **Never tap your own live ads**, and don't ask friends to. AdMob can ban the account for invalid clicks. Use test
   devices (section 4.4).

## 3. Website: privacy policy + app-ads.txt

Play requires a public **privacy policy URL** for any app with ads. AdMob needs an **app-ads.txt** file at the **root**
of the website you list as your developer website. A free GitHub Pages "user site" does both:

1. On GitHub, create a **new public repository** named exactly **`SameerIrfan.github.io`** (your username + `.github.io`).
2. Add a file **`index.html`** (any simple page, e.g. "Colorfall by <your name>" and a link to the privacy policy).
3. Add a file **`privacy.html`** (or `privacy/index.html`) with the privacy policy. Use
   `Docs/store-listing/privacy-policy.md`; I'll convert it to HTML with your name/email/date filled in.
4. Add a file **`app-ads.txt`** containing the single line AdMob gives you (section 4.5), e.g.
   `google.com, pub-1234567890123456, DIRECT, f08c47fec0942fa0`
5. In the repository: **Settings → Pages → Source: deploy from branch `main`, folder `/root`**. After a minute,
   `https://sameerirfan.github.io/privacy.html` and `https://sameerirfan.github.io/app-ads.txt` must load in a browser.

**→ send to Claude:** "make the website files" and I'll produce `index.html`, `privacy.html` and `app-ads.txt` for you to upload.

---

## 4. AdMob: create the app and the ad units

### 4.1 Add the app
1. AdMob → **Apps → Add app → Android**.
2. "Is the app listed on a supported app store?" → **No** (it isn't published yet). Name: **Colorfall: The Art of Flow**.
3. You'll get an **App ID** like `ca-app-pub-1234567890123456~1234567890` (with a **~**).

### 4.2 Create five ad units (Apps → Colorfall → Ad units → Add ad unit)

| Ad unit name | Format | Settings |
|---|---|---|
| `Rewarded_Hint` | **Rewarded** | Reward amount **1**, reward item **reward** (the game decides the real reward). Server-side verification: off. |
| `Rewarded_ExtraHint` | **Rewarded** | same |
| `Rewarded_DoubleCoins` | **Rewarded** | same |
| `Rewarded_FreeCoins` | **Rewarded** | same |
| `Interstitial_LevelBreak` | **Interstitial** | defaults (both image and video allowed) |

Optional (recommended for clearer reporting; if you skip them, these placements reuse the units above):

| Ad unit name | Format | Used for |
|---|---|---|
| `Rewarded_DailyDouble` | **Rewarded** | Doubling the daily bonus |
| `Rewarded_Spin` | **Rewarded** | Extra lucky spins (3 per day) |
| `Rewarded_FreeHint` | **Rewarded** | Free hint in Rewards / Store (3 per day) |

Each gives an **ad unit ID** like `ca-app-pub-1234567890123456/1234567890` (with a **/**).

### 4.3 Consent messages (required for Europe/UK and US states)
1. AdMob → **Privacy & messaging**.
2. **European regulations (GDPR):** create a message for Colorfall, add your privacy policy URL, choose the default
   consent options, **publish**.
3. **US state regulations:** create and **publish** the message for Colorfall too.

The game already shows Google's consent form (UMP) on first launch where it's required, and has
**Settings → Privacy options** for players to change their choice.

### 4.4 Test devices (so your own testing never counts as real traffic)
1. On your phone: **Settings → Google → Ads** (or *Privacy → Ads*) and copy the **advertising ID**.
2. AdMob → **Settings → Test devices → Add test device**: Android, paste the ID.
3. Ads on that phone will now show a "Test Ad" label even with the live IDs.

### 4.5 app-ads.txt
AdMob → **Apps → View all apps → app-ads.txt** (or the app's settings) shows your exact line. Put it in the website's
`app-ads.txt` (section 3). AdMob verifies it **after** the app is live on Play and linked (section 9).

**→ send to Claude:** the **App ID** and the **ad unit IDs** (five, or eight with the optional ones). They aren't secret.

---

## 5. What I do with the IDs (you don't need to touch the project)

1. Put them into `AdsConfig` (`Assets/_Colorfall/Scripts/Game/Services/AdService.cs`): `LiveAppId`,
   `LiveRewardedHint`, `LiveRewardedExtraHint`, `LiveRewardedDoubleCoins`, `LiveRewardedFreeCoins`, `LiveInterstitial`.
2. Write the live App ID into the Android manifest (Project Setup does this automatically when `LiveAppId` is set).
3. Apply your package name / studio name if you changed them.
4. Build a new signed **AAB** (for Play) and **APK** (for your phone), and check that the release build uses the live IDs.
   Development builds always keep Google's test ads.

How ads behave in the game:
- **Rewarded videos:** free hints in a level (up to 3 per level), extra hints, ×2 coins after a win, +25 free coins
  (5 per day), a free hint (3 per day), doubling the daily bonus (once a day) and extra lucky spins (3 per day). The
  reward is given only after the video is watched.
- **Free rewards:** a 7-day daily bonus calendar and one free lucky spin every day (Rewards button on the home screen).
- **Interstitials:** only between levels, never before 6 completed levels, at most every 4 levels and 3 minutes,
  never right after a rewarded video, never during a puzzle. **Remove Ads**, the Starter Pack or an active
  **Flow Pass** turns them off.

---

## 6. Play Console: create the app and fill in "App content"

### 6.1 Create the app
**Home → Create app**: App name **Colorfall: The Art of Flow** · Default language **English (United States)** ·
**Game** · **Free** · tick the declarations → **Create app**.

### 6.2 Dashboard → "Set up your app" (answers)

| Task | Answer |
|---|---|
| **Privacy policy** | `https://sameerirfan.github.io/privacy.html` (section 3) |
| **App access** | *All functionality is available without any access restrictions* (Play Games sign-in is optional) |
| **Ads** | **Yes, my app contains ads** |
| **Content rating** | Start the IARC questionnaire: email = your support email · category **Game** (puzzle). Violence / fear / sexuality / language / drugs / gambling: **No**. Users interact or share content: **No**. Shares location: **No**. Digital purchases: **Yes**. Ads: **Yes**. Expected result: **Everyone / PEGI 3**. |
| **Target audience and content** | Ages **13–15, 16–17, 18 and over** (not under 13; this keeps the normal ad rules). "Could the app unintentionally appeal to children?" Answer honestly; if Google decides it does, tell me and I'll switch to family-safe ad settings. |
| **News app** | No |
| **COVID-19 apps** | Not a COVID-19 app |
| **Government app** | No |
| **Financial features** | None |
| **Health** | None |
| **Advertising ID** | **Yes**, the app uses the advertising ID → purposes: **Advertising or marketing**, **Analytics** |
| **Data safety** | See 6.3 |

### 6.3 Data safety (recommended answers; cross-check before submitting)

Check Google's AdMob page "Prepare for Google Play's Data safety section", and Unity's page for Unity IAP data
practices. They are the source of truth for what each library collects.

- Does the app collect or share user data? **Yes**.
- Is all collected data encrypted in transit? **Yes**.
- Can users request deletion? **Yes** (by email, as stated in the privacy policy).

| Data type | Collected | Shared | Why | Optional? |
|---|---|---|---|---|
| **Location → Approximate location** (from IP, by AdMob) | Yes | Yes | Advertising, Analytics, Fraud prevention | Not optional |
| **Device or other IDs** (advertising ID, app set ID) | Yes | Yes | Advertising, Analytics, Fraud prevention | Not optional |
| **App activity → App interactions** (ad views/taps) | Yes | Yes | Advertising, Analytics | Not optional |
| **App info and performance → Diagnostics / Crash logs** (AdMob SDK) | Yes | No | Analytics, App functionality | Not optional |
| **Financial info → Purchase history** (in-app purchases via Google Play / Unity IAP) | Yes | No | App functionality | Not optional |
| **App activity → Other actions** (game progress for Play Games cloud save) | Yes | No | App functionality | **Optional** (only if the player signs in) |

### 6.4 Store listing (Grow → Store presence → Main store listing)
Copy from `Docs/store-listing/listing.md`:
- **App name:** Colorfall: The Art of Flow
- **Short description** and **Full description**: from the file
- **App icon:** `Docs/store-listing/play_icon_512.png`
- **Feature graphic:** `Docs/store-listing/feature_graphic_1024x500.png`
- **Phone screenshots:** pick 4–8 from `Docs/store-listing/screenshots/` (I suggest 00 menu, 02 level 16 restore,
  03 level 30 restore, 06 caverns, 08 isles, 05 map)
- **Category:** Game → **Puzzle** · Tags: puzzle, casual, relaxing
- **Contact details:** your support email + website `https://sameerirfan.github.io`

Tablet screenshots are optional. Ask me if you want 7"/10" captures.

---

## 7. First upload: internal testing (also unlocks in-app products)

1. **Testing → Internal testing → Create new release.**
2. **App integrity / Play App Signing:** accept **Google-managed app signing**. Your keystore in `D:\ColorfallKeys` stays
   your **upload key**. **Back that folder up in two places before this step.**
3. Upload **`Builds/Colorfall-1.0.0.aab`** (the live-ads build from section 5). Under the release, upload the
   **native debug symbols** zip from `Builds/` (`…symbols.zip`) so crash reports are readable.
4. Release name `1.0.0`, release notes from `listing.md` → **Save → Review release → Start rollout to Internal testing**.
5. **Testers** tab: create an email list with your own Gmail (and anyone helping) → copy the **opt-in link**, open it on
   your phone, accept, and install from Play.

### 7.1 In-app products (Monetize → Products → In-app products)
Create these exactly (the IDs must match the code), set prices, **Activate** each:

| Product ID | Name | Price (suggested) |
|---|---|---|
| `flow_pass` | Flow Pass (30 days: 500 coins now, 100 coins + 1 hint daily, no ads between levels, +1 daily spin) | $4.99 |
| `starter_pack` | Starter Pack (no ads + 1,000 coins + 10 hints) | $4.99 |
| `remove_ads` | Remove Ads | $2.99 |
| `coins_small` | Pouch of Coins (500) | $0.99 |
| `coins_medium` | Chest of Coins (1,800) | $2.99 |
| `coins_large` | Vault of Coins (5,000) | $6.99 |

All six are **one-time products**. `coins_*` and `flow_pass` are consumed by the game (the pass can be bought again to
add 30 more days); `starter_pack` and `remove_ads` are kept forever (restorable). The Flow Pass is deliberately **not a
subscription**: no auto-renewal, cancellation flow or subscription policy to manage.

### 7.2 License testing (free test purchases)
**Setup → License testing**: add your Gmail(s), response **RESPOND_NORMALLY**. On your phone (installed from the
internal track) buy each product with the test card. Check that coins arrive, Remove Ads stops interstitials, and
**Settings → Restore buys** works after reinstalling.

### 7.3 Pre-launch report
**Testing → Pre-launch report** runs the game on Google's devices automatically. Send me anything listed under
crashes or ANRs.

---

## 8. Closed testing (personal accounts: 12+ testers for 14 days)

1. **Testing → Closed testing → Create track** (or use "Alpha") → **Create new release** → add the same AAB
   (or a newer one I build) → roll out.
2. **Testers:** add your 15–20 Gmail addresses (email list) → share the **opt-in link**. Each tester must open it,
   tap **Become a tester**, and install from Play.
3. Keep **at least 12 testers opted in for 14 days in a row**. Ask them to play a few levels on several days and send
   feedback.
4. Ship at least **one update** during the test (send me the feedback; I fix it and build a new AAB with a higher
   version code).
5. After 14 days: **Dashboard → Apply for production**. Answer the questions about your test honestly (I can draft the
   answers from the feedback you got).

Organization accounts skip this step and can go straight to production.

---

## 9. Production release

1. **Production → Countries/regions:** add the countries (all, or start with a few).
2. **Production → Create new release** → add the final AAB + symbols → release notes → **Review release**.
3. Choose a **staged rollout of 20%** → **Start rollout to Production** → it goes to **review** (new apps can take
   several days).
4. After approval:
   - **AdMob → Apps → Colorfall → App settings → Add app store details:** link it to the Play listing. AdMob reviews the
     app; until then you may see "limited ad serving" for a short time (normal for new apps).
   - **AdMob → app-ads.txt:** check that it shows *Verified* (can take 24 h+).
   - Watch **Android vitals** (crashes, ANRs) for ~48 hours, then raise the rollout to **50%**, then **100%**.

---

## 10. Optional: Google Play Games (sign-in, cloud save, achievements)
Follow `Docs/store-listing/play-games.md` once the app exists in the Console. Send me the **resources XML** it gives
you and I'll turn on sign-in and the achievements in a new build. Until then the game shows "Soon" for Play Games and
works normally.

---

## Summary: what to send me, and when

| When | Send me |
|---|---|
| Now | Final **package name**, **studio name**, **support email** (or "keep them") |
| After section 3 | "make the website files" (privacy page + app-ads.txt) |
| After section 4 | AdMob **App ID** + the **5 ad unit IDs** → I build the live-ads AAB/APK |
| During sections 7–8 | Tester feedback, pre-launch report issues → I ship updates |
| After section 10 | Play Games **resources XML** (optional) |
