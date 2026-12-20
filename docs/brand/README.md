# Dokan brand

## The logo

An orange shopping trolley carrying groceries — broccoli, a tomato, a milk carton, a
baguette — above **দোকান** in cream, on a teal gradient tile.

The client supplied six variants; the one in use is **Bengali Cart Name** (bottom-left of
the sheet). The English "DOKAN" and icon-only variants were not chosen.

| File | What it is |
| --- | --- |
| `dokan-logo.png` | **The source.** The chosen tile, cut from the sheet (215×215). |
| `dokan-logo-sheet.png` | All six variants as supplied (1407×768), for reference. |
| `dokan-logo-art.png` | The trolley and lettering with the teal lifted off — generated. |
| `dokan-logo-1024.png` | Square master, corners filled — generated. |

`dokan-logo.png` is the only file to edit. The other two are rebuilt from it.

## Colours

The source tile sits on teal (`#219D9C` → `#003C32`). Since 2026-09-25 every generated icon
is redrawn on the **app's own green** instead, so the icon matches the app it opens:

| | Hex |
| --- | --- |
| Ground, top-left | `#2A6B4F` (`AppColors.forestLight`) |
| Ground, bottom-right | `#14382C` (`AppColors.forest`) |
| Trolley body | orange, roughly `#F5A46A` |
| Lettering | cream |

The ground colours live in `GROUND_FROM`/`GROUND_TO` in the generator; change them together
with `lib/core/theme.dart`. Inside the app (home header, web header) the mark is the trolley
alone, without দোকান, because the shop's name is written beside it:
`mobile/assets/brand/dokan-logo.png`, also generated.

## Rebuilding the icons

```bash
npm install sharp
node tools/brand/generate-icons.js
```

That writes every Android density, the adaptive and monochrome layers, the full iOS set,
and the web PWA icons. Nothing is edited by hand.

The generator does not simply resize the tile. It fits the teal gradient by least squares,
lifts the artwork off it, and redraws the ground at each target size — which is what keeps
the soft light glow around the source tile's edge out of the shipped icons, and lets the
Android adaptive layers blend into a background that matches exactly.

### The source is small

`dokan-logo.png` is 215px, cut from the 1407×768 sheet the client sent. Every Android size is 192px or under, so those are fine, but the
1024px iOS icon is upscaled about 5× and looks soft. **If a larger export of the same
artwork exists, drop it in as `dokan-logo.png` and re-run** — the generator reports the
source size and warns when it is under 512px. A 1024px export of the tile alone would
remove the warning entirely. Nothing else needs to change.
