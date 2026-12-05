# Plan: from Fluent-inspired to Fluent UI

## Goal

Make HA Desktop follow the Fluent 2 / Windows 11 design language consistently: materials, type,
color, spacing, shape, controls, motion and accessibility. Stay on Avalonia + FluentAvaloniaUI.
No change to Home Assistant behaviour.

## Status

All seven phases are implemented. What was and wasn't checked is under [Results](#results).

## Where we started

The base is good: `FluentAvaloniaTheme` follows the system theme and accent color, Settings uses
`FASettingsExpander`, and many surfaces already use Fluent brush resources. The gaps, from a read of
`src/HaDesktop.Tray` (static review, not a visual one):

| Area | Today |
|---|---|
| Type | 14 different font sizes (8–28) set inline; Inter forced on every OS |
| Corners | Radii 3, 4, 5, 6, 8, 12 and 14 set inline |
| Color | Hard-coded colors in the layout editor, group tile, status texts and edit flyout (e.g. `#0A84FF`, `OrangeRed`, `MediumSeaGreen`); secondary text done with `Opacity` |
| Materials | At the time of the audit: software rendering, so the desktop was not blurred (since changed) |
| Navigation | Hand-built `ListBox` sidebar |
| Settings rows | Connection and About are hand-built cards; Sensors is one long list of 23 toggles in plain grids |
| Hover | A 20px accent glow on every tile |
| Icons | Material Design Icons paths |
| Accessibility | No `AutomationProperties`; no key handling; camera tile and group quadrants react to the pointer only |
| Motion | Animation only in the layout editor |
| Shared styles | Almost none: styling is repeated per file and in C# |

## Decisions

1. **Materials:** GPU rendering with acrylic by default, plus a "Transparency effects" setting that
   switches to software rendering and solid surfaces after a restart. Implemented.
2. **macOS and Linux:** same layout, color and controls everywhere; Windows-only materials and system
   font, with solid surfaces and Inter elsewhere.
3. **Tile shape setting (Rounded / Square / Pill):** stays a user preference, Rounded by default.

## Materials test

Release build, Windows 11, dark theme, tray flyout only, a striped window behind it. Few runs on one
machine, so read the figures as approximate.

| Variant | Real blur | Private working set: never opened / open | Private bytes: never opened / open |
|---|---|---|---|
| As today (software rendering) | No, flat gray | 34 / 37–42 MB | 38 / 41–46 MB |
| Software + Windows system backdrop | No: washed-out light gray, text hard to read | 33 / 38–45 MB | 38 / 42–49 MB |
| GPU rendering + acrylic | Yes | 43 / 73–95 MB | 58 / 129–151 MB |

- The system backdrop calls all reported success, yet nothing showed through. Rounded corners and a
  window shadow did appear in that variant.
- With GPU rendering the window needs the Windows corner preference to get rounded corners.
- Not tested: light theme, the Settings window, memory after closing the flyout, Windows 10.

The test switch has since been removed; the shipped choice is in `WindowMaterial.cs`. The test led
to the decision above (the recommendation had been to make acrylic opt-in).

## Phases

Each phase builds, runs and can ship on its own. Size is relative: S, M, L.

### 1. Design tokens and shared styles (M)

- Add `Styles/Tokens.axaml` and `Styles/Controls.axaml`, included from `App.axaml`.
- Type ramp as style classes: Caption 12/16, Body 14/20, BodyStrong 14 semibold, BodyLarge 18/24,
  Subtitle 20/28, Title 28/36.
- Corner radius: 4 for controls, 8 for cards and overlays.
- Spacing on a 4px grid.
- Shared classes for card, secondary text, subtle (transparent) button and section header.
- Font: Segoe UI Variable on Windows, Inter as fallback.

*Done when:* no inline `FontSize` or `CornerRadius` remains outside the token files, except values
computed from the tile shape setting.

### 2. Color and theming (S)

- Replace UI colors with theme resources: status colors with the system critical, caution and success
  brushes; layout editor highlights with accent brushes; `Opacity` text with secondary and tertiary
  text brushes.
- Keep content colors: weather gradients, gauge thresholds, user tile swatches, text over camera
  images.
- Resolve brushes dynamically in C#, so a theme or accent change applies without a restart.

*Done when:* light, dark, a non-blue accent and Windows high contrast are all readable.

### 3. Settings window (L)

- Replace the `ListBox` sidebar with `FANavigationView`, including a compact mode for narrow widths.
- Move every setting into `FASettingsExpander` / `FASettingsExpanderItem`.
- Group Sensors into expanders (System, Audio, Camera, Network, Display), with each note as the
  item's description.
- Use `FAInfoBar` for connection errors, the GPU warning and app update status.
- Use `FAContentDialog` to confirm sign out and switching instance.
- Bring the entity picker to the same style: search box, filter, list rows, button bar.
- Split `SettingsWindow.axaml` into one `UserControl` per page.

*Done when:* all seven pages use the same row pattern and work at the minimum window size.

### 4. Tray flyout and tiles (L)

- Fine-tune the acrylic tint (see `WindowMaterial.cs` and the two window files); 8px corners, 1px stroke, shadow, consistent gap to the
  taskbar.
- Replace the hover glow with Fluent hover and pressed fills.
- Give all tiles one base style with rest, hover, pressed, on, disabled and focus states.
- Use subtle buttons for the header and media controls.
- Restyle weather, media player, detail flyouts, notification history and the tile edit flyout.
- Replace the emoji in empty states with vector icons.

*Risk:* 12px captions in 88×76 tiles may truncate, especially in German and Russian. Test all five
languages; adjust tile content before dropping below the ramp.

### 5. Icons (M)

- Swap the paths in `TileIcons.cs` for Fluent UI System Icons (MIT), keeping the same keys so saved
  tile settings still work.
- Where Fluent has no good match (some device types), draw one in the same style.
- Keep paths rather than an icon font, which keeps all three platforms identical.
- Add the license notice.

### 6. Motion (S)

- Flyout: short slide and fade from the taskbar edge.
- Settings: page transition on navigation.
- Standard durations (about 83, 167 and 250 ms) as tokens.
- Honour the system "reduce animations" setting.

*Check:* smoothness under software rendering. Drop any animation that stutters.

### 7. Accessibility and keyboard (M)

- Accessible names on all icon-only buttons, tiles and color swatches.
- Make camera tiles and group quadrants focusable buttons.
- Esc closes the flyout; Tab and arrow keys move through tiles; visible focus rectangle.
- Keyboard alternative for moving and resizing tiles in the layout editor.

*Done when:* the flyout and Settings can be used with the keyboard alone, and Narrator reads every
control sensibly.

## Order

1 → 2 → 3 → 4 → 5 → 6 → 7. Phases 1 and 2 come first because the others build on them. Add
accessible names while touching each screen in 3 and 4, leaving phase 7 for navigation and the editor.

## Checking each phase

- Build and run; compare screenshots of every window before and after.
- Light and dark theme, custom accent, 100% and 150% scaling.
- All five languages.
- Memory use idle and with the flyout open, against a baseline taken before phase 1.
- Existing tests in `tests/HaDesktop.Core.Tests` (they do not cover the UI).

## Results

| Phase | State | Notes |
|---|---|---|
| 1. Tokens and styles | Done | `Styles/Tokens.axaml`, `Styles/Controls.axaml`. Remaining inline radii come from the tile shape setting |
| 2. Color and theming | Done | Content colors (weather gradients, gauge thresholds, swatches, camera captions, tray icon gray) stay fixed |
| 3. Settings window | Done | `FANavigationView`, one control per page in `Settings/`. App update status is a plain row rather than an `FAInfoBar`, which looked boxed-in inside its card |
| 4. Flyout and tiles | Done | Shared `tileButton` and `tileSurface` styles; acrylic tint left as tested |
| 5. Icons | Done | Fluent UI System Icons only; devices Fluent doesn't draw have our own icons in the same style |
| 6. Motion | Done | `Motion.cs`; follows the Windows "Animation effects" setting |
| 7. Accessibility and keyboard | Done, not screen-reader tested | Esc, arrows in the flyout, keyboard move/resize/remove in the layout editor |

Checked on Windows 11 with in-app renders using solid surfaces: flyout, Settings, entity picker and
popups in dark and light; sample tiles and widgets with a custom accent and FluentAvalonia's
high-contrast theme; German, Russian, French, English and Polish; a narrow Settings window; arrow
keys, Esc, and keyboard move and resize in the layout editor.

Not checked:

- Narrator or any other screen reader.
- A real Windows high-contrast theme, 100% scaling, Windows 10, macOS and Linux.
- Animation smoothness, by eye.
- Acrylic appearance and memory use since these changes (the figures above predate them).

Known limit: long captions still trim in 88x76 tiles; the full text is in the tooltip.

### Follow-up: Settings after Windows 11 / PowerToys

Done after comparing with PowerToys: own title bar with a settings search, Mica behind the whole
window, outline icons on every card, section headings in place of grouped expanders, a centered
column up to 1000px, "On/Off" beside switches, and About pinned to the bottom of the pane. Custom
title bar and Mica are Windows only.

## Out of scope

New features, changes to `HaDesktop.Core`, and a move to another UI framework.
