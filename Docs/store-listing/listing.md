# Google Play store listing (draft)

**App name (≤ 30):** Colorfall: The Art of Flow
**Category:** Puzzle · **Tags:** puzzle, casual, relaxing, logic
**Contains ads:** Yes · **In-app purchases:** Yes · **Price:** Free

## Short description (≤ 80 characters)
Build glass pipes, mix magical colours and bring miniature worlds back to life.

## Full description
Colorfall is a calm, beautiful puzzle game about building pipes of glass and brass.

Every level is a tiny porcelain diorama that has lost its colour. Drag pipes onto the board, turn them to line up
the openings, then press Play and watch the liquid flow. Split streams, merge springs and blend new colours in
Mixing Chambers. When the last drop lands, the whole garden blooms back to life.

THINK · BUILD · DISCOVER
• 500 puzzles across four worlds: the Glass Garden, the Brass Workshop, the Crystal Caverns and the Floating Isles
• Seven kinds of pieces: straights, corners, T-junctions, crosses, splitters, Mixing Chambers and reservoirs
• Colour mixing: Cyan + Yellow make Green, Yellow + Magenta make Red, Magenta + Cyan make Blue, and in the
  Crystal Caverns, Red + Yellow make Orange and Blue + Red make Violet
• Sign in with Google Play Games to back up your progress, unlock achievements and climb the star leaderboard
• Earn up to three stars: finish within par and spill nothing
• Relaxing music and gentle glassy sounds
• Short levels, perfect for a 2–5 minute break
• Colour-blind friendly: every colour also has its own symbol
• Hints whenever you're stuck. Nothing is ever locked behind a video.
• Daily bonus calendar, a free lucky spin every day, and the Flow Pass for daily gifts

Free to play. Optional videos give you hints and bonus coins, and a one-time purchase removes the
between-level ads.

Connect the flow. Create the colour. Restore the world.

## Release notes (v1.0.0)
First release: 500 levels in four worlds, Google Play Games sign-in with cloud save and achievements. Enjoy the flow!

## Graphics checklist
- [x] App icon 512×512 → `play_icon_512.png`
- [x] Feature graphic 1024×500 → `feature_graphic_1024x500.png`
- [x] Phone screenshots (portrait) → `screenshots/` (captured automatically; pick 4–8)
- [ ] 7" / 10" tablet screenshots (optional; capture on a tablet or emulator)

## In-app products to create (Monetize → Products → In-app products)
| Product ID | Type | Suggested price | Content |
|---|---|---|---|
| `flow_pass` | One-time (consumable) | $4.99 | 30 days: 500 coins now, 100 coins + 1 hint daily, no interstitials, +1 daily spin |
| `starter_pack` | One-time (non-consumable) | $4.99 | Remove Ads + 1,000 coins + 10 hints |
| `remove_ads` | One-time (non-consumable) | $2.99 | No interstitial ads |
| `coins_small` | Consumable | $0.99 | 500 coins |
| `coins_medium` | Consumable | $2.99 | 1,800 coins |
| `coins_large` | Consumable | $6.99 | 5,000 coins |

## AdMob ad units to create
| Unit name | Format | Where it's used |
|---|---|---|
| Rewarded_Hint | Rewarded | Free hint when out of hint tokens |
| Rewarded_ExtraHint | Rewarded | Extra hint in the same level |
| Rewarded_DoubleCoins | Rewarded | ×2 coins on the victory screen |
| Rewarded_FreeCoins | Rewarded | +25 coins in the Store (5 per day) |
| Interstitial_LevelBreak | Interstitial | Between levels (every 4 levels, never before level 6) |
| Rewarded_DailyDouble (optional) | Rewarded | Double the daily bonus |
| Rewarded_Spin (optional) | Rewarded | Extra lucky spins |
| Rewarded_FreeHint (optional) | Rewarded | Free hint in Rewards / Store |

Then put the App ID and unit IDs into `Assets/_Colorfall/Scripts/Game/Services/AdService.cs` (`AdsConfig.Live…`) and rebuild.
