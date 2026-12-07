# RouteLines

Draws routes as lines on the big map and the minimap, so you can follow a sea or land route instead of guessing between pins.

On its own it draws nothing: another mod sends it the routes, for example the `draw_route` tool of [ValheimMCP](https://github.com/rkmax/valheim-mcp).

## What it does

- Each route is a line with a dark border, so it reads over sea, terrain and unexplored fog. It keeps the same width at every zoom.
- Lines follow the map when you pan and zoom, and the minimap as you move. They are drawn under pins.
- Several routes can be on the map at once. Drawing a route with a name that is already there replaces it.
- A route can have a colour; without one it gets the next of six fixed colours. A route with a label shows it at its first point on the large map.
- When you walk near a route, the part you already travelled is drawn dimmer, and the metres left to its end show under the minimap (`Route to Plains: 1240 m left`; in Spanish: `Route to Plains: faltan 1240 m`). With several routes it shows the one you are closest to.
- Routes are not pins and are not saved. They stay until cleared or until you leave the world.

## Install

Only you need it, nothing on the server. Needs [BepInExPack Valheim](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/).

Download `RouteLines-<version>.zip` from [Releases](../../releases), then:

- **r2modman / Thunderstore Mod Manager:** Settings > Import local mod, pick the zip.
- **Manual:** copy `plugins/RouteLines.dll` from the zip into `BepInEx/plugins` of your Valheim folder.

## Configuration

File: `BepInEx/config/rkmax.routelines.cfg`. Default value in parentheses.

- `WidthLarge` (5): line width on the large map, in UI pixels.
- `WidthSmall` (3): line width on the minimap, in UI pixels.
- `Outline` (1.5): dark border on each side of a line, in UI pixels. 0 turns it off.
- `ShowProgress` (true): dim the travelled part and show the metres left.
- `MaxDistance` (60): progress counts only while you are this close to the route line, in meters.

## For mod authors

`RouteLines.RouteApi` only uses .NET types, so a mod can call it by reflection and still load when RouteLines is not installed. Find it through `BepInEx.Bootstrap.Chainloader.PluginInfos["rkmax.routelines"]`. Call it on the main thread.

- `string Draw(string name, float[] xz, string color, string label)`: adds or replaces a route. `xz` is `x0, z0, x1, z1, ...` in world coordinates, from 2 to 4000 points. `color` is an HTML colour (`#ff8800`, `#ff880080`, `red`) or null. `label` is null for none. Returns null when drawn, else why not (`not_in_game` when no world is loaded).
- `bool Clear(string name)`: removes a route, false when there is none with that name.
- `string[] ClearAll()`: removes every route and returns their names.
- `List<Dictionary<string, object>> List()`: the routes in drawing order, with `name`, `color` (`#RRGGBBAA`), `label`, `points`, `length` (meters), `startX`, `startZ`, `endX`, `endZ`.

A route with thousands of points on screen at once can hit Unity's mesh size limit; the rest is not drawn and the log says so.

## Build

```sh
dotnet build src/RouteLines -c Release -p:Deploy=true   # close the game first
dotnet test tests/RouteLines.Tests
./scripts/package.sh                                     # release zip in dist/
```

Valheim installed somewhere else: add `-p:ValheimDir=<path to Valheim>`. `scripts/package.sh` needs bash (Linux, macOS or WSL).

## More mods

Part of [NO fun mods](https://rkmax.github.io/valheim-no-fun-mods/), the index of my Valheim mods: each one removes something the game makes you suffer.

## Credits

Original mod: made from scratch, not based on or inspired by any other mod.

## License

[MIT](LICENSE)
