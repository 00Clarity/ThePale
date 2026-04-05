## Systems Map — “The Pale” (build as plug-and-play systems)

Living checklist: **64 numbered capabilities** below — that is a *scope map*, not a mandate for 64 heavyweight runtime services. See **Anti-bloat** under the chart.

---

### Architecture at a glance (flowchart)

How pieces **sit in the stack**, how **control/data tends to flow**, and what stays **thin** so the game stays playable while the map stays complete.

```mermaid
flowchart TB
  subgraph Spine["Layer A — Spine (tiny, always-on)"]
    direction TB
    S1["1 Composition root"]
    S2["2 World state + save/load"]
    S3["3 Time"]
    S4["4 Seed + RNG"]
    S40["40 Event bus"]
    S54["54 Physics / layers policy"]
    S55["55 NavMesh policy"]
    S61["61 Save migration"]
  end

  subgraph Loop["Layer B — Playable loop (vertical slices land here)"]
    direction TB
    L5["5 Input → intents"]
    L6["6 Player motor + camera"]
    L7["7 Interaction"]
    L8["8 Health + damage + death"]
    L9["9 Melee combat"]
    L39["39 Ranged combat"]
    L10["10 Inventory + equipment"]
    L11["11 Stats + skills"]
  end

  subgraph World["Layer C — World + content"]
    direction TB
    W20["20 World / terrain generation"]
    W21["21 Settlements / spawners"]
    W52["52 Location registry"]
    W23["23 Loot + items"]
    W22["22 Dungeons + POIs"]
    NPC["14–16 NPC sim + AI + nav"]
  end

  subgraph Power["Layer D — Power systems (data-heavy)"]
    direction TB
    P12["12 Magic"]
    P13["13 Alchemy"]
    P44["44 Smithing"]
    P45["45 Enchanting"]
  end

  subgraph Social["Layer E — Social + objectives"]
    direction TB
    E17["17 Dialogue"]
    E18["18 Factions + rep"]
    E19["19 Economy + trade"]
    E46["46 Quests + journal"]
    E41["41 Stealth"]
    E42["42 Locks / traps / pickpocket"]
    E43["43 Crime / law / bounty"]
  end

  subgraph Meta["Layer F — Meta + colony + legacy"]
    direction TB
    M27["27–28 Colony"]
    M29["29 Bandits"]
    M24["24 Death + resurrection"]
    M47["47 New life / char gen"]
    M25["25 Corpse + recovery"]
    M26["26 Memory + lore facts"]
    M48["48 Map + discovery"]
    M49["49 Environment hazards"]
    M50["50 Chronicle (optional)"]
  end

  subgraph End["Layer G — Endgame"]
    direction TB
    G30["30 God generation"]
    G31["31 Sanctum / quests"]
    G32["32 God fight"]
    G51["51 New Game+"]
  end

  subgraph Surface["Layer H — Presentation (mostly listeners)"]
    direction TB
    H33["33 UI"]
    H34["34 Audio"]
    H35["35 VFX"]
    H36["36 PSX look"]
  end

  subgraph Ship["Layer I — Scale + ship (when needed)"]
    direction TB
    I37["37 Debug / cheats (dev)"]
    I38["38 Content authoring pipeline"]
    I53["53 Streaming / Addressables"]
    I56["56 Settings"]
    I57["57 Tutorial"]
    I58["58 Cinematics (opt)"]
    I59["59 Localization"]
    I60["60 Accessibility"]
    I62["62 CI / build"]
    I63["63 Analytics (opt)"]
    I64["64 Modding (opt)"]
  end

  Spine --> Loop
  Spine --> World
  Loop --> World
  Loop --> Power
  World --> Social
  Power --> Social
  Spine --> Meta
  World --> Meta
  Social --> Meta
  Meta --> End
  Loop --> Surface
  Power --> Surface
  Meta --> Surface
  End --> Surface
  Spine --> Ship
  Surface --> Ship
```

**How to read the arrows**  
- **Spine → everything**: time, persistence, RNG, events, physics/nav rules are *shared services* — keep them **small and stable**.  
- **Loop → World**: the player exists inside a generated world; world systems rarely call player code directly (prefer **events + queries**).  
- **Presentation (H)**: UI/audio/VFX should **subscribe** to spine + gameplay events — not own authoritative rules.  
- **Ship (I)**: add only when a milestone needs it (build size, locales, polish).

---

### Anti-bloat (how this stays playable)

- **The 64 IDs are a checklist**, not 64 microservices. Several IDs can live in **one assembly or one `GameSystems` facade** until a slice needs a split.
- **Default rule**: new work ships as a **vertical slice** through layers B→A (and sometimes C), not as a “finished” Layer I feature.
- **Optional IDs** (50, 58, 63, 64): skip until a milestone explicitly needs them.
- **Fuse before you fracture**: e.g. keep **9 + 39** in one combat module with two pipelines until ranged is real; keep **41–43** behind one “stealth/crime” facade if that matches team size.

---

### Plan assessment — is the whole plan solid?

**Yes, as a roadmap + integration discipline**, with these confirmations:

| Check | Verdict |
|-------|--------|
| Covers full GDD surface (combat, magic, skills, alchemy, colony, bandits, god, death, worldgen) | **Yes** — mapped to IDs + layers. |
| Avoids big-bang integration | **Yes** — spine first, continuous slices, phased table (A–K) later in this doc. |
| Prevents “64 ticking managers” | **Yes** — if you treat IDs as **capabilities** and merge implementations until boundaries hurt. |
| Save/time/events early | **Yes** — Layer A is explicitly first; **61** paired with **2**. |
| Presentation decoupled | **Yes** — Layer H as listeners reduces UI-driven spaghetti. |
| Honest about risk | **Scope risk remains**: the GDD is huge; **phases are order suggestions**, not dates — reorder slices per milestone (e.g. death loop earlier if it’s the hook). |

**Bottom line:** The plan is **solid** for *not losing track* and *not painting yourself into a corner*, provided you **implement in phases** and **collapse IDs into facades** until real pain justifies a split.

---

### Is a systems-first approach good here?
Yes. Your GDD explicitly targets **systemic depth** (exploitable loops, emergent outcomes, persistence across deaths) and a world that evolves under **time passage**. That’s best built as a set of **independent systems with explicit contracts** (events + data), then integrated iteratively.

The key constraint: systems-first only works if we enforce **tight boundaries**:
- **Data contracts**: stable structs/ScriptableObjects for cross-system data.
- **Event bus**: systems talk via events, not direct references.
- **Authoritative state**: each system owns its state; others query/subscribe.

---

## How to build: one system at a time — without a painful “plug-in at the end”

**Goal:** Build **one coherent capability at a time**, each time leaving the game in a **runnable** state.

**Not advisable:** Implement many systems in complete isolation with **zero shared contracts**, then “wire everything” in a final integration pass. That usually forces **wide refactors** (save format, IDs, event names, layer collisions).

**Advisable pattern (industry-standard for systemic games):**

1. **Thin spine first (short, fixed milestone)**  
   Composition root + **event bus** + **time** + **save/load schema stub** + **one boot scene flow** (menu → load or new world → play). Nothing fancy; just real hooks.

2. **Vertical slices**  
   Each new feature ships as: *data contract* + *minimal implementation* + *one playable loop* (e.g. “pick up item → see in inventory → equip → damage uses weapon stats”). That proves integration **while** the system is fresh.

3. **Contract before depth**  
   When you can’t play the slice yet, still land **interfaces + events + save fields** (even with fake/stub behaviour) so parallel work doesn’t diverge.

4. **Integrate continuously**  
   “Plug together at the end” becomes **small, frequent merges**: System A publishes events System B already listens for.

**Summary:** *Modular boundaries*, yes. *Big-bang integration*, no. **One system at a time, each time touching the spine.**

---

## Master index (every numbered system — quick lookup)

Sorted by **ID** so nothing is missed when scoping work.

| ID | System | Depends on (minimum) |
|----|--------|----------------------|
| 1 | Game loop & composition root | — |
| 2 | World state & save/load | 1 |
| 3 | Time | 1, 2 |
| 4 | Seed & RNG streams | 1, 2 |
| 5 | Input → intents | 1 |
| 6 | Player motor & camera | 5 |
| 7 | Interaction | 5, 6 |
| 8 | Health & damage & death trigger | 2 |
| 9 | Combat — melee, block, stamina (GDD §3.2.1) | 5, 6, 8, 11 |
| 10 | Inventory & equipment | 2, 8 |
| 11 | Stats, skills, leveling | 2, 8 |
| 12 | Magic | 5, 8, 11 |
| 13 | Alchemy | 10, 11 |
| 14 | NPC identity, needs, schedule | 2, 3 |
| 15 | NPC navigation | 14, 55 |
| 16 | NPC combat AI | 8, 9, 15 |
| 17 | Dialogue | 14, 18 |
| 18 | Factions & reputation | 2 |
| 19 | Economy & trade | 3, 10, 18 |
| 20 | Terrain & world generation | 4, 55 |
| 21 | Settlement & village spawn | 14, 20, 55 |
| 22 | Dungeons & POIs | 4, 20, 23 |
| 23 | Loot & item generation | 4, 10 |
| 24 | Death & resurrection flow | 2, 3, 8, 47 |
| 25 | Corpse & legacy recovery | 2, 10, 11, 24 |
| 26 | NPC memory & world lore facts | 2, 14, 18 |
| 27 | Colony core (wallet, orders) | 2, 14, 21 |
| 28 | Colony simulation (autopilot tick) | 3, 27 |
| 29 | Bandit camps & raids | 2, 16, 18, 28 |
| 30 | Procedural god generation | 2, 4 |
| 31 | Sanctum discovery & endgame quests | 18, 22, 46 |
| 32 | God encounter & boss fight | 8, 9, 12, 30 |
| 33 | UI | 5, 7, 10, 12 |
| 34 | Audio | 1 |
| 35 | VFX & feedback | 9, 12 |
| 36 | PSX rendering style | 1 |
| 37 | Debug, cheats, dev telemetry | 1 |
| 38 | Content authoring pipeline | 2 |
| 39 | Combat — ranged (GDD §3.2.2) | 5, 6, 8, 10, 11 |
| 40 | Event bus (explicit service; may start inside 1) | 1 |
| 41 | Stealth & detection | 5, 6, 14, 16 |
| 42 | Locks, traps, security, pickpocket | 7, 10, 11, 41 |
| 43 | Crime, law, guards, bounty | 16, 18, 19 |
| 44 | Smithing | 10, 11, 19 |
| 45 | Enchanting | 10, 11, 12 |
| 46 | Quests, objectives, journal | 2, 17, 18 |
| 47 | Life spawn & character generation | 2, 24 |
| 48 | Map, markers, fog, discovery | 2, 20 |
| 49 | Environment & weather hazards (biomes) | 3, 8, 20 |
| 50 | Procedural chronicle / history (optional) | 2, 4, 26 |
| 51 | New Game+ & meta carryover | 2, 32 |
| 52 | Location & settlement registry (runtime index) | 2, 21 |
| 53 | Streaming / addressables | 1, 2 |
| 54 | Physics layers & collision policy | 1 |
| 55 | NavMesh policy & obstacles | 1, 20, 54 |
| 56 | Settings & options | 1, 5, 33 |
| 57 | Tutorial & onboarding | 33, 46 |
| 58 | Cinematics / scripted sequences (optional) | 33 |
| 59 | Localization | 33, 38 |
| 60 | Accessibility | 5, 33 |
| 61 | Save versioning & migration | 2 |
| 62 | Build, CI, versioning | 1 |
| 63 | Analytics & crash reporting (optional) | 1 |
| 64 | Modding / plugin boundary (optional) | 2, 38 |

**Notes**
- **40** is called out so event contracts stay explicit as the project grows (you already have `EventBus` in code; treat it as a long-lived spine).
- **9** vs **39**: same *Combat* domain, split so ranged does not get lost and can ship after melee without blocking the map.
- **52** complements **21**: spawner places content; registry answers “what `Location`s / settlements exist?” for AI, UI, saves.

*Many rows implicitly subscribe to **40** for cross-system reactions.*

---

## Core integration spine (the minimum architecture)

### 1) Game Loop & Composition Root
- **Owns**: scene boot, service wiring, update order, feature toggles.
- **Exports**: “systems registry” / service locator (small), or DI container.
- **Events**: `GameBooted`, `GamePaused`, `GameUnpaused`.

### 2) World State + Save/Load (authoritative persistence)
- **Owns**: `WorldState` snapshot model (seed, time, discovered locations, factions, colonies, corpses, NPC state).
- **Exports**: `Load(slot)`, `Save(slot)`, `ApplyDelta(...)`.
- **Events**: `WorldLoaded`, `WorldSaved`, `WorldAdvancedTime`.
- **Notes**: Everything else must be serializable as *state*, not scene references.

### 3) Time System (world clock)
- **Owns**: in-world time progression + time scaling, day/night, seasons.
- **Exports**: `Now`, `Advance(days/weeks/months)`.
- **Events**: `HourChanged`, `DayChanged`, `SeasonChanged`, `TimeJumped` (death).

### 4) Seed & Procedural Randomness System
- **Owns**: deterministic RNG streams derived from master seed (terrain/npcs/god/loot/etc).
- **Exports**: `RngStream(key)`.
- **Events**: none (pure service).

---

## Player-facing “moment-to-moment” systems

### 5) Input & Control (New Input System)
- **Owns**: mapping input → intents (`Move`, `Look`, `Attack`, `Block`, `Interact`, `Sprint`, etc.).
- **Exports**: intent stream, rebinding (later).
- **Notes**: other systems consume intents; they don’t read devices.

### 6) Player Motor / Camera / Body
- **Owns**: movement, collision, camera, headbob, stamina locomotion costs.
- **Exports**: velocity, grounded, move vector, facing, aim ray.
- **Events**: `PlayerMoved`, `PlayerLanded`, `PlayerSprinted`.

### 7) Interaction System
- **Owns**: “what am I looking at?”, use distance, interact prompts, priority.
- **Exports**: `TryInteract()`, `GetBestInteractable(aimRay)`.
- **Events**: `Interacted(target)`.
- **Notes**: later ties into colony orders, loot, dialogue, crafting stations.

### 8) Health / Damage / Death Trigger
- **Owns**: hitpoints, damage application, resistances, death detection.
- **Exports**: `ApplyDamage(DamageEvent)`, `Heal(amount)`.
- **Events**: `Damaged`, `Healed`, `Died(entity)`.

### 9) Combat System (GDD §3.2)
- **Owns**: attack resolution, stamina costs, hit detection, block windows.
- **Exports**: `TryAttack(kind)`, `TryBlock()`.
- **Events**: `AttackStarted`, `AttackResolved`, `BlockResolved`, `Staggered`.
- **Data**: `WeaponData`, `MeleeAttackKind`, attack modifiers.

### 10) Inventory / Equipment
- **Owns**: items, stacks, weight, equipment slots, durability/condition.
- **Exports**: add/remove/equip/unequip APIs.
- **Events**: `ItemAdded`, `ItemRemoved`, `EquipmentChanged`.

### 11) Stats / Skills / Leveling (GDD §3.4)
- **Owns**: skills (learn-by-doing), perks, level-ups, derived attributes.
- **Exports**: `GrantSkillXP(skill, amount, source)`, `GetSkillLevel(skill)`.
- **Events**: `SkillLeveledUp`, `PerkUnlocked`, `LevelUpAvailable`.

### 12) Magic System (GDD §3.3)
- **Owns**: magicka, casting checks, spell execution, effect pipeline.
- **Exports**: `TryCast(spellId)`, `CreateSpell(definition)` (spellmaking later).
- **Events**: `SpellCast`, `SpellFailed`, `EffectApplied`.
- **Data**: spell definitions (ScriptableObject), effect descriptors.

### 13) Alchemy System (GDD §3.5)
- **Owns**: ingredient properties, discovery rules, brewing, recipes known.
- **Exports**: `EatIngredient(id)`, `Brew(ingredients[])`.
- **Events**: `PropertyDiscovered`, `PotionCreated`, `RecipeLearned`.
- **Notes**: “exploitation loops” are a design requirement; keep formulas data-driven.

---

## NPC + simulation systems (the “world runs without you” layer)

### 14) NPC Identity / Needs / Schedule
- **Owns**: name/archetype, hunger/energy/gold needs, daily routine state machine.
- **Exports**: `AssignHome(Location)`, `AssignWorkplace(Location)`.
- **Events**: `NeedStateChanged`, `ScheduleStateChanged`, `WorkplaceReassigned`.

### 15) NPC Movement / Navigation
- **Owns**: pathing, navmesh queries, locomotion, avoidance.
- **Exports**: `GoTo(position|Location)`, `Stop()`.
- **Events**: `DestinationReached`, `PathFailed`.

### 16) NPC AI Combat / Threat
- **Owns**: perception, state machine (idle/alert/pursue/attack/flee/search).
- **Exports**: tuning by archetype.
- **Events**: `PlayerDetected`, `CombatEngaged`, `CombatDisengaged`.

### 17) Dialogue System
- **Owns**: conversation graph, choice UI hooks, condition checks.
- **Exports**: `StartDialogue(npc)`.
- **Events**: `DialogueStarted`, `DialogueEnded`, `ChoiceSelected`.

### 18) Factions & Reputation
- **Owns**: faction relations, player rep, outlaw heat, hostility rules.
- **Exports**: `ModifyRep(faction, delta)`, `GetDisposition(npc)`.
- **Events**: `ReputationChanged`, `FactionStateChanged`.

### 19) Economy / Prices / Trade
- **Owns**: price curves, supply/demand, vendor inventories, time-based drift.
- **Exports**: `GetPrice(item, context)`, `Transact(...)`.
- **Events**: `TradeCompleted`, `PricesUpdated`.

---

## World generation & content distribution

### 20) Terrain / World Generator (procedural)
- **Owns**: landmass, biomes, seed usage, regeneration pipeline.
- **Exports**: `Generate(seed)`, `BakeNavMesh()`, spawnpoint queries.
- **Notes**: per `docs/WORLD_WORKFLOW.md`, choose “locked scene vs regen pipeline” per milestone.

### 21) Settlement / Village Spawning
- **Owns**: placing settlements/buildings/NPCs given a template.
- **Exports**: spawn APIs + designer templates.
- **Events**: `SettlementSpawned`, `StructurePlaced`.
- **Notes**: includes terrain snap/slope/terracing integration; buildings are shells, props are optional layer.

### 22) Dungeons / POIs Generator
- **Owns**: procedural dungeon templates, room graphs, loot tables, encounters.
- **Exports**: `GenerateDungeon(seed, biome, tier)`.
- **Events**: `DungeonDiscovered`, `DungeonCleared`.

### 23) Loot & Item Generation
- **Owns**: item rolls, rarity, affixes/enchantments, container generation.
- **Exports**: `RollLoot(context)`.
- **Events**: `LootGenerated`.

---

## Meta-progression pillar systems (GDD core)

### 24) Death / Resurrection System (GDD §3.1)
- **Owns**: death pipeline: time jump, corpse creation, new character spawn, world updates.
- **Exports**: `HandlePlayerDeath(cause)`.
- **Events**: `PlayerDied`, `TimeJumped`, `CorpseCreated`, `NewLifeSpawned`.

### 25) Corpse / Legacy Recovery
- **Owns**: corpse persistence, loot recovery, skill fragment recovery (25–50%).
- **Exports**: `RecoverCorpse(corpseId)`.
- **Events**: `CorpseRecovered`, `SkillFragmentsRecovered`.

### 26) NPC Memory / World History
- **Owns**: “the world remembers” facts: legends, NPC knowledge, gossip pointers.
- **Exports**: query APIs (“do you know about X?”), rumor generation.
- **Events**: `LegendCreated`, `MemoryUpdated`.

---

## Colony / bandits (mid-to-late game loops)

### 27) Colony Core (wallet, orders, placement)
- **Owns**: colony resources, player orders (“build X”, “assign job”), colony state.
- **Exports**: `TryOrderBuild(def, pos)`, `TryAssignWorkplace(npc, loc)`.
- **Events**: `ColonyStructurePlaced`, `ColonyResourcesChanged`.

### 28) Colony Simulation (delegation/autopilot)
- **Owns**: production chains, worker assignment, stockpiles, events (raids/disasters).
- **Exports**: tick simulation based on time system.
- **Events**: `ProductionCompleted`, `RaidOccurred`, `DisasterOccurred`.

### 29) Bandit System (GDD §3.7)
- **Owns**: bandit camps, raids, heat/bounties, recruitment.
- **Exports**: `PlanRaid(target, bandits, objectives)`.
- **Events**: `RaidStarted`, `RaidResolved`, `HeatChanged`.

---

## The “God” endgame system

### 30) Procedural God Generation (GDD §3.8)
- **Owns**: god domain/powers/weakness/sanctum, seeded determinism.
- **Exports**: `GenerateGod(seed)`, `GetKnownInfo(progress)`.
- **Events**: `GodDiscovered`, `WeaknessLearned`.

### 31) Sanctum Discovery / Endgame Questline
- **Owns**: discovery steps, clues, gating rules.
- **Exports**: quest hooks into factions/dialogue/dungeons.
- **Events**: `SanctumLocated`, `FinalQuestAdvanced`.

### 32) God Encounter / Boss Fight
- **Owns**: phases, power scheduler, weakness exploitation rules.
- **Exports**: encounter start/stop; difficulty tables feed **(51)** for NG+ scaling.
- **Events**: `GodPhaseChanged`, `GodDefeated`.

---

## Presentation & tooling systems (required to ship)

### 33) UI System
- **Owns**: HUD, menus, inventory, dialogue UI, colony UI, spellmaking UI.
- **Exports**: view models, navigation.

### 34) Audio System
- **Owns**: SFX routing, ambience, music states, occlusion (later).
- **Events**: driven by gameplay events.

### 35) VFX / Feedback
- **Owns**: hit sparks, spell impacts, status effects visuals, UI feedback.

### 36) PSX/PS1 Rendering Style
- **Owns**: shader/post-processing pipeline, affine texture look, dithering/quantization.

### 37) Telemetry / Debug / Cheats (dev-only)
- **Owns**: debug overlay, event logging, save inspection, spawn commands.

### 38) Content Authoring Pipeline
- **Owns**: ScriptableObject catalogs, validation, batch import, naming conventions.
- **Notes**: includes Blender → FBX workflow; “shell vs props” split is part of this pipeline.

---

## Extended catalog (39–64) — same detail level as above

Use this section when planning sprints so **no GDD bucket lacks an owner**.

### 39) Ranged Combat (GDD §3.2.2)
- **Owns**: bows/crossbows/throwables, draw time, ballistics, ammo as items, weight.
- **Exports**: `TryBeginDraw`, `TryFire`, `GetAmmoCompatible(...)`.
- **Events**: `RangedFired`, `AmmoDepleted`, `ProjectileHit`.
- **Notes**: shares **damage/stamina/skill** rules with **(9)** but owns projectile/ammo pipeline.

### 40) Event Bus Service
- **Owns**: publish/subscribe, event type registry, debug logging of events.
- **Exports**: `Publish`, `Subscribe<T>`.
- **Events**: N/A (infrastructure).
- **Notes**: can live inside **(1)** early; promote to **(40)** when multiple assemblies consume it.

### 41) Stealth & Detection
- **Owns**: noise, light, line-of-sight aggregation, detection radius, “hidden” state.
- **Exports**: `GetVisibilityScore`, `ReportNoise(...)`.
- **Events**: `Detected`, `LostSight`, `SuspicionChanged`.

### 42) Locks, Traps, Security, Pickpocket
- **Owns**: lock difficulty, minigame or skill roll, trap arming/disarm, pickpocket windows.
- **Exports**: `TryPickLock`, `TryDisarmTrap`, `TryPickpocket`.
- **Events**: `LockOpened`, `TrapTriggered`, `PickpocketResolved`.

### 43) Crime, Law, Guards, Bounty
- **Owns**: witness rules, guard response, jail/fine, bounty boards vs **(29)** outlaw heat.
- **Exports**: `ReportCrime(...)`, `GetBounty(actor)`.
- **Events**: `CrimeWitnessed`, `BountyIssued`, `Arrested`.

### 44) Smithing
- **Owns**: repair, temper, craft metal goods, station requirements.
- **Exports**: `TrySmith(recipe)`.
- **Events**: `ItemRepaired`, `ItemImproved`.

### 45) Enchanting
- **Owns**: soul gems/charges (if used), enchant rules, failure risk, item budget.
- **Exports**: `TryEnchant(...)`.
- **Events**: `ItemEnchanted`, `EnchantFailed`.

### 46) Quests, Objectives, Journal
- **Owns**: quest graph, objectives, success/fail, rewards, procedural hooks.
- **Exports**: `StartQuest`, `AdvanceObjective`, `FailQuest`.
- **Events**: `QuestStarted`, `QuestCompleted`, `ObjectiveUpdated`.
- **Notes**: **(31)** is a *content lane* inside this system, not a separate quest engine.

### 47) Life Spawn & Character Generation
- **Owns**: new body after death, appearance roll, starting loadout, starting location rules.
- **Exports**: `CreateNewLife(worldContext)`.
- **Events**: `NewLifeCreated`.
- **Notes**: keep **(24)** orchestration thin; put roll-up logic here for testability.

### 48) Map, Markers, Fog, Discovery
- **Owns**: world map UI, discovered tiles/POIs, corpse hint eligibility (“known area”).
- **Exports**: `Discover(regionId)`, `IsKnown(position)`.
- **Events**: `RegionDiscovered`, `MarkerAdded`.

### 49) Environment & Weather Hazards
- **Owns**: ash storms, spores, cold, ambient damage, visibility debuffs per biome.
- **Exports**: `GetHazardAt(position)`, `ApplyHazardTick(entity)`.
- **Events**: `HazardEntered`, `HazardExited`.

### 50) Procedural Chronicle / History (optional)
- **Owns**: seeded timeline of wars/heroes/artifacts for lore and quest seeds.
- **Exports**: `GetChronicleFacts(seed)`.
- **Events**: `ChronicleFactRevealed`.

### 51) New Game+ & Meta Carryover
- **Owns**: victory choice, what persists (knowledge, meta unlocks), God scaling rules.
- **Exports**: `BeginNewGamePlus(profile)`.
- **Events**: `NewGamePlusStarted`.
- **Notes**: tightly coupled to **(2)** save schema and **(32)** difficulty tables.

### 52) Location & Settlement Registry
- **Owns**: authoritative list/query of `Location`s, homes/workplaces, settlement IDs for saves.
- **Exports**: `RegisterLocation`, `FindLocationsOfType(...)`.
- **Events**: `LocationRegistered`, `SettlementRegistered`.
- **Notes**: **(21)** spawns instances; **(52)** indexes them for sim + UI + save.

### 53) Streaming / Addressables
- **Owns**: async load, bundle groups, world chunk policy (if needed).
- **Exports**: `LoadRegion(id)`, `ReleaseRegion(id)`.
- **Events**: `RegionLoadCompleted`.

### 54) Physics Layers & Collision Policy
- **Owns**: layer matrix, trigger vs collider rules, what hits what (player/NPC/projectile).
- **Exports**: documented matrix + enforcement tests.
- **Events**: none.

### 55) NavMesh Policy & Obstacles
- **Owns**: bake triggers, carving vs static mesh, dynamic doors, nav areas.
- **Exports**: `RebakeNavMesh()`, obstacle registration API.
- **Events**: `NavMeshRebuilt`.
- **Notes**: pairs with **(20)(21)** so generation does not fight runtime carving.

### 56) Settings & Options
- **Owns**: graphics, audio, mouse sensitivity, invert Y, FOV caps.
- **Exports**: `GetSetting`, `ApplySettings`.
- **Events**: `SettingsChanged`.

### 57) Tutorial & Onboarding
- **Owns**: first-run flow, contextual tips, gating optional systems.
- **Exports**: `ShouldShowTip(id)`, `CompleteTutorialStep`.
- **Events**: `TutorialStepCompleted`.

### 58) Cinematics / Scripted Sequences (optional)
- **Owns**: timeline hooks, letterbox, player lock, skip rules.
- **Exports**: `PlaySequence(id)`.
- **Events**: `SequenceStarted`, `SequenceEnded`.

### 59) Localization
- **Owns**: string tables, font fallbacks, language selection.
- **Exports**: `Tr(key)`.
- **Events**: `LanguageChanged`.

### 60) Accessibility
- **Owns**: subtitles, colorblind-safe VFX, reduced motion, hold-to-skip.
- **Exports**: policy flags consumed by **(33)(35)**.
- **Events**: none.

### 61) Save Versioning & Migration
- **Owns**: schema version, migrators per version, corrupt-save recovery path.
- **Exports**: `MigrateSave(blob)`.
- **Events**: `SaveMigrated`.
- **Notes**: lives alongside **(2)**; do not bolt on late.

### 62) Build, CI, Versioning
- **Owns**: build numbers, deterministic player settings, automated test runs.
- **Exports**: pipeline config + release checklist.
- **Events**: none (ops).

### 63) Analytics & Crash Reporting (optional)
- **Owns**: privacy-safe event batching, crash symbols, session markers.
- **Exports**: `Track(eventId)`.
- **Events**: none.

### 64) Modding / Plugin Boundary (optional)
- **Owns**: stable data-only mods first; then scripted hooks if ever needed.
- **Exports**: manifest format, load order.
- **Events**: `ModLoaded`.

---

## Recommended integration rules (so plug-and-play stays real)

### Communication
- Prefer **events** for cross-system triggers (combat → death; time → economy; colony → NPC schedule).
- Prefer **queries** for read-only dependencies (AI checks faction disposition; UI reads inventory).
- Avoid direct references that create cycles (UI should not own game logic).

### Ownership (examples)
- Only **TimeSystem** advances time; others respond.
- Only **SaveSystem** writes serialized state; others provide state slices.
- Only **CombatSystem** resolves attacks; others subscribe for VFX/UI/reputation.

---

## Phased build order (spine → slices → depth)

Use **Master index** IDs. Each phase should end **playable + saveable** (even if content is stubbed).

| Phase | Build (IDs) | Outcome |
|-------|-------------|---------|
| A — Spine | 1, 2, 3, 4, 40, 54, 55, 61 (stub), 62 (minimal) | Boot, time, RNG, events, collisions/nav policy, save schema version field |
| B — Player loop | 5, 6, 7, 8, 10, 33 (minimal HUD) | Move, interact, die, inventory proof |
| C — Combat v1 | 9, 11, 16 | Melee vertical slice + one enemy type |
| D — World & town | 20, 21, 14, 15, 52 | Terrain + village + NPCs walk + location registry |
| E — Colony v1 | 27, 28 | Orders + tick when time advances |
| F — Progression | 12, 13, 44, 45 | Magic + alchemy + crafting stations |
| G — Social sim | 17, 18, 19, 46 | Dialogue, rep, trade, quests |
| H — Meta | 24, 47, 25, 26 | Death, new life, corpse, memory |
| I — Ranged & stealth | 39, 41, 42, 43 | Full combat/skill coverage from GDD |
| J — Endgame | 30, 31, 32, 51 | God + NG+ |
| K — Ship hardening | 53, 56, 57, 58, 59, 60, 63, 64 | Scale + options + a11y/i18n + ops |

Reorder phases if a **vertical slice** needs a later system (e.g. **H** early if death is the hook).

---

## Audit log — superseded by master index (2026-04-05)

Earlier notes about “gaps” are **resolved**: **39–64** and the **Master index** table are the authoritative checklist. The **Extended catalog** gives each ID the same style of spec as **1–38**.

### Repo alignment (quick reference)
| ID | In repo (examples) |
|----|--------------------|
| 3 | `TimeSystem` |
| 40 | `EventBus`, `Events.cs` |
| 14–16 | `NPCIdentity`, `NPCNeeds`, `NPCSchedule`, `NPCMovement`, `HostileVillagerAI` |
| 20–21 | `PaleIslandGenerator`, `VillageSpawner`, `TerrainUtility` |
| 27 | `ColonyResourceWallet`, `ColonyPlayerOrders` |
| 8–9 | `HealthSystem`, `CombatController`, `WeaponData` |
| 10 | `Inventory`, `EquipmentManager` |
| 33 | `InventoryUI`, `HealthBarVisual`, `StaminaBarVisual` |

