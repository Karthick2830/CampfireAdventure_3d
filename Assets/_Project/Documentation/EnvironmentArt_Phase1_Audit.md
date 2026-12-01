# Environment Art Replacement – Phase 1 Asset Audit

Scene audited: `Assets/_Project/Scenes/Greybox/CampfireWorld_Greybox.unity` (Unity 6000.3.10f1, URP 17.3).
Nothing in the scene or the imported packs was modified. A contact sheet of candidates is in `Screenshots/AssetAudit/candidates_sheet.png`.

## 1. Grey-box objects in the scene (6,056 transforms, 5,797 mesh renderers)

| Placeholder | Count | Notes |
|---|---|---|
| Trees (Trunk + Canopy + CanopyTop, 3 prims each) | 1,616 trees | by far the biggest cost; ~8 draw objects per tree group removed when replaced |
| Bushes (squashed spheres) | 182 + 12 | 1.8–3.3 m wide |
| Rocks (spheres/cubes) | 247 + 66 bank + 8 | 1–3 m |
| Edge / interior hills (big spheres, + 3 skirt layers) | ~55 | **terrain-shaped; keep** |
| Path segments + joints | 380 + 380 | **keep geometry (walkable, draped over hills)** |
| Houses / cabin / garage (Walls/Roof/Door/Window) | ~13 | 7×6×3.8 m typical |
| Fences (post+rail), crates, barrels, benches | ~110 posts, ~25 props | |
| Vehicles | 4 (broken, repaired ×2, +parked) | |
| Bridge, watchtower, railway, shelter, market stalls (5), tent (3), campfire rings, signs, lamp posts, mailbox | 1 each / few | |
| Day markers, labels, waypoints, red barriers, yellow interactables | 20 / 20 / 20 / ~10 / ~12 | **gameplay-relevant; keep GameObjects, swap visuals only** |

Functional objects found: `GreyboxTestPlayer` (+ `GreyboxPlayerTestMover`), `Cam_Iso_Player` (existing `IsometricCameraController`), `Navigation/Waypoints/WP_Day_*`, `PlayerSpawn_Day01`, red `Blocked*` barriers. The Greybox scene has **no NavMesh, no story/gameplay scripts**. The older prototype scene `Gameplay.unity` (camp/lumberyard/quarry gameplay) is separate and untouched.

## 2. Imported packs and verdict

| Pack (path under `Assets/`) | Contents | Shader | Verdict |
|---|---|---|---|
| `OccaSoftware/Low Poly Fantasy Village` | Tree_1–8, Pine Tree_1–5, Rock_1–4, House_1–3, Bridge, Fence, Lantern, Bench, Crate, Boat, Flower_1–5, Flower Pot, Path/Path Piece_1–16, Cliff_1–8, Mountain_1–4 (`Prefabs/`) | URP/Lit | **Best primary set**: smooth stylized low-poly, 48–3,000 tris. See risk R2 (looks white). Skip `Village.prefab`/`Showcase.prefab` (478k tris) |
| `SimpleNaturePack` | Tree_01–05, Bush_01–03, Rock_01–05, Stump_01–02, Grass_01–02, Flowers_01–02, Mushroom_01–02, Branch_01, Ground_01–03 (`Prefabs/`) | URP/Unlit, LODs on 15 | Cozy flat look, very cheap (28–980 tris). Already used by earlier phases. Unlit → no shadows, mixes poorly with Lit |
| `BrokenVector/LowPolyTreePack` | Tree Type0–7 (38 prefabs, 165–3,500 tris) | URP/Unlit | Small stylized trees/shrubs; no colliders |
| `BrokenVector/LowPolyCliffPack` | Clifftile / Rocktile / Grasstile | **Standard (pink in URP)** | Only usable after URP material copies |
| `URP GanzSe Free Camping Props` | FCP_Tent, Campfire, CampSign_Type1/2, Lantern, Bench, Barrel, WoodenCrate, Backpack, Wagon, WagonWheel, BundleOfWood, Bedroll, CookingSetup, Stool, Bush, Tree, RockCluster (`Prefabs/`) | URP/Lit, one 128px palette | Right style for camp props; some are heavy (Tent 9.6k, Backpack 6.5k, Bush 4.2k, Tree 19k tris) |
| `Gridness Studios/Lite Farm Pack` | Fence_Middle/End/Gate_A/B, Tillage_1x1–6x1, Plant_Small/Medium/Large, Tomato*, Crate, WaterCan, Flower, Grass, Tree, Dirt, GrassGround (`Prefabs/`) | URP/Lit | Good for farm (Day 11/14) and fences |
| `Awbmecreations/Mobile Optimize-Free Low Poly Cars` | Pick Up_11, N Van_10, Hatchback Car_15, Classic Car_9, others | URP/Lit, 6 mats | Broken vehicle, repaired vehicle, workshop cars (2.5–3.3k tris) |
| `Pandazole_Ultimate_Pack` (733 prefabs) | Tree_01–37 ×(Spring/Fall/Winter), Bush ×15, HardRock ×60, SoftRock ×32, Grass ×41, Flower ×35, Log ×8, TreeTrunk ×56, Mashroom ×25, tiles… (`Pandazole Nature Environment Pack/Prefabs/`) | **Standard (renders pink)** | Largest variety (avg ~530 tris) but unusable until a URP copy of `PandaMat` is made. No buildings |
| Quirky Series, Supercyan, ToonyTinyPeople, Hovl, msVFX | characters / VFX | – | not environment; later phases |

## 3. Recommended replacements (real prefab names)

| Placeholder | Primary | Alternates | Scale note |
|---|---|---|---|
| Trees (forest) | `OccaSoftware/.../Prefabs/Tree_1…Tree_8`, `Pine Tree_1…5` (350–800 tris, 6–10 m tall) | `SimpleNaturePack/Prefabs/Tree_01…05` (5 m, LOD) | greybox trees are ~5–8 m: scale 0.7–1.0 |
| Dense inner forest | `Pine Tree_*` + dark tint | `BrokenVector/.../Tree Type*` | |
| Bushes | `SimpleNaturePack/Prefabs/Bush_01–03` | Pandazole `Bush_*` (after URP copy) | assets are 0.8–1.4 m; greybox bushes 2–3 m → scale ×2–3 |
| Rocks | `Occa Rock_1–4` (48 tris), `SimpleNaturePack Rock_01–05` | `Occa Cliff_1–8` for gate flanks/boulder clusters | |
| Hills / world edge | keep sphere hills (terrain shape) | `Occa Mountain_1–4` for the outer ring | Mountain_1 is 119 m wide |
| Houses (Day 12, 14, 18, 20, residential road) | `Occa House_1/2/3` | – | assets 11–14 m footprint × 13 m tall vs greybox 7×6×3.8 → scale ≈ 0.5 |
| Old cabin (Day 7) | `Occa House_1` scaled ×0.4 + `Gridness Fence` | none dedicated | cabin look unmatched |
| Bridge (Day 3) | `Occa Bridge` (4.2×2.6×12.4) | – | **intact only**, no broken variant (R5) |
| Fences | `Occa Fence` (3.2 m, 48 tris) | `Gridness Fence_Middle/Gate_A` | |
| Lantern / lamp posts | `Occa Lantern` (3.6 m post) | `FCP_Lantern` (0.5 m hand lantern) | |
| Signs | `FCP_CampSign_Type1/2` | – | 1.4 m |
| Tents | `FCP_Tent_Type1` | – | 9.6 m wide → scale ≈ 0.35 |
| Campfire / benches / crates / barrels / backpack / bundle of wood | `FCP_Campfire`, `FCP_Bench`, `FCP_WoodenCrate`, `FCP_Barrel`, `FCP_Backpack`, `FCP_BundleOfWood`; `Occa Bench/Crate` | | Backpack 6.5k tris is high for one prop |
| Broken cart (Day 12) | `FCP_Wagon_Type1` + `FCP_WagonWheel` | | |
| Vehicles | `Awbmecreations Pick Up_11`, `N Van_10`, `Hatchback Car_15` | | |
| Farm field / crops / water can | `Gridness Tillage_6x1`, `Plant_Medium`, `WaterCan`, `Crate` | | |
| Flowers / mushrooms / grass | `Occa Flower_1–5`, `SimpleNaturePack Flowers_*`, `Mushroom_*`, `Grass_*` | | |
| Logs / stumps | `SimpleNaturePack Stump_01–02`, `Branch_01`; Pandazole `Log_*` (after URP copy) | | |
| Riverside dock | `Occa Boat` | | |

## 4. Missing categories
No watchtower, railway track / signal / crossing barrier, market stalls, workshop/garage building, roadside shelter, mailbox, windmill, detailed ground/terrain textures or water shader. These stay as improved primitives (re-coloured with proper materials) or are composed from kit parts (fence/crate/post/roof pieces).

## 5. Technical risks

1. **R1 – Standard shader packs render pink in URP** (Pandazole: all 733 prefabs, BrokenVector Cliff). Confirmed in the preview sheet. Needs URP material copies stored in `_Project`; the source packs must not be converted in place.
2. **R2 – Occa pack looks white.** Its prefabs use `Color.mat` (URP/Lit, no texture, white). Trees carry vertex colours but URP/Lit ignores them; houses have none. Likely needs a small vertex-colour material/shader in `_Project`. Not yet confirmed in the real scene; the first Phase 2 step will test one instance.
3. **R3 – Style mix:** SimpleNature/BrokenVector are Unlit (no lighting), Occa/FCP/Gridness are Lit. Pick one family per category.
4. **R4 – Scale:** Occa houses/trees are 1.5–3× the greybox sizes; every prefab needs a scale factor and door-height check against the 1.8 m capsule.
5. **R5 – Bridge:** greybox bridge is deliberately damaged (3-plank gap). Occa bridge is intact; a fix is needed (keep a damaged greybox section, or make it traversable).
6. **R6 – Performance:** ~1,600 trees × ~450–800 tris ≈ 0.7–1.3 M tris. Only SimpleNature has LODs. Plan: SRP Batcher/GPU instancing check, trim tree count in Phase 4, use cheaper Pine for fillers, one collider per tree trunk only.
7. **R7 – Colliders:** the player-test setup relies on mesh colliders on hills; replacement prefabs bring their own colliders (1 each; BrokenVector trees none). Canopies must not block the player at head height.
8. **R8 – Do not re-run the builder scripts after replacement** (`GreyboxBuilder*.cs`); they regenerate the primitive scene and would undo any replacements.
9. **R9 – Unrelated:** `ProjectSettings/TimeManager.asset` shows a Unity auto-reserialisation of Fixed Timestep (value unchanged, 0.02 s). Not part of this work.

## 6. Proposed Phase 2 approach
A small editor tool swaps primitives for prefab instances: sets position/rotation/scale-jitter from the greybox object, grounds to the terrain, keeps the original GameObject names/parents, keeps gameplay objects and only replaces visual children. First step: test one Occa tree and one house in the real scene to resolve R2, and create URP material copies where needed.
