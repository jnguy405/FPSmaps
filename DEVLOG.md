# Devlog

A dated history of FPSmaps, built from the commit log. Newest entries are at the bottom.

## Mon 11/02: Project setup and Phase 1

- Created the Unity 6 project (URP, Input System) and fixed up the folder layout
- First-person controller: walk, sprint, jump and mouse look, using the Input System only
- Hand-built test room (doorway, crates, stairs, ramp) to tune the controller against
- BSP generator: recursive splits, one room per partition, corridors joining sibling partitions
- Layout drawn in 2D in the Scene view and as an in-game minimap
- Seeded generation with `System.Random`, so a seed always gives the same layout
- Editor menu **FPSmaps → Build Test Scene** to set up the room, player and map in one click

## Tue 11/10: Phase 1.5, 2D to 3D

- `MapMeshBuilder`: the 2D cell grid becomes 3D floor and wall meshes with UVs and collision
- The seed used in Play mode is carried back into the scene afterwards, so a map you like stays
- Went back over the earlier code and annotated it with comments
- First README, covering controls, phases and project layout

## Mon 11/10 - 11/16: Constraint solver and in-game panel

- `MapConstraintSolver`: gives rooms attack/defense roles (attacker spawn, defender spawn, mid, sites A/B/C)
  - spawns on the middle of opposite edges, mid over the map center, sites on opposite sides
  - grows rooms to fit their role, adds site entrances, checks every rule and writes a report
  - retries derived seeds until a map passes, keeping the closest attempt otherwise
- `MapUI`: Tab panel with a seed field (numbers or words), Generate and Random buttons, layout and constraint sliders, and the report
- Refactored the generator and map functions into smaller pieces

## Wed 11/18: Refactor and polish

- Cleaned up the solver's loose values into structs and tidier helpers
- `MapStyle`: one shared palette and set of GUI styles for the minimap, panel and HUD
- Role-tinted floors and darker wall tops, so the layout reads at a glance
- Designer view (**V**): overhead orbit camera over the whole map, with an adjustable wall height
- HUD crosshair and a label for the area the player is standing in

## Thu 11/19: Playability rules and cleanup

- Split the solver into `Assets/Scripts/Constraints/` as one partial class across core, spawn, mid and site files
- Made every rule a fixed constant (`SpawnRules`, `MidRules`, `SiteRules`); only on/off, site count and max attempts are settings
- **Spawns:** fixed 12×6 size, hallways only out the side walls (front ones rerouted), and each attacker side exit leads to a lobby with one hallway to its site and one to mid
- **Mid:** fills its partition and stays the biggest room, with a route in from each team's own half that never goes through a site; attackers reach it within 2 rooms
- **Sites:** picked by position (just past the middle, 0.58 across the map) instead of early walk distances, which had been pushing them onto the defender spawn
- Walk balance and distance targets became report notes instead of failures, so far more maps pass: 200 out of 200 test seeds, up from about 30 of 200 before
- **Hallways:** connect door to door on facing walls, spaced so two never run side by side; no dead-end or cut-off rooms
- Failure messages hidden from the panel, inspector and minimap (the solver still uses them to choose between attempts)
- Removed the hand-built test room, since the player now spawns straight into the map
- Trimmed the constraint code without changing its output (checked against 350 saved results)
- After the commit: added `CONSTRAINTS.md` (every rule, its value and how to change it) and this devlog

## Sun 11/22: UI polish

- Rethemed the panel, HUD and minimap in a dark blue-black palette with a bright blue accent (pastel blue was tried first, then dropped)
- Sharper details: rounded controls with a 3px radius and 1px outlines, drawn in code and 9-sliced so they scale cleanly
- Custom styles for the seed field, toggles and sliders, so no default Unity skin shows through
- Outlined text for the HUD hint and area name, and a crosshair with a dark rim, so both read against any wall
- New role colors on the minimap: orange attackers, blue defenders, purple mid, green sites
- The report shows only the summary and notes

## Tue 11/24: Wall textures and noise

- `Assets/Scripts/Textures/`: `Noise` (tileable value noise, fbm and Worley cells) and `SurfaceTextures`, which draws textures in code so no image files are needed
- Chalky sandstone walls in a desert tactical shooter style: swirled plaster, powdery chalk patches, flaked spots showing darker stone, hairline cracks and faint stone courses
- 8 wall variants, each with its own tone, amount of wear and chalk, and stone courses shown or not, so maps look different from seed to seed
- Surface modes on the map: **Assigned** (the plain grey materials), **Fixed** (a chosen texture) and **RandomFromSeed** (picked from the seed)
- Extra floor and wall materials can be passed in and join the random pick
- **Surfaces** button in the panel's VIEW section cycles the modes without a new layout
- Floors stay plain for now, because the sandstone tiles read as wood planks from floor level

## Mon 11/30: Floor textures and footsteps

- Plain gravel and sand floor textures drawn from the same noise, 4 tones each, picked from the seed
- Surface modes reworked to **Greybox**, **AllTextures**, **WallTextures** and **FloorTextures**; Assigned and Fixed were removed, and so was the separate ceiling material
- Footsteps with one clip slot per floor (greybox, gravel, sand, and each extra floor material), a random clip and slight pitch change per step, and a step on landing
- Steps follow real distance walked (every 2 units, 2.6 when sprinting), so walking into a wall stays silent
- Add randomized, parameterized boxes for LOS appeal throughout map

## Next

- WebGL build for itch.io
