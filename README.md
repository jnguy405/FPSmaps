# [FPSmaps](https://ilyjenalee.itch.io/fps-maps)

A seeded procedural map generator for first-person tactical shooter levels, built in Unity for CMPM 169. Maps are laid out with binary space partitioning (BSP), given attack/defense roles by a constraint solver (spawns, mid and bomb sites), and built as walkable 3D geometry with noise-generated textures, cover boxes and footstep audio. The same seed always gives the same map.

## Controls

| Key | Action |
| --- | --- |
| WASD | Move |
| Shift | Sprint |
| Space | Jump |
| Mouse | Look (click to lock the cursor, Esc to release) |
| M | Toggle the minimap |
| N | Generate a new map from a random seed |
| R | Regenerate the current seed (the hash should not change) |
| Tab | Open the map generator panel (seed, sliders, surfaces, cover boxes, constraint report) |
| V | Designer view: overhead camera over the whole 3D map (WASD pan, Q/E rotate, scroll zoom, right-drag orbit, F reframe) |

## Phases

### Phase 1: 2D map and base walls (11/02)

- First-person controller tested in a hand-built cube room with a doorway, crates, stairs and a ramp
- BSP split and room placement, drawn in 2D in the Scene view and as an in-game minimap
- Layout hash and a **Verify Determinism** button to prove a seed always gives the same layout

### Phase 1.5: 2D maps rendered to 3D (11/10)

- L-shaped corridors join sibling partitions, and a flood fill checks that every room is reachable
- Floor and wall meshes are generated from the 2D layout, with world-space UVs and mesh colliders
- The 3D map rebuilds live in the editor when settings change, and the player spawns in the first room
- The seed used in Play mode is kept when you exit Play mode, so a map you like is still there next time
- Code annotated throughout with inline comments

### Phase 2: Constraints, in-game panel and polish (11/10 - 11/22)

- Constraint solver gives rooms attack/defense roles: attacker spawn, defender spawn, mid and sites A/B (optionally C)
  - **Spawns:** fixed 12×6 rooms on opposite edges, with side exits; each attacker exit leads to a lobby with a hallway to its site and one to mid
  - **Mid:** the biggest room over the map center, reachable from each team's half without passing through a site
  - **Sites:** placed by position just past the middle, on opposite sides of the map
  - **Hallways:** door to door on facing walls, never side by side, with no dead ends or cut-off rooms
  - Retries derived seeds until a map passes (200 out of 200 test seeds), and writes a report of distances and entrances
- Every rule is a fixed constant, documented in `CONSTRAINTS.md`
- Tab panel with a seed field (numbers or words), Generate and Random buttons, layout sliders and the report
- Designer view, role-tinted floors, darker wall tops, a HUD crosshair and a label for the current area
- Dark blue-black UI theme with rounded, outlined controls drawn in code

### Phase 3: Textures, audio and cover (11/24 - 11/30)

- Textures drawn in code from tileable noise (value noise, fbm and Worley cells), so no image files are needed
  - **Walls:** chalky sandstone plaster with flaked spots, cracks and faint stone courses, in 8 variants
  - **Floors:** plain gravel and sand, 4 tones each
- Surface modes, cycled from the panel: **Greybox**, **AllTextures**, **WallTextures** and **FloorTextures**; textures are picked from the seed, and your own materials can join the pick
- Footsteps with a clip slot per floor (greybox, gravel, sand and any extra floor), a random clip and slight pitch change per step, and a step on landing
- Orange cover boxes scattered through rooms to break up sight lines, with a toggle and settings for boxes per room, width and height
  - Spawns stay empty, and every box keeps a 1-cell walkable gap from walls, doorways and other boxes
  - Box heights follow the wall height slider, and boxes show as dark blocks on the minimap

## Project Layout

| File | Purpose |
| --- | --- |
| `CONSTRAINTS.md` | How the constraint rules are set, checked and changed |
| `DEVLOG.md` | Dated history of the project, commit by commit |
| `Assets/Scripts/Map/baseMap.cs` | Holds the seed and settings, builds the 3D map, picks surfaces and footsteps, draws the minimap and gizmos |
| `Assets/Scripts/Map/BSPGenerator.cs` | BSP split, room placement, corridors, cell grid and reachability check |
| `Assets/Scripts/Map/MapMeshBuilder.cs` | Turns the cell grid into floor, wall, ceiling, wall block and cover box meshes |
| `Assets/Scripts/Map/CoverBoxes.cs` | Cover box settings and placement |
| `Assets/Scripts/Map/MapUI.cs` | In-game generator panel, crosshair and the current-area label |
| `Assets/Scripts/Map/MapStyle.cs` | Shared UI palette, role colors and GUI styles |
| `Assets/Scripts/Constraints/MapConstraints.cs` | Constraint settings, room roles and the solved map plan |
| `Assets/Scripts/Constraints/MapConstraintSolver.cs` | Runs the solve (orientation, repair, entrances, validation) and holds the shared helpers |
| `Assets/Scripts/Constraints/SpawnConstraints.cs` | Spawn rules: fixed size on the edge middle, left and right exits |
| `Assets/Scripts/Constraints/MidConstraints.cs` | Mid rules: biggest room over the center, spawn gaps, a route in from each team |
| `Assets/Scripts/Constraints/SiteConstraints.cs` | Site rules: picking A/B/C by position, walk balance, defender share, entrances |
| `Assets/Scripts/Textures/Noise.cs` | Tileable value noise, fbm and Worley cells |
| `Assets/Scripts/Textures/SurfaceTextures.cs` | Sandstone, gravel and sand textures drawn from noise, and the seeded surface pick |
| `Assets/Scripts/FirstPersonController.cs` | Player movement, mouse look and footsteps |
| `Assets/Scripts/DesignerCamera.cs` | Overhead orbit camera for viewing the whole map |
| `Assets/Editor/FPSmapsEditor.cs` | Inspector buttons, Play mode seed keeper, test scene builder |

## References

### Game References

- [Why is de_dust2's level design so popular? (Game Developer)](https://www.gamedeveloper.com/design/why-is-de_dust2-s-level-design-so-popular-)
- [Dust II (Wikipedia)](https://en.wikipedia.org/wiki/Dust_II)
- [Good FPS Map Design (Critical Points)](https://critpoints.net/2018/02/18/good-fps-map-design/)
- [Roguelike Tutorial, Chapter 25 (Bracket Productions)](https://bfnightly.bracketproductions.com/chapter_25.html)

### Map Generation

- [Basic BSP Dungeon Generation (RogueBasin)](http://www.roguebasin.com/index.php/Basic_BSP_Dungeon_generation)
- [Procedural Content Generation in Games, Shaker, Togelius & Nelson (Ch. 3 covers BSP dungeons)](https://www.pcgbook.com/)
- [Cardamone, Yannakakis, Togelius & Lanzi, "Evolving Interesting Maps for a First Person Shooter" (2011)](https://doi.org/10.1007/978-3-642-20525-5_7)
- [Introduction to Breadth-First Search and Pathfinding (Red Blob Games)](https://www.redblobgames.com/pathfinding/a-star/introduction.html): room distances and reachability
- [Fowler–Noll–Vo hash (FNV-1a)](http://www.isthe.com/chongo/tech/comp/fnv/index.html): layout hash for the determinism check

### Procedural Textures

- [Steven Worley, "A Cellular Texture Basis Function" (SIGGRAPH 1996)](https://doi.org/10.1145/237170.237267): Worley noise
- [Inigo Quilez, fBM](https://iquilezles.org/articles/fbm/): layered noise
- [Inigo Quilez, Domain Warping](https://iquilezles.org/articles/warp/): plaster swirls
- [Inigo Quilez, 2D Distance Functions](https://iquilezles.org/articles/distfunctions2d/): rounded UI boxes
- The Book of Shaders: [Noise](https://thebookofshaders.com/11/) and [Cellular Noise](https://thebookofshaders.com/12/)
- [Chris Wellons, "Prospecting for Hash Functions" (2018)](https://nullprogram.com/blog/2018/07/31/): lowbias32 finalizer used in the noise lattice hash
- [xxHash (Yann Collet)](https://github.com/Cyan4973/xxHash): mixing primes used in the noise lattice hash

### Unity / Tech

- [CharacterController](https://docs.unity3d.com/ScriptReference/CharacterController.html)
- [CharacterController.Move](https://docs.unity3d.com/ScriptReference/CharacterController.Move.html): jump velocity and gravity
- [Brackeys, "First Person Movement in Unity - FPS Controller" (2019)](https://www.youtube.com/watch?v=_QajrabyTJc): ground snap and jump height pattern
- [Mesh](https://docs.unity3d.com/ScriptReference/Mesh.html): generated geometry
- [Texture2D.SetPixels32](https://docs.unity3d.com/ScriptReference/Texture2D.SetPixels32.html)
- [IMGUI](https://docs.unity3d.com/Manual/GUIScriptingGuide.html): HUD and generator panel
- [GUI.matrix](https://docs.unity3d.com/ScriptReference/GUI-matrix.html): UI scaling
- [Cursor.lockState](https://docs.unity3d.com/ScriptReference/Cursor-lockState.html)
- [Input System](https://docs.unity3d.com/Packages/com.unity.inputsystem@latest): Background Behavior setting for the web keyboard fix
- [Unity Web / WebGL Builds](https://docs.unity3d.com/Manual/webgl.html)
- [Pointer Lock API (MDN)](https://developer.mozilla.org/en-US/docs/Web/API/Pointer_Lock_API)
- [Parallel.For (.NET)](https://learn.microsoft.com/en-us/dotnet/api/system.threading.tasks.parallel.for): desktop texture drawing
- [Creating a Billboard Plane](https://docs.unity3d.com/Manual/Example-CreatingaBillboardPlane.html)
- [Mathf.PerlinNoise](https://docs.unity3d.com/ScriptReference/Mathf.PerlinNoise.html)
- [ProBuilder](https://docs.unity3d.com/Packages/com.unity.probuilder@6.1/manual/index.html)

### Assets

- [Footsteps - Essentials (Unity Asset Store)](https://assetstore.unity.com/packages/audio/sound-fx/foley/footsteps-essentials-189879)
- [SkySeries Freebie (Unity Asset Store)](https://assetstore.unity.com/packages/2d/textures-materials/sky/skyseries-freebie-103633)
- [Prototype Textures (Kenney)](https://kenney-assets.itch.io/prototype-textures)

### Related Works

- [arXiv 2605.30570](https://arxiv.org/html/2605.30570v1)
- [ScienceDirect S1875952116300027](https://www.sciencedirect.com/science/article/abs/pii/S1875952116300027)
- [arXiv 2412.07766](https://arxiv.org/html/2412.07766v1)
- [Arena HQ (Timothé Garenaux)](https://timothe-garenaux.com/arena-hq)
- [YouTube video](https://www.youtube.com/watch?v=Qk-eypkfsrg)

### My Related Work

- [CMPM147 Spawn Generator](https://github.com/jnguy405/CMPM147-SpawnGenerator)
- [CMPM147 Room Graph Generator](https://github.com/jnguy405/CMPM147-RoomGraphGenerator)
- [Wave Function Collapse](https://github.com/jnguy405/WaveFunctionCollapse)
- [CMPM146 P5 Mario](https://github.com/jnguy405/CMPM146-P5-Mario)
- [CMPM123 Negamax Chess](https://github.com/jnguy405/CMPM123-NegamaxChess): earlier IMGUI work the HUD and generator panel build on

## Generative AI Use

Claude (Anthropic) assisted with the fixes below. Each spot has a comment above it in the code giving the prompt and a short summary of the response. Conversations.json files are available in the attached zip file.

- **Build fixes**
  - WebGL keyboard softlock after pointer lock: `FirstPersonController.cs`
  - WebGL texture stalls (single-threaded drawing and a frame-budgeted preload): `SurfaceTextures.cs`
  - UI scaling for builds: `MapStyle.cs`
- **Hallway solving**
  - Hallway route scoring (`BestRoute` and `RouteScore`): `BSPGenerator.cs`
  - Constraint solver retries with derived seeds: `MapConstraintSolver.cs`
