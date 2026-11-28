# Google Play Games Services: setup checklist

Colorfall already contains the sign-in, cloud save, achievements and leaderboard code (official plugin v2.3.0 in
`Assets/GooglePlayGames`). It stays switched off until a Play Games project id is configured, so builds made before
then simply show "Available once Colorfall is on Google Play" in Settings, and nothing crashes.

## What the player gets
- **Automatic sign-in** with their Google Play Games profile (returning players are signed in silently; the
  controller button on the home screen and **Settings → Google Play Games → Sign in** start it by hand).
- **Cloud save:** progress is backed up to their Google account (Saved Games) and merged on another phone. The merge
  keeps the best stars per level, never drops a purchase, and takes coins from the most recent save.
- **Achievements** and a **total-stars leaderboard**.

## Steps (after the app exists in Play Console)
1. **Play Console → Grow users → Play Games Services → Setup and management → Configuration**: when asked whether
   the game already uses Google APIs, choose **No, create a new Play Games Services project**.
2. **Credentials → Add credential → Android**: package `com.colorfallstudio.colorfall` (or your final package name).
   Add **two** SHA-1 fingerprints: the **App signing key** (Play Console → Setup → App signing) and your **upload key**:
   `keytool -list -v -keystore D:\ColorfallKeys\colorfall-upload.keystore -alias colorfall-upload`
3. **Saved Games:** Configuration → Properties → turn **Saved Games** on.
4. **Achievements** (Grow users → Play Games Services → Achievements) — create these:

   | Key in code | Suggested name | Description | Points |
   |---|---|---|---|
   | `first_flow` | First Flow | Restore your first diorama | 5 |
   | `garden_restored` | Gardener | Finish every level in the Glass Garden | 20 |
   | `workshop_restored` | Master Craftsman | Finish every level in the Brass Workshop | 25 |
   | `caverns_restored` | Heart of the Mountain | Finish every level in the Crystal Caverns | 30 |
   | `isles_restored` | Sky Gardener | Finish every level in the Floating Isles | 40 |
   | `levels_250` | Halfway to the Sky | Restore 250 dioramas | 30 |
   | `alchemist` | Alchemist | Brew your first Orange | 10 |
   | `perfect_10` | Perfect Flow | Earn three stars on 10 levels | 10 |
   | `perfect_30` | Flow Artist | Earn three stars on 30 levels | 20 |
   | `perfect_100` | Flow Master | Earn three stars on 100 levels | 40 |
   | `flawless` | Flawless | Earn three stars on every level | 50 |

5. **Leaderboard:** create one called **Total stars** (integer, larger is better).
6. **Get resources** (Achievements page → *Get resources* → Android XML) and send it to me. I will:
   - paste it into Unity (*Window → Google Play Games → Setup → Android setup*), which writes the app id;
   - fill the ids into `PlayGamesIds` in `Assets/_Colorfall/Scripts/Game/Services/PlayGamesService.cs`;
   - rebuild the AAB.
7. **Publish** the Play Games configuration (Play Games Services → *Publishing*) and add testers under
   *Testers* while it's unpublished.
8. **Data safety form:** declare "Game progress" and "App interactions" collected for app functionality (cloud
   save), linked to the user's Google account, not shared. The privacy policy draft already has a Google Play Games
   section.
