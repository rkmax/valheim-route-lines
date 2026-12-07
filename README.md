# RouteLines

Valheim mod that draws route lines on your map: the large map and the minimap. A route is a named list of points, drawn as a line through them in order, so another mod or tool can show you a sea or land route to follow instead of a single pin.

It adds nothing by itself. Routes come from other mods through its API, for example the `draw_route` tool of [ValheimMCP](https://github.com/rkmax/valheim-mcp).

## Install

You need [BepInExPack Valheim](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/). Only your game needs it, nothing to install on the server.

Download `RouteLines-<version>.zip` from [Releases](../../releases), then:

- **r2modman / Thunderstore Mod Manager:** Settings > Import local mod, pick the zip.
- **Manual:** copy `plugins/RouteLines.dll` from the zip into `BepInEx/plugins` of your Valheim folder.

## What it does

- Each route is a line with a dark border, so it reads over sea, terrain and unexplored fog. It keeps the same width at every zoom.
- Lines follow the map when you pan and zoom, and the minimap as you move. They are drawn under pins.
- Several routes can be on the map at once. Drawing a route with a name that is already there replaces it.
- A route can have a colour; without one it gets the next of six fixed colours. A route with a label shows it at its first point on the large map.
- When you walk near a route, the part you already travelled is drawn dimmer, and the metres left to its end show under the minimap (`Route to Plains: 1240 m left`). With several routes it shows the one you are closest to.
- Routes are not pins: they are not saved with your character and the map's pin tools don't see them. They stay until cleared or until you leave the world.

## Configuration

File: `BepInEx/config/rkmax.routelines.cfg`. Default value in parentheses.

- `WidthLarge` (5): line width on the large map, in UI pixels.
- `WidthSmall` (3): line width on the minimap, in UI pixels.
- `Outline` (1.5): dark border on each side of a line, in UI pixels. 0 turns it off.
- `ShowProgress` (true): dim the travelled part and show the metres left.
- `MaxDistance` (60): progress counts only while you are this close to the route line, in meters.

## API

`RouteLines.RouteApi` only uses .NET types, so a mod can call it by reflection and still load when RouteLines is not installed. Find it through `BepInEx.Bootstrap.Chainloader.PluginInfos["rkmax.routelines"]`. Call it on the main thread.

- `string Draw(string name, float[] xz, string color, string label)`: adds or replaces a route. `xz` is `x0, z0, x1, z1, ...` in world coordinates, from 2 to 4000 points. `color` is an HTML colour (`#ff8800`, `#ff880080`, `red`) or null. `label` is null for none. Returns null when drawn, else why not (`not_in_game` when no world is loaded).
- `bool Clear(string name)`: removes a route, false when there is none with that name.
- `string[] ClearAll()`: removes every route and returns their names.
- `List<Dictionary<string, object>> List()`: the routes in drawing order, with `name`, `color` (`#RRGGBBAA`), `label`, `points`, `length` (meters), `startX`, `startZ`, `endX`, `endZ`.

## Limits

- A route with thousands of points on screen at once can hit Unity's mesh size limit; the segments past it are not drawn and the log says so.
- Routes are lost when you leave the world or the game closes.

## Development

Build and copy the DLL to your game (close the game first):

```sh
dotnet build src/RouteLines -c Release -p:Deploy=true
```

It copies `RouteLines.dll` to `BepInEx/plugins` of the default Steam install, pass `-p:ValheimDir=...` for other path.

Unit tests for the line math: `dotnet test tests/RouteLines.Tests`.

### Release

Releases are built local because the build needs Valheim's assemblies. The version is `Version` in `src/RouteLines/Plugin.cs`. Bump it, add a `CHANGELOG.md` entry, then:

```sh
./scripts/package.sh                      # -> dist/RouteLines-<version>.zip
gh release create v<version> dist/RouteLines-<version>.zip --generate-notes
```

`scripts/build_icon.py` draws `package/thunderstore/icon.png`.

## Credits

Original mod. Written from scratch against Valheim's own code; not based on or inspired by another mod.

## License

[MIT](LICENSE)
