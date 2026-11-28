# Colorfall · The Art of Flow

## Install the graphics

Extract the archive into the root of a Colorfall checkout, where `Assets/`, `Docs/`, and `Tools/` already exist. The archive includes replacement graphics and nine replacement C# files, so apply it to a clean branch or merge those files if you have local changes. The reference revision was `23d7b5aa26e77bb58368f2cf3e896c4a5bbbb6d4`. [Colorfall source revision](https://github.com/SameerIrfan/ColorFall/tree/23d7b5aa26e77bb58368f2cf3e896c4a5bbbb6d4)

Open the project in Unity 6.3 and allow Unity to import the graphics. The project's existing asset postprocessor configures the sprites and nine-slice borders. Keep the checkout's existing `.meta` files. Unity creates metadata for the additional images.

## Graphics included

| Area | Contents |
| --- | --- |
| Home and splash | Illustrated Glass Garden, glazed Colorfall wordmark, currency badges, play button, and navigation controls |
| Level selection | Four illustrated world cards and matching unlock artwork, map backdrop, and distinct current, completed, available, and locked nodes |
| Puzzle | Refreshed tile, plinth, and pipe-collar visuals, inventory tray, seven pipe thumbnails, eight liquid symbols, and build, flow, and rebuild states |
| Menus | Pause, settings, privacy, store, Play Games, recipes, hints, tutorials, progress and exit confirmation, world unlock, retry, and victory |
| Rewards | Glazed stars, empty stars, coins, hint tokens, and retry artwork |
| Launcher and store listing | Legacy and round launcher icons, adaptive foreground and background, 512 × 512 store icon, and 1024 × 500 feature graphic |

The home screen uses a gently animated illustration. The existing realtime showcase remains the fallback if the illustration is absent. The daily challenge remains governed by the project's existing feature flag.

## Regenerate the PNGs

The archive includes the two original illustrations and the generator font under `Tools/art`. With Python, Pillow, and NumPy installed, run these commands from the repository root.

```sh
python Tools/art/make_ui.py
python Tools/art/make_icon.py
```

Fraunces is distributed with its SIL Open Font License in `Tools/art/Fonts/OFL-Fraunces.txt`.

## Illustration prompts

The two images in `Tools/art/Illustrations` were generated with the built-in ImageGen tool. The production textures use crops and edge fades from these originals.

### Glass Garden

> Use case: stylized-concept. Asset: original portrait home-menu backdrop for Colorfall, a wholesome children's glass-pipe puzzle game. Create a beautiful handcrafted 3D toy diorama called The Glass Garden, viewed isometrically from three-quarter overhead. On a rounded ivory porcelain plinth stands a magical tiny mint garden with white and peach ceramic flowers, rounded lush leaves, a round flask of tropical blue water, brass collars, and plump transparent aquamarine glass pipes that we can clearly see turning 90 degrees. One main tall rounded greenhouse and a bright coral-pink bloom create a charming clear silhouette. Premium polished ceramic toy rendering, rich deep teal backdrop with gentle sea-green studio glow behind the diorama, playful yet elegant, soft warm highlights, no people or mascots. Artwork composition for actual portrait mobile home screen: diorama centered horizontally, spanning 84% of width, between 26% and 70% of frame height. Top 24% and bottom 27% completely quiet dark teal background with no objects for the native logo and controls. A few subtle liquid droplets near the model only. Full-bleed portrait around 2:3. No typography, letters, signs, UI, borders, or watermark.

### World art atlas

> Use case: stylized-concept. Asset: one 2 by 2 texture atlas of FOUR game world thumbnail photographs for a premium children's mobile puzzle, strictly four equal edge-to-edge quadrants with exact split at half-height and half-width. Each quadrant is an independent deep dark coloured studio background with one centered fully-contained miniature isometric porcelain toy diorama, with clear negative space inside all four edges, especially 10% around the perimeter. The composition in each square will be used as a small horizontal card foreground cropped near its center. Upper left: mint greenhouse and coral flower, glass cyan pipe and gold collars, dark teal background. Upper right: golden brass workshop, chunky copper gears, honey-coloured flask, dark espresso backdrop. Lower left: amethyst crystal cave, large faceted clusters, gem violet flow pipe, deep aubergine background. Lower right: floating ivory garden island with toy windmill and cloud wisps, sky-blue pipe and grass, dark dusty blue backdrop. All four are like tiny sculpted tabletop toys: smooth baked ceramic, subtle brass, readable silhouettes, bright cheerful colors, expensive soft lighting, one dominant feature on each. Square canvas, no dividers or grid lines, artwork never crosses quadrants, no text, no logos, no lettering, no typography, no emblems or UI.
