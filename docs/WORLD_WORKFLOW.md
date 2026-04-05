# World workflow: terrain, NavMesh, scenes

Pick **one** primary workflow per milestone so combat, AI, and village iteration stay stable.

## Option A — Locked systems scene (recommended for gameplay milestones)

Use a **hand-authored** level (e.g. `Assets/ThePaleLevelv5.unity`) as the main testbed.

- Terrain heightmap is **saved in the scene** / TerrainData asset; you do **not** run `PaleIslandGenerator.GenerateIsland()` every load.
- **NavMesh** is baked once (or after manual terrain edits) via the Terrain’s `NavMeshSurface` or **Window → AI → Navigation → Bake**.
- **Village:** use `VillageSpawner` in-editor **Spawn Village** when the layout is ready; rebake NavMesh after spawns if needed.

**When to use:** Player combat, NPC AI, UI, colony orders, quests — anything that needs consistent layout.

## Option B — Regenerate island + bake (procedural milestone)

`PaleIslandGenerator` on the Terrain:

- **Context menu → Generate Island** (or `Randomize`) rebuilds heightmaps and calls `BakeNavMesh()` at the end of generation.
- Uses `NavMeshSurface` with **Physics Colliders** so building walls cut the mesh while door gaps stay walkable (same idea as post-village rebake in `VillageSpawner`).

**Caveats:**

- Any **hand-placed** props must be re-validated after regen.
- **VillageSpawner** should run **after** terrain is stable, then allow its **RebakeNavMesh** path (terrain `PaleIslandGenerator` on active terrain).
- Player/enemy **spawn points** should be computed from terrain (height sample) or placed in a child object you reposition after regen.

**When to use:** Seeded worlds, biome iteration, technical demos — not mixed blindly with fragile scene work.

## Summary

| Goal | Workflow |
|------|----------|
| Ship gameplay systems | **Option A** — lock `ThePaleLevelv5` (or chosen main scene) in version control. |
| Iterate procedural island | **Option B** — regen explicitly, then bake, then respawn village. |

Do **not** leave “sometimes regen on play, sometimes not” without a defined path; that breaks NavMesh and spawn assumptions.
