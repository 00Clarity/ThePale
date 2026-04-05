## Tonight’s work (2026-04-01) — Building shells vs interior props

### Goal (one sentence)
Make village-spawned buildings **structurally clean shells** while keeping **interior furniture/props** as **separate spawnable assets**, so towns look right now and interactables are easy later.

---

### Why this architecture (the “why”)
- **Gameplay flexibility**: Beds/chests/benches need to become interactable, removable, replaceable, and swappable per building type or upgrade state. That’s painful if they’re baked into the building mesh.
- **Spawner simplicity**: The village spawner should place *shells* reliably (collision, navmesh, terrain snap/terrace). Interior props are a second, optional layer.
- **Perf + iteration**: Iterating prop layouts (or replacing props with real prefabs later) shouldn’t require touching the shell meshes or rebuilding placement logic.

So the intended model split is:
- **Shell FBX**: `Assets/Models/town-prefabs/<building>.fbx`
- **Props FBX**: `Assets/Models/town-props/<building>_props.fbx`

At runtime:
- `VillageSpawner` spawns the **shell** via `BuildingDefinition.prefab`
- then optionally spawns **props** as a child `*_Props` via `BuildingDefinition.interactablesPrefab`

---

### What we observed (the “bug” / confusion)
Seeing objects like `Bed_*`, `Chest_*`, `Table_*` in Unity **does not automatically mean** props are “separate correctly”.

There are two cases:
1. **Incorrect (baked into shell)**: `Bed_*` etc are children directly under the building instance (e.g. `Small Cottage A_1`).
2. **Correct (separate props layer)**: `Bed_*` etc are children under a props child object named like `Small Cottage A_1_Props`.

Your later screenshot confirmed the **correct** case: props are under the `*_Props` child.

---

### What we changed in Blender (the “how”)
We did multiple cleanup passes to aggressively strip remaining interior geometry from the **shell** exports.

#### Pass 1 (works only when props are already separate chunks)
- Join meshes → **Separate by loose parts** → delete “clearly small” pieces → export FBX
- This removes furniture only if it’s already a separate loose object/mesh island.

#### Pass 2 (better: handles “welded” props if materials differ)
- Join meshes → **Separate by MATERIAL** → then **Separate by loose parts**
- Delete small pieces whose bounds-center is inside the main shell bounds (interior classifier)
- Export FBX

#### Pass 3 (fast & robust for your current assets)
Because Unity showed objects explicitly named `Bed_*`, `Chest_*`, etc inside house shells, we ran a **name-token deletion** pass on the **house blends**:
- Delete objects whose names match prop tokens (`bed`, `chair`, `table`, `chest`, `pillow`, …)
- Re-export house FBXs to overwrite the shell imports
- Saved “cleaned blend” backups for reproducibility

Artifacts produced:
- Cleaned blend backups live under:
  - `01.BlenderWork/Buildings/blend/*_shell_clean*.blend`
- Shell FBXs overwritten at:
  - `Assets/Models/town-prefabs/*.fbx`

Notes:
- The name-filter pass was applied to the **houses** (cottages/medium/large). Specialty buildings can be handled similarly if they still contain baked props.

---

### What we changed in Unity (the “how”)

#### 1) Force-reimport command (so Unity always shows newest meshes)
Added an editor command to force reimport all town FBXs:
- **Menu**:
  - `Tools → The Pale → Reimport Town FBX (prefabs + props)`
  - `Tools → The Pale → Reimport Town FBX (prefabs only)`
- **Script**:
  - `Assets/Editor/ReimportTownModels.cs`

Reason: Unity can cache imported model data; a forced reimport ensures spawner respawns use the latest exported meshes.

#### 2) Global “empty shells” debug switch
Added a single spawner-level toggle to temporarily force shells-only (no props layer):
- **Field**: `VillageSpawner.disableAllInteractables`
- **Location**: `Assets/Scripts/VillageSpawner/Core/VillageSpawner.cs`
- **Effect**: short-circuits `SpawnBuildingInteractables(...)` so **no** `*_Props` child is instantiated, regardless of `BuildingDefinition` settings.

This is useful to quickly answer: “Is this furniture baked into the shell FBX, or coming from the props layer?”

---

### How the props layer is wired (important)
The props layer is data-driven via `BuildingDefinition`:
- `BuildingDefinition.spawnInteractables` (bool)
- `BuildingDefinition.interactablesPrefab` (GameObject) — usually `Assets/Models/town-props/<building>_props.fbx`
- `BuildingDefinition.interactablesLocalOffset` (Vector3)
- `BuildingDefinition.interactablesInheritRotation` (bool)

Where it happens:
- `VillageSpawner.SpawnBuilding(...)` calls `SpawnBuildingInteractables(definition, building)`

Naming convention at runtime:
- The spawned props child is renamed to `"<BuildingInstanceName>_Props"` (e.g. `Small Cottage A_1_Props`).

---

### “Freshness” workflow (what to click)
If you export from Blender and want to guarantee Unity uses the newest geometry:
1. Unity menu: `Tools → The Pale → Reimport Town FBX (prefabs + props)`
2. In the `VillageSpawner` inspector: **Clear + Respawn** (or whatever button you use to clear/spawn).

This avoids Unity’s occasional “I’m still showing the old imported mesh” caching behavior.

---

### How to sanity-check a spawn (fast debugging)
After spawning a village, pick one building instance in the Hierarchy and expand it:

- **Correct (shell + separate props)**:
  - Building root contains shell parts (Roof/Walls/Floor/etc)
  - There is a child named `*_Props`
  - Furniture meshes (Bed/Chest/Table/Bench) live under `*_Props`

- **Incorrect (props baked into shell)**:
  - Furniture meshes are directly under the building root (no `*_Props` child), or appear as part of the shell meshes.

If you’re unsure, toggle `VillageSpawner.disableAllInteractables = true` and respawn:
- If furniture disappears → it was props-layer (good).
- If furniture stays → it’s still in the shell FBX and needs another Blender cleanup pass.

---

### Notes for “interactables later” (don’t overcommit to names)
Current state (OK for now):
- Mesh/object names like `Bed_Frame`, `Chest_Lid`, etc are useful for inspection/debugging.

Recommended future step (more robust than names):
- Add **anchor transforms** in the props asset (or convert props FBX into a Unity prefab) with stable identifiers:
  - `Anchor_Bed`, `Anchor_Chest`, `Anchor_Forge`, `Anchor_Lantern`, …
- At runtime, replace anchors with real prefabs (scripts, colliders, interaction prompts, inventories).

Why anchors are better than name-parsing:
- Artists can rename mesh objects without breaking gameplay logic.
- You can change visual mesh composition without changing interaction points.

---

### Files touched (high-signal)
- Blender outputs:
  - `Assets/Models/town-prefabs/*.fbx` (shell exports overwritten)
  - `01.BlenderWork/Buildings/blend/*_shell_clean*.blend` (saved cleaned backups)
- Unity editor tooling:
  - `Assets/Editor/ReimportTownModels.cs`
- Unity spawning:
  - `Assets/Scripts/VillageSpawner/Core/VillageSpawner.cs` (global `disableAllInteractables`)
  - `Assets/Scripts/VillageSpawner/Data/BuildingDefinition.cs` (interactables fields + auto-link)

---

### Open risks / follow-ups
- Some specialty buildings (tavern/blacksmith/etc) may still have baked interior meshes depending on how those blends were structured. If any appear, repeat the “shell cleanup” pass targeted to that building.
- Long-term, prefer converting `*_props.fbx` into Unity prefabs and adding anchor objects/components rather than relying on mesh names.
