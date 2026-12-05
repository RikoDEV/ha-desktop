# Using HA Desktop

## The tray flyout

Click the tray icon to open the flyout. It closes when you click elsewhere or press <kbd>Esc</kbd>,
can be resized from its edges, and fits as many columns of tiles as its width allows. Arrow keys
move between tiles. The header opens recent notifications and Settings.

## Tiles

| Entity | Click | Right-click |
| --- | --- | --- |
| Light | Turn on or off | Brightness and colour |
| Humidifier | Turn on or off | Target humidity and mode |
| Switch, fan | Turn on or off | |
| Climate | Next HVAC mode | Target temperature and presets |
| Cover | Open, stop and close buttons | |
| Lawn mower | Start, pause and dock buttons | |
| Camera | Larger view; the tile shows a snapshot | |
| Sensor, binary sensor | Shows the value or state; a numeric sensor can be a gauge | |

## Choosing and arranging

In **Settings → Tiles & Widgets**, **Choose Tiles** picks the entities. In the editor:

- drag a tile to move it, and drag its corner handle to resize it;
- drop one small tile squarely onto another to stack up to four into a 2×2 group, and drag one back
  out to split it off;
- use a tile's pencil button to change its entity, name, icon or colour, or to show a sensor as a gauge.

With the keyboard, arrow keys move a tile, <kbd>Shift</kbd>+arrows resize it, <kbd>Enter</kbd> edits
it and <kbd>Delete</kbd> removes it.

## Widgets

- **Weather** uses a weather entity you already have in Home Assistant, with wind, humidity and a
  forecast.
- **Media player** controls a chosen media player, or whichever is playing.

## Appearance

**Settings → Appearance** sets the tile shape (rounded, square or pill) and transparency effects.
Turning transparency off uses less memory and applies after a restart.

## Notifications

Notifications sent to this computer's `mobile_app` device appear in the system's notification
centre. The last ten are listed in the app until it restarts.
