# The Pale - Systems Completed

Documentation for completed game systems in The Pale.

---

## 1. Villager Wandering System

### Overview
Villagers autonomously wander around the terrain using Unity's NavMesh navigation system. They walk to random points, pause with idle animations, then pick a new destination.

### Components Required

On the villager GameObject:
- **NavMeshAgent** - Handles pathfinding
- **Animator** - Plays walk/idle animations
- **VillagerWander** (script) - Controls behavior logic

### Script: VillagerWander.cs

**Location:** `Assets/Scripts/VillagerWander.cs`

**Inspector Settings:**
| Parameter | Default | Description |
|-----------|---------|-------------|
| Wander Radius | 10 | How far (units) from current position to pick new destinations |
| Min Wait Time | 2 | Minimum seconds to idle before walking again |
| Max Wait Time | 6 | Maximum seconds to idle before walking again |
| Walk Speed | 1.5 | Movement speed (also sets NavMeshAgent.speed) |
| Animator | (auto) | Reference to Animator component |

**How It Works:**

```
START
  │
  ▼
┌─────────────────────┐
│ Snap to NavMesh     │  ← Finds nearest walkable surface
│ Start Idle Timer    │
└─────────────────────┘
  │
  ▼
┌─────────────────────┐
│ IDLE STATE          │◄─────────────────────┐
│ - Play idle anim    │                      │
│ - Count down timer  │                      │
└─────────────────────┘                      │
  │                                          │
  │ Timer reaches 0                          │
  ▼                                          │
┌─────────────────────┐                      │
│ Pick Random Point   │                      │
│ within wanderRadius │                      │
└─────────────────────┘                      │
  │                                          │
  │ Valid NavMesh point found                │
  ▼                                          │
┌─────────────────────┐                      │
│ WALKING STATE       │                      │
│ - Set destination   │                      │
│ - Play walk anim    │                      │
└─────────────────────┘                      │
  │                                          │
  │ Reached destination                      │
  └──────────────────────────────────────────┘
```

**Key Functions:**

```csharp
// Snaps villager to nearest NavMesh point (searches 500 units)
void SnapToNavMesh()

// Returns random walkable point within wanderRadius
Vector3 GetRandomNavMeshPoint()

// Randomly selects idle animation variant (0-2)
void SetRandomIdleAnimation()
```

---

## 2. Animation System

### Animator Controller: VillagerController

**Location:** `Assets/Characters/DunmerVillager/VillagerController.controller`

**States:**
| State | Animation | Description |
|-------|-----------|-------------|
| Idle | Breathing Idle | Default state, plays breathing animation |
| Walk | Walking | Plays when moving to destination |

**Parameters:**
| Parameter | Type | Usage |
|-----------|------|-------|
| IsWalking | Bool | `true` = Walk state, `false` = Idle state |
| IdleType | Int | Selects idle variant (0=Breathing, 1=Happy, 2=Ready) |

**Transitions:**
- **Idle → Walk:** When `IsWalking` becomes `true`
- **Walk → Idle:** When `IsWalking` becomes `false`
- Transition duration: 0.25 seconds (smooth blend)

### Available Animations

**Location:** `Assets/Characters/DunmerVillager/Animations/`

| Animation | Type | Use Case |
|-----------|------|----------|
| Breathing Idle.fbx | Idle | Default standing |
| Happy Idle.fbx | Idle | Positive interaction |
| Ready Idle.fbx | Idle | Alert/aware |
| Walking.fbx | Locomotion | Normal movement |
| Walking Backwards.fbx | Locomotion | Retreating |
| Start Walking.fbx | Transition | Walk startup |
| Talking.fbx | Social | Conversation |
| Arm Gesture.fbx | Social | Gesturing |
| Boxing.fbx | Combat | Fighting |
| Zombie Reaction Hit.fbx | Combat | Taking damage |

---

## 3. NavMesh Setup

### Terrain NavMesh

The terrain has a **NavMeshSurface** component that bakes walkable areas.

**Location:** On the `Terrain` GameObject

**Settings:**
- Agent Type: Humanoid
- Collect Objects: All
- Include Layers: Default
- Use Geometry: Render Meshes

### Baking NavMesh

1. Select `Terrain` in Hierarchy
2. In Inspector, find `NavMeshSurface` component
3. Click **Bake** button
4. Wait for bake to complete (progress in bottom right)

**Or via menu:**
- Window > AI > Navigation
- Click "Bake" tab
- Click "Bake" button

### NavMeshAgent Settings (on Villager)

| Setting | Value | Purpose |
|---------|-------|---------|
| Speed | 1.125 | Walk speed |
| Angular Speed | 120 | Turn speed (degrees/sec) |
| Acceleration | 8 | How fast to reach max speed |
| Stopping Distance | 0.5 | How close to target before stopping |
| Radius | 0.5 | Agent collision radius |
| Height | 2.0 | Agent height for clearance |

---

## 4. Adding a New Villager

### Quick Setup

1. **Duplicate existing villager:**
   - Select `DunmerVillager` in Hierarchy
   - Ctrl+D to duplicate
   - Rename (e.g., "DunmerVillager_02")

2. **Reposition:**
   - Move to new location on terrain
   - The `SnapToNavMesh()` function will auto-correct Y position on Start

3. **Adjust parameters (optional):**
   - Change `wanderRadius` for different patrol areas
   - Adjust wait times for different behavior

### From Scratch

1. **Import model:**
   - Drag FBX into `Assets/Characters/`
   - Configure rig as Humanoid in Import Settings

2. **Add to scene:**
   - Drag model into Hierarchy

3. **Add components:**
   ```
   - NavMeshAgent
   - CapsuleCollider (center: 0,0.9,0 | height: 1.8 | radius: 0.3)
   - Animator (controller: VillagerController)
   - VillagerWander (script)
   ```

4. **Assign material:**
   - Drag `DunmerSkin` material onto model

5. **Configure VillagerWander:**
   - Set desired wander radius
   - Assign Animator reference

---

## 5. Troubleshooting

### Villager Not Moving

1. **Check NavMesh exists:**
   - Window > AI > Navigation > Show NavMesh
   - Blue overlay should cover walkable terrain

2. **Check agent is on NavMesh:**
   - Select villager, check `NavMeshAgent.isOnNavMesh` in debugger
   - If false, move villager closer to terrain or rebake NavMesh

3. **Check console for errors:**
   - "SetDestination" errors = NavMesh issue
   - "Could not find NavMesh" = Position too far from baked area

### Animation Not Playing

1. **Check Animator is assigned** in VillagerWander component

2. **Check Animation Clips are imported:**
   - Select FBX in Project
   - Animation tab should show clips

3. **Check Animator Controller states** reference correct clips

### Villager Falls Through Terrain

1. **Ensure collider is set up** (CapsuleCollider)

2. **Check terrain has collider** (TerrainCollider - auto-added)

3. **NavMeshAgent may override position** - this is normal if `updatePosition = true`

---

## 6. Future Enhancements

- [ ] Villager schedules (day/night routines)
- [ ] Social interactions between villagers
- [ ] Player interaction (dialogue system)
- [ ] Flee behavior when enemies nearby
- [ ] Work animations at specific locations

---

## 7. Player controller & stamina

**Script:** `Assets/Scripts/Player/PlayerController.cs`  
**Requirements:** `CharacterController`, **New Input System** (`Keyboard` / `Mouse`).

| Behavior | Notes |
|----------|--------|
| Move | WASD, world-relative to facing |
| Look | Mouse delta, pitch on child camera |
| Sprint | Hold Shift while moving forward; drains stamina |
| Jump | Space; stamina cost |
| Stamina | `stamina` property + `OnStaminaChanged`; slower regen when `SetInCombat(true)` |
| UI lock | `canLook = false` when menus need mouse; combat also checks `Cursor.lockState` |

**Other systems:** expose `MoveInput` (normalized x/y) for directional combat.

---

## 8. Combat (Input System + directional melee v1)

**Scripts:** `Assets/Scripts/Combat/CombatController.cs`, `WeaponData.cs`, `CombatTypes.cs`  
**Requires:** `PlayerController`, `HealthSystem` on same GameObject; child `Camera` for future use.

| Input | Action |
|-------|--------|
| Mouse left (press) | Attack |
| Mouse right (hold) | Block (stamina drain from weapon) |

**GDD §3.2 slice:** While **forward** movement input is held (`MoveInput.y` ≥ threshold, default **0.35**), primary attack is **Thrust** (narrower cone, longer reach, `thrustDamageMultiplier`). Otherwise **Overhead** (wider arc, `overheadDamageMultiplier`). Tunables on each `WeaponData` asset.

**Legacy input:** Removed — do not use `Input.GetMouseButton` for this controller.

**Player arms:** `PlayerArms.cs` also uses the New Input System + cursor lock for punch animation. If both **CombatController** and **PlayerArms** are active on the player, the same click can trigger **weapon swing + punch** — disable punch on arms or remove overlapping damage for weapon gameplay.

---

## 9. Island terrain generator

**Script:** `Assets/Scripts/World/PaleIslandGenerator.cs` (on **Terrain**)

- **Context menu:** Generate Island, Randomize (new seed + generate).
- Outputs a large island heightmap (rivers, lakes, peaks); constants `WORLD_SIZE` / resolution live in script.
- **End of generate:** calls `BakeNavMesh()` — adds/uses `NavMeshSurface`, **PhysicsColliders** collection mode (aligned with village building colliders).

**Workflow:** See `docs/WORLD_WORKFLOW.md` (locked scene vs regen pipeline).

---

## 9.1 Village spawner slope handling (hillsides)

**Files:** `Assets/Scripts/VillageSpawner/Core/VillageSpawner.cs`, `.../Data/VillageTemplate.cs`

Goal: keep most buildings **upright** even when the village lands on a hillside.

- **Default behavior (upright buildings)**: for buildings with `BuildingDefinition.alignToTerrain = false`, the spawner rejects steep ground and can “slide” the candidate to a nearby flatter patch.
- **Template tuning** (on `VillageTemplate`):
  - `maxSlopeAngleDegrees` (default **12**): maximum slope allowed for upright placement.
  - `flatSpotSearchRadius` (default **18**): search radius for a flatter nearby spot (0 disables).
- **When to allow tilting**: set `alignToTerrain = true` on definitions that can follow slopes (small props, fences, etc.).

---

## 10. Colony player orders (pre–§3.6 management)

**Goal:** Resource gates + APIs before full colony UI.

| Script | Role |
|--------|------|
| `Assets/Scripts/VillageSimulation/Colony/ColonyResourceWallet.cs` | Stockpile: wood / stone / food; `TrySpend`, `CanAfford`, `Add*` |
| `Assets/Scripts/VillageSimulation/Colony/ColonyPlayerOrders.cs` | `TryOrderBuild(BuildingDefinition, position, out built)`; `TryAssignWorkplace(NPCIdentity, Location)` |
| `BuildingDefinition` | **Colony — build costs** fields: `buildCostWood`, `buildCostStone`, `buildCostFood` |
| `VillageSpawner` | `SpawnSingleBuildingAt(definition, worldPosition)` — full Location setup + `RefreshEntityLists` + NavMesh rebake |
| `NPCIdentity` | `AssignWorkplace(Location)` — sets job site, `Schedule.hasJob = true`, publishes `NPCWorkplaceReassignedEvent` |

**Setup:** Add `ColonyResourceWallet` + `ColonyPlayerOrders` to a manager object; assign **Wallet**, **Village Spawner** (same one used for villages). Give building assets non-zero costs to test.

**Events:** `ColonyStructurePlacedEvent`, `NPCWorkplaceReassignedEvent` on `EventBus`.

---

*Last updated: April 1, 2026*
