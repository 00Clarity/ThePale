# THE PALE
## Complete Game Design Document v2.0

**Genre:** First-Person Open-World Roguelike RPG with Colony Management

**Implementation (this repo):** Unity 6, **URP**, **New Input System** — see `TECH.md` and `docs/WORLD_WORKFLOW.md`. Older sections below still reference Unreal/Blender→UE for historical design notes; treat Part 7 as *conceptual* unless adapted to C#/Unity.

**Visual Style:** PSX-era 3D (low-poly, vertex wobble, limited textures)

---

# PART 1: VISION & PILLARS

## 1.1 Elevator Pitch

THE PALE is a first-person roguelike RPG where death is not the end — it's a mechanic. Die, and time passes. Return as someone new. Your old body waits somewhere in the world, holding your gear and skills. NPCs remember the hero (or villain) you were. Build colonies, lead bandits, master magic and sword, and across many lifetimes, grow strong enough to kill the procedurally-generated God of this realm.

**The Formula:**
- **Daggerfall** — First-person exploration, deep skills, magic, combat
- **Dwarf Fortress** — Procedural history, colony management, systemic depth
- **Dark Souls** — Death as teacher, body recovery, earned power
- **Morrowind** — Alien world, exploitable systems, no hand-holding
- **Roguelike structure** — Knowledge persists, world persists, YOU change

## 1.2 Core Pillars

### PILLAR 1: DEATH IS A MECHANIC
Death is not failure — it's progression. Each death:
- Advances world time
- Creates a recoverable corpse with your old skills/gear
- Spawns you as a new character
- Lets NPCs remember your past deeds

### PILLAR 2: PROCEDURAL EVERYTHING
Not just terrain — history, factions, the God itself. Each world seed creates:
- Unique geography and biomes
- Generated history (wars, heroes, artifacts)
- Procedural God with unique powers
- Different optimal strategies per seed

### PILLAR 3: SYSTEMIC DEPTH
Deep systems designed to be exploited:
- Alchemy that breaks the game (intentionally)
- Magic that can be stacked infinitely
- Skills that compound
- Economy that can be manipulated

### PILLAR 4: MULTIPLE PATHS TO POWER
Not just combat progression:
- **Warrior path** — Master combat, find legendary weapons
- **Mage path** — Create broken spell combinations
- **King path** — Build colony, raise army
- **Outlaw path** — Lead bandits, raid settlements
- **Merchant path** — Control economy, buy power

### PILLAR 5: THE GOD AWAITS
Clear end goal: Kill the God of this realm. But:
- God has procedural powers (different each seed)
- God is HARD — requires multiple lifetimes to prepare
- Discovering God's weaknesses is gameplay
- Victory offers choice: rule this world OR NewGame+ to harder realm

## 1.3 Target Experience

**Hour 1:** Confused, exploring, die to something unexpected.

**Hour 10:** Understand basics. Found old body once. Have a small house. Know some alchemy recipes.

**Hour 30:** Run a small colony OR lead a bandit group. Multiple past lives inform current strategy. Gathering intel on the God.

**Hour 60:** Powerful. Have broken some systems. Ready to attempt the God. May fail, return stronger.

**Hour 80+:** Kill the God. Choose: stay as lord of this world, or NewGame+ into a new realm with a stronger God.

---

# PART 2: SETTING

## 2.1 The World

**THE PALE** — A dying land in perpetual twilight. The sun rises but never fully. Ash falls from the sky. Strange creatures roam. Civilizations have risen and fallen. At the center of it all: a God who has gone silent.

### Biomes

| Biome | Description | Dangers | Resources |
|-------|-------------|---------|-----------|
| **The Ashlands** | Volcanic plains, gray ash, sparse life | Ash storms, fire creatures | Volcanic minerals, fire ingredients |
| **Fungal Reaches** | Giant mushroom forests, spore-thick air | Poisonous spores, fungal beasts | Alchemy ingredients, bioluminescence |
| **Pale Coast** | Rocky shores, cold sea, fishing villages | Sea creatures, pirates | Fish, pearls, shipwrecks |
| **Crystalline Wastes** | Magic-scarred land, crystals everywhere | Reality distortions, constructs | Magic crystals, rare enchanting materials |
| **The Underpale** | Vast caverns, underground civilizations | Darkness, cave horrors | Rare ores, ancient artifacts |

### The God

Each world has ONE procedurally generated God:
- **Name:** Generated (e.g., "Veth-Moraal, the Hollow King")
- **Domain:** Generated (e.g., Fire, Death, Dreams, Stone)
- **Powers:** 3-5 procedural abilities based on domain
- **Weakness:** Hidden, discoverable through quests/lore
- **Location:** The God's sanctum, revealed through gameplay
- **Difficulty:** Scales with NewGame+ level

### Factions

| Faction | Description | Player Relations |
|---------|-------------|------------------|
| **Temple of the Silent God** | Dominant religion, seeks to restore God's voice | Join, rise in ranks, or oppose |
| **The Old Blood** | Natives with forbidden knowledge | Learn ancient magic, hunted by Temple |
| **Imperial Remnant** | Collapsed empire's soldiers | Trade, mercenary work, political quests |
| **The Delvers** | Dungeon explorers guild | Quests, training, maps, equipment |
| **The Quiet Ones** | Mysterious figures, know about the God | Cryptic guidance, key to endgame |

---

# PART 3: CORE SYSTEMS

## 3.1 The Death/Resurrection System

### How Death Works

```
DEATH → TIME PASSES → CORPSE CREATED → NEW CHARACTER SPAWNS → WORLD REMEMBERS
```

**On Death:**
1. **Time advances** — Days, weeks, or months pass (configurable/random)
2. **Corpse persists** — Your body remains where you died, with:
   - All equipment
   - Skill memory fragments (recoverable)
   - Any carried gold/items
3. **New character created** — You spawn as someone new:
   - Randomized appearance
   - Base stats (no skills)
   - Starting equipment only
4. **World state updates:**
   - NPCs age (some may die of old age across many deaths)
   - Factions shift
   - Your colonies/camps persist (if any)
   - Economy changes

### Corpse Recovery

Finding your old body:
- NPCs may know where you died ("A stranger fell near the eastern ruins...")
- Corpse appears on map if you died in known area
- Corpse can be looted by NPCs/creatures over time
- **Skill Recovery:** Touching corpse lets you absorb skill fragments
  - Recover 25-50% of old character's skill levels
  - Higher recovery with special items/abilities

### NPC Memory

NPCs remember your past lives:
- **Reputation persists** — If you were a hero, they speak of "the champion who fell"
- **If you were evil** — "There was a bandit lord... good riddance"
- **Recognition:** They don't know YOU are that person (new body)
- **Quests:** Can follow up on your own past deeds
- **Emergent stories:** "Your grandfather saved this village" (if enough time passed)

### Time Passage Effects

| Time Passed | World Effects |
|-------------|---------------|
| Days | Minor NPC schedule changes |
| Weeks | Prices shift, some NPCs move |
| Months | Seasons change, faction conflicts advance |
| Years | NPCs age, some die, children grow up |
| Decades | Generational shift, legends form about past you |

---

## 3.2 Combat System

### 3.2.1 Melee Combat

**Weapon Types:**

| Type | Speed | Damage | Reach | Special | Skill |
|------|-------|--------|-------|---------|-------|
| Dagger | Very Fast | Low | Short | Crit bonus, sneak attacks | Blade |
| Short Sword | Fast | Medium | Medium | Balanced | Blade |
| Longsword | Medium | Medium-High | Medium | Versatile | Blade |
| War Axe | Slow | High | Medium | Armor pierce | Axe |
| Battle Axe | Very Slow | Very High | Long | Cleave | Axe |
| Mace | Slow | High | Short | Stagger, anti-armor | Blunt |
| Warhammer | Very Slow | Very High | Medium | Shield break | Blunt |
| Spear | Medium | Medium | Very Long | Thrust only, reach | Spear |
| Staff | Medium | Low | Long | Magic damage bonus | Blunt |

**Attack System:**

```
INPUT: Movement Direction + Attack Button → Attack Type

Standing + Attack = Overhead (highest damage, slowest)
Forward + Attack = Thrust (focused, fast recovery)  
Strafe + Attack = Slash (wide arc, hits multiple)
Back + Attack = Defensive swing (less damage, keeps distance)
```

**Stamina System:**

| Action | Stamina Cost |
|--------|--------------|
| Light attack | 10 |
| Heavy attack | 25 |
| Block (per hit) | 15 |
| Perfect block | 5 |
| Dodge roll | 20 |
| Sprint (per second) | 5 |

- Max Stamina = 100 + (Athletics * 2)
- Regeneration = 10/second (5/second in combat)
- Zero stamina = staggered, attacks do 50% damage

**Blocking:**

```
HOLD BLOCK → Reduce incoming damage by (Block Skill / 2)%
PERFECT BLOCK (within 0.2s of hit) → Negate damage, stagger enemy
BLOCK BREAK → If hit exceeds remaining stamina, guard breaks (stunned 1s)
```

**Damage Formula:**

```
Base Damage = Weapon Damage + (Skill Level * 0.5)
Modified Damage = Base Damage * Condition Modifier * Type Modifier
Final Damage = Modified Damage - (Armor Rating * 0.4)

Type Modifiers:
- Slash vs Unarmored: 1.2x
- Thrust vs Light Armor: 1.1x
- Blunt vs Heavy Armor: 1.3x
- Axe vs Shields: 1.5x
```

### 3.2.2 Ranged Combat

**Weapons:**

| Type | Draw Time | Damage | Range | Ammo |
|------|-----------|--------|-------|------|
| Short Bow | 0.5s | Low | Medium | Arrows |
| Long Bow | 1.2s | High | Long | Arrows |
| Crossbow | 2.0s | Very High | Very Long | Bolts |
| Throwing Knife | 0.2s | Low | Short | Knives |
| Throwing Axe | 0.4s | Medium | Medium | Axes |

**Mechanics:**
- Hold to draw, release to fire
- Longer draw = more damage (up to weapon max)
- Arrow drop over distance (realistic ballistics)
- Ammo has weight (inventory management)
- Can craft basic ammo with materials

### 3.2.3 Enemy AI States

```
STATE MACHINE:

IDLE → [detect player] → ALERT
ALERT → [confirm threat] → PURSUE or [lose interest] → IDLE  
PURSUE → [in range] → ATTACK or [lost target] → SEARCH
ATTACK → [health low] → FLEE or [target dead] → IDLE
SEARCH → [find target] → PURSUE or [timeout] → IDLE
FLEE → [safe distance] → IDLE or [cornered] → ATTACK
```

**AI Behaviors by Type:**

| Type | Aggression | Group | Special |
|------|------------|-------|---------|
| Vermin | Flee | Swarm | Run when hurt |
| Beast | High | Pack | Surround tactics |
| Humanoid | Medium | Squad | Use cover, retreat |
| Undead | Maximum | Horde | No flee, no morale |
| Construct | Medium | Solo | Predictable patterns |
| Horror | Variable | Solo | Unique per creature |

---

## 3.3 Magic System

### 3.3.1 Schools of Magic

| School | Focus | Example Effects |
|--------|-------|-----------------|
| **Destruction** | Damage | Fire/Frost/Shock damage, elemental weaknesses |
| **Restoration** | Healing | Heal, cure, ward, turn undead |
| **Alteration** | Physics | Shield, levitate, water breathing, lock manipulation |
| **Mysticism** | Reality | Telekinesis, soul trap, detect, teleport |
| **Illusion** | Mind | Invisibility, calm, frenzy, fear, charm |

### 3.3.2 Spell Structure

Every spell is defined by:

```
SPELL DATA STRUCTURE:
{
  name: "Fireball",
  school: DESTRUCTION,
  effects: [
    { type: FIRE_DAMAGE, magnitude: 30, duration: 0 },
    { type: BURNING, magnitude: 5, duration: 3 }
  ],
  range: TARGET,
  area: 10,
  cost: 45,
  skill_requirement: 25
}
```

**Range Types:**
- **Self** — Affects caster only (cost multiplier: 0.8x)
- **Touch** — Must touch target (cost multiplier: 1.0x)
- **Target** — Projectile to target (cost multiplier: 1.5x)
- **Area** — Affects radius (cost multiplier: 2.0x + 0.1x per unit radius)

### 3.3.3 Spellmaking

At Spell Makers (Mage Guild locations), players create custom spells:

**Process:**
1. Select base effect(s) from known effects
2. Set magnitude (1-100, affects cost)
3. Set duration if applicable (1-60 seconds, affects cost)
4. Choose range type
5. Choose area size if applicable
6. Name the spell
7. Pay gold cost (scales with total spell cost)
8. Learn the spell

**Cost Formula:**
```
Spell Cost = Σ(Effect Base Cost * Magnitude/10 * Duration Modifier * Range Modifier * Area Modifier)

Duration Modifier = 1.0 + (Duration / 30)
Range Modifier = { Self: 0.8, Touch: 1.0, Target: 1.5 }
Area Modifier = 1.0 + (Radius / 10)
```

**Exploitation Example (Intentional):**
1. Create "Fortify Intelligence 100pts for 2 seconds on Self" — Cost: 50
2. Cast it, Intelligence spikes
3. Create a better Fortify Intelligence spell (Int affects spell creation)
4. Loop until godlike Intelligence
5. Create absurdly powerful spells

**This is a FEATURE.** Discovering these loops rewards systemic thinking.

### 3.3.4 Magicka

```
Max Magicka = Intelligence * 2 + (Willpower * 0.5) + Level Bonuses
Regeneration = Willpower / 20 per second (halved in combat)
```

**Casting Failure:**
```
Success Chance = Skill Level + (Willpower / 5) - (Spell Cost / 10) - Armor Penalty
Failure = Spell fizzles, costs 50% magicka
```

Armor Penalty:
- Light Armor: 5% penalty per piece
- Heavy Armor: 15% penalty per piece

---

## 3.4 Skill System

### 3.4.1 Complete Skill List

**COMBAT (6 skills):**
| Skill | Governs | Effects |
|-------|---------|---------|
| Blade | Swords, daggers | Damage, speed, special moves |
| Blunt | Maces, hammers, staves | Damage, stagger chance |
| Axe | All axes | Damage, armor penetration |
| Spear | Spears, halberds | Damage, reach bonus |
| Marksman | Bows, crossbows | Damage, accuracy, draw speed |
| Block | Shields, parrying | Damage reduction, perfect block window |

**MAGIC (5 skills):**
| Skill | Governs | Effects |
|-------|---------|---------|
| Destruction | Damage spells | Magnitude, cost reduction |
| Restoration | Healing spells | Magnitude, cost reduction |
| Alteration | Physical spells | Duration, cost reduction |
| Mysticism | Reality spells | Range, cost reduction |
| Illusion | Mind spells | Max level affected, cost reduction |

**STEALTH (4 skills):**
| Skill | Governs | Effects |
|-------|---------|---------|
| Sneak | Detection avoidance | Detection radius, movement speed |
| Security | Locks, traps | Lock difficulty, trap disarm |
| Pickpocket | Stealing from NPCs | Success chance, detection |
| Acrobatics | Jumping, falling | Jump height, fall damage |

**CRAFTING (3 skills):**
| Skill | Governs | Effects |
|-------|---------|---------|
| Alchemy | Potion making | Property discovery, potion strength |
| Enchanting | Item enchantment | Power budget, success rate |
| Smithing | Weapon/armor improvement | Improvement magnitude, repair cost |

**UTILITY (2 skills):**
| Skill | Governs | Effects |
|-------|---------|---------|
| Speechcraft | Persuasion | Prices, disposition, speech options |
| Athletics | Running, swimming | Speed, stamina, carry weight |

### 3.4.2 Skill Progression

**Learning by Doing:**
```
Every skill use grants XP based on:
- Action difficulty
- Current skill level (diminishing returns)
- Learning bonuses (trainer, books)

XP to next level = Current Level * 10
Skill Cap = 100
```

**Skill Perks (unlocked at thresholds):**

| Threshold | Example Perks |
|-----------|---------------|
| 25 | Basic technique unlocked |
| 50 | Advanced technique, efficiency boost |
| 75 | Master technique, significant bonus |
| 100 | Ultimate ability, mastery bonus |

**Example (Blade):**
- 25: Power Attack (hold attack for heavy hit)
- 50: Bleeding Strikes (chance to cause bleed)
- 75: Riposte (perfect block + attack = critical)
- 100: Blade Dance (attack speed +25%, stamina cost -25%)

### 3.4.3 Character Level

```
Level Up Trigger: Every 10 skill level-ups total
Level Up Grants: +10 to Health, Magicka, OR Stamina (player choice)
Max Level: ~50 (soft cap based on skill cap)
```

---

## 3.5 Alchemy System

### 3.5.1 Ingredient Properties

Every ingredient has 4 properties from a pool of ~25:

**Property List:**
| Property | Effect | Category |
|----------|--------|----------|
| Restore Health | Heal HP | Positive |
| Restore Magicka | Heal MP | Positive |
| Restore Stamina | Heal SP | Positive |
| Fortify Strength | +Strength | Buff |
| Fortify Intelligence | +Intelligence | Buff |
| Fortify Speed | +Speed | Buff |
| Resist Fire | Fire resistance | Defensive |
| Resist Frost | Frost resistance | Defensive |
| Resist Shock | Shock resistance | Defensive |
| Resist Poison | Poison resistance | Defensive |
| Invisibility | Become invisible | Utility |
| Water Breathing | Breathe underwater | Utility |
| Levitation | Float/fly | Utility |
| Night Eye | See in dark | Utility |
| Damage Health | Poison damage | Negative |
| Damage Magicka | Drain MP | Negative |
| Paralyze | Freeze target | Negative |
| Burden | Slow target | Negative |
| Weakness to Fire | Fire vulnerability | Debuff |
| Weakness to Frost | Frost vulnerability | Debuff |
| Silence | Cannot cast | Debuff |
| Frenzy | Berserk | Mind |
| Calm | Pacify | Mind |
| Light | Emit light | Utility |

### 3.5.2 Property Discovery

```
Discovery by Eating:
- Alchemy 0-24: Discover 1st property
- Alchemy 25-49: 1st property auto-revealed
- Alchemy 50-74: 1st and 2nd auto-revealed
- Alchemy 75-99: 1st, 2nd, 3rd auto-revealed
- Alchemy 100: All 4 properties revealed

Eating an ingredient:
- Applies 1st property at 10% magnitude
- Harmful effects harm you
- Helpful effects help you
- Knowledge persists across deaths
```

### 3.5.3 Brewing

```
BREWING PROCESS:
1. Select 2-4 ingredients
2. Game finds SHARED properties
3. Shared properties become potion effects
4. Calculate magnitude based on skill + equipment

POTION MAGNITUDE:
Magnitude = (Alchemy Skill / 4) * (1 + Equipment Bonus) * Ingredient Quality

Where:
- Equipment Bonus = sum of alchemy equipment bonuses (0.0 to 1.0)
- Ingredient Quality = average of ingredient quality ratings (0.5 to 2.0)
```

**Example:**
- Ingredient A: [Restore Health, Fortify Int, Resist Fire, Poison]
- Ingredient B: [Restore Health, Fortify Int, Damage Magicka, Light]
- Shared: Restore Health, Fortify Intelligence
- Result: Potion of Restore Health + Fortify Intelligence

### 3.5.4 Ingredient List (Prototype)

| # | Ingredient | Property 1 | Property 2 | Property 3 | Property 4 | Location |
|---|------------|------------|------------|------------|------------|----------|
| 1 | Blue Mushroom | Restore Health | Fortify Int | Weakness Fire | Light | Fungal |
| 2 | Ash Salt | Resist Fire | Fortify Int | Damage Magicka | Burden | Ashlands |
| 3 | Pale Flower | Restore Magicka | Calm | Resist Frost | Invisibility | Coast |
| 4 | Rat Tail | Damage Health | Resist Poison | Burden | Night Eye | Everywhere |
| 5 | Luminous Lichen | Light | Restore Stamina | Resist Shock | Levitation | Caves |
| 6 | Crystal Shard | Fortify Int | Damage Magicka | Paralyze | Light | Crystal |
| 7 | Void Salt | Damage Health | Silence | Weakness Fire | Invisibility | Deep |
| 8 | Fire Petal | Resist Fire | Damage Health | Fortify Strength | Light | Ashlands |
| 9 | Frost Bloom | Resist Frost | Restore Magicka | Damage Speed | Calm | Coast |
| 10 | Wolf Heart | Fortify Strength | Restore Stamina | Resist Poison | Frenzy | Wilderness |
| 11 | Spider Egg | Paralyze | Damage Stamina | Invisibility | Weakness Frost | Caves |
| 12 | Bone Meal | Damage Magicka | Fortify Int | Resist Fire | Burden | Crypts |
| 13 | Dweller Essence | Paralyze | Fortify Int | Night Eye | Levitation | Deep |
| 14 | Stalker Fang | Damage Health | Frenzy | Resist Poison | Fortify Speed | Fungal |
| 15 | Ash Hopper Leg | Restore Stamina | Burden | Resist Fire | Damage Speed | Ashlands |

---

## 3.6 Colony System (Dwarf Fortress-lite)

### 3.6.1 Overview

Players can establish and manage settlements, eventually becoming a ruler.

**Colony Progression:**
1. **Camp** — Basic shelter, 1-3 followers
2. **Outpost** — Walls, 5-10 residents, basic production
3. **Village** — Multiple buildings, 20-50 residents, trade
4. **Town** — Defenses, 50-100 residents, faction status
5. **City** — Full infrastructure, 100+ residents, regional power

### 3.6.2 Colony Management

**Resources:**
| Resource | Source | Use |
|----------|--------|-----|
| Food | Farms, hunting, trade | Population sustenance |
| Wood | Logging, trade | Construction, fuel |
| Stone | Quarrying, mining | Construction |
| Metal | Mining, trade | Equipment, construction |
| Gold | Trade, taxes, dungeons | Everything |

**Buildings:**
| Building | Cost | Effect |
|----------|------|--------|
| House | 50 wood, 20 stone | +2 population cap |
| Farm | 30 wood | +5 food/day |
| Workshop | 40 wood, 30 stone | Crafting station |
| Barracks | 60 wood, 40 stone | Train soldiers |
| Market | 80 wood, 50 stone | Attract traders |
| Wall Segment | 20 stone | Defense +1 |
| Tower | 50 stone, 20 metal | Defense +5, archers |
| Temple | 100 stone, 50 gold | Morale, special |
| Mage Tower | 80 stone, 100 gold | Magic research |

**Population:**
```
Population Growth = (Food Surplus / 10) - (Unhappiness / 5)
Max Population = Sum of housing capacity
```

**NPC Roles:**
- **Workers** — Gather resources, build
- **Soldiers** — Defend, raid
- **Craftsmen** — Create items
- **Merchants** — Trade
- **Mages** — Research, defense

### 3.6.3 Delegation

When not present, colony runs on autopilot:
- Workers continue tasks
- Soldiers patrol or raid (if orders set)
- Resources accumulate
- Random events occur (raids, disasters, opportunities)
- Time still passes on death (colony ages with world)

### 3.6.4 Becoming King

**Requirements to claim Kingship:**
- Colony reaches Town status
- Control 3+ settlements
- Complete political questline OR
- Defeat current regional power

**King Powers:**
- Set taxes
- Declare war/peace
- Command armies
- Access to royal treasury
- Build unique structures

---

## 3.7 Bandit System

### 3.7.1 Overview

Alternative to legitimate colony — build a bandit camp, raid settlements.

**Bandit Progression:**
1. **Hideout** — Secret location, 2-5 bandits
2. **Camp** — Fortified, 10-20 bandits, fence stolen goods
3. **Stronghold** — Major threat, 30-50 bandits, protection rackets
4. **Criminal Empire** — Multiple camps, 100+ bandits, rival factions

### 3.7.2 Raiding

**Raid Planning:**
1. Select target (village, caravan, dungeon)
2. Assign bandits (each has stats)
3. Set objectives (loot, kidnap, destroy)
4. Raid executes (simulation or playable)

**Raid Outcomes:**
```
Success Chance = (Bandit Power / Target Defense) * Random(0.5-1.5)

Bandit Power = Sum of (bandit level + equipment)
Target Defense = Guards + Walls + Alert Level

Results:
- Critical Success (>150%): All objectives, no losses
- Success (100-150%): Most objectives, few losses
- Partial (50-100%): Some objectives, moderate losses
- Failure (<50%): Few/no objectives, heavy losses
- Disaster (<25%): Total loss, survivors captured
```

**Consequences:**
- Successful raids increase heat (bounties)
- Failed raids embolden targets
- Captured bandits can reveal hideout location
- Reputation affects recruitment

### 3.7.3 Outlaw Reputation

| Level | Status | Effects |
|-------|--------|---------|
| 0-20 | Petty Criminal | Guards suspicious |
| 21-50 | Known Outlaw | Bounty, attacked on sight in towns |
| 51-80 | Bandit Lord | Major bounty, faction hostility |
| 81-100 | Legendary Outlaw | Maximum bounty, fame, recruit easier |

---

## 3.8 The God System

### 3.8.1 Procedural God Generation

Each world seed generates a unique God:

```
GOD GENERATION:
{
  name: generate_god_name(seed),
  title: generate_title(domain),
  domain: random_select([FIRE, DEATH, DREAMS, STONE, VOID, BLOOD, TIME, MIND, BEAST, STORM]),
  powers: generate_powers(domain, difficulty),
  weakness: generate_weakness(domain),
  sanctum_location: generate_location(seed),
  appearance: generate_appearance(domain),
  lore: generate_history(seed)
}
```

**Domains and Associated Powers:**

| Domain | Powers | Weakness |
|--------|--------|----------|
| FIRE | Fire breath, lava summoning, heat aura | Frost magic, water |
| DEATH | Life drain, undead summons, decay | Restoration, holy |
| DREAMS | Illusions, sleep, nightmare forms | Willpower, Mysticism |
| STONE | Earth armor, tremors, petrification | Sonic, mining tools |
| VOID | Teleportation, gravity, nullification | Binding magic, anchors |
| BLOOD | Life steal, blood magic, frenzy | Silver, purification |
| TIME | Slow, rewind, age attacks | Paradox, speed |
| MIND | Control, madness, telepathy | Mental wards, isolation |
| BEAST | Summon creatures, transform, primal rage | Calm magic, traps |
| STORM | Lightning, wind, weather control | Grounding, shelter |

### 3.8.2 Finding the God

**Discovery Questline:**
1. Learn of the God's existence (automatic, central mystery)
2. Discover the God's domain (requires exploration/NPCs)
3. Learn the God's name (grants power, requires quest)
4. Find clues to weakness (multiple sources, procedural)
5. Locate the sanctum (final discovery)

**Information Sources:**
- Temple archives
- Old Blood elders
- Ancient ruins (lore fragments)
- Quiet Ones (cryptic hints)
- Dreams (after certain events)
- Previous life memories (if you died fighting God)

### 3.8.3 The God Fight

**Multi-Phase Boss:**

```
PHASE 1 (100-70% HP): Basic attacks, domain powers
PHASE 2 (70-40% HP): Enhanced powers, summons minions
PHASE 3 (40-10% HP): Desperate attacks, arena changes
PHASE 4 (10-0% HP): Final form, all powers, no weakness

Weakness exploitation:
- Hitting weakness does 3x damage
- Weakness changes which attacks God uses
- Weakness may create opportunities (stun, expose)
```

**Difficulty Scaling (NewGame+):**
| NG Level | HP Multiplier | Damage Multiplier | New Mechanics |
|----------|---------------|-------------------|---------------|
| NG | 1.0x | 1.0x | Base fight |
| NG+1 | 1.5x | 1.3x | Extra phase |
| NG+2 | 2.0x | 1.6x | Resistance to weakness |
| NG+3 | 3.0x | 2.0x | Multiple weaknesses needed |
| NG+4+ | +0.5x each | +0.2x each | Randomized new attacks |

### 3.8.4 Victory and NewGame+

**After Killing the God:**

**Choice 1: Stay**
- Become Lord of this realm
- Keep all power, items, colonies
- World continues, sandbox mode
- Can keep playing indefinitely
- No more resurrections (true death ends game)

**Choice 2: NewGame+**
- Move to new realm
- Keep: Knowledge (recipes, languages, lore insights)
- Keep: Meta-unlocks (starting bonuses)
- Lose: Items, skills, colonies
- New world seed, stronger God
- Resurrection system reactivates

---

# PART 4: TECHNICAL SPECIFICATION

## 4.1 Engine Architecture (Unreal Engine 5)

### Project Structure
```
/ThePale
  /Source
    /Core           - Game instance, save system
    /Character      - Player controller, stats
    /Combat         - Weapons, damage, AI
    /Magic          - Spells, effects
    /World          - Procedural generation
    /Colony         - Settlement management
    /UI             - All interfaces
  /Content
    /Characters     - Player, NPCs, creatures
    /Environments   - Biome assets
    /Items          - Weapons, armor, ingredients
    /Effects        - Particles, shaders
    /Audio          - Sound, music
    /UI             - Widget blueprints
```

### Core Classes

```cpp
// Primary game classes
AThePaleCharacter : ACharacter
AThePalePlayerController : APlayerController
UThePaleGameInstance : UGameInstance
AThePaleGameMode : AGameModeBase

// Combat
UWeaponComponent : UActorComponent
UMagicComponent : UActorComponent
UCombatComponent : UActorComponent

// Skills
USkillSystemComponent : UActorComponent
UAlchemyComponent : UActorComponent

// World
AProceduralWorldGenerator : AActor
ABiomeManager : AActor
ADungeonGenerator : AActor

// NPCs
ABaseNPC : ACharacter
UDialogueComponent : UActorComponent
UFactionComponent : UActorComponent

// Colony
AColonyManager : AActor
UBuildingComponent : UActorComponent
UPopulationManager : UActorComponent
```

## 4.2 PSX Shader Implementation

**Post-Process Material:**
```
// Vertex Snapping
WorldPosition = floor(WorldPosition * VertexSnapScale) / VertexSnapScale;

// Affine Texture Mapping (simulated)
UV = UV * TextureScale; // No perspective correction

// Color Depth Reduction
Color = floor(Color * ColorDepth) / ColorDepth; // e.g., 15-bit color

// Dithering
float dither = frac(sin(dot(ScreenUV, float2(12.9898, 78.233))) * 43758.5453);
Color += (dither - 0.5) / ColorDepth;
```

**Asset Constraints:**
| Asset Type | Triangle Limit | Texture Size |
|------------|----------------|--------------|
| Player Hands | 200 | 64x64 |
| Weapons | 100-300 | 64x64 |
| Creatures | 300-800 | 128x128 |
| NPCs | 400-600 | 128x128 |
| Buildings | 500-2000 | 256x256 |
| Props | 50-200 | 64x64 |

## 4.3 Data Architecture

### Save Data Structure
```json
{
  "meta": {
    "version": "1.0",
    "seed": 12345678,
    "playtime": 36000,
    "deaths": 15,
    "ng_level": 0
  },
  "player": {
    "position": [100.0, 200.0, 50.0],
    "rotation": [0.0, 45.0, 0.0],
    "health": 85,
    "magicka": 60,
    "stamina": 100,
    "skills": { "blade": 45, "destruction": 30, ... },
    "inventory": [ ... ],
    "known_recipes": [ ... ],
    "known_words": [ ... ]
  },
  "world": {
    "time": 15000,
    "corpses": [
      { "position": [...], "skills": {...}, "inventory": [...], "death_time": 12000 }
    ],
    "colonies": [ ... ],
    "faction_relations": { ... },
    "discovered_locations": [ ... ],
    "npc_states": [ ... ],
    "god_knowledge": { "domain_known": true, "name_known": false, ... }
  }
}
```

### Procedural Seed Usage
```
MASTER_SEED (from world creation)
├── TERRAIN_SEED = hash(MASTER_SEED, "terrain")
├── BIOME_SEED = hash(MASTER_SEED, "biome")
├── DUNGEON_SEED = hash(MASTER_SEED, "dungeon")
├── NPC_SEED = hash(MASTER_SEED, "npc")
├── FACTION_SEED = hash(MASTER_SEED, "faction")
├── HISTORY_SEED = hash(MASTER_SEED, "history")
├── GOD_SEED = hash(MASTER_SEED, "god")
└── LOOT_SEED = hash(MASTER_SEED, "loot")
```

---

# PART 5: CONTENT SCOPE

## 5.1 Prototype (4 months)

| Category | Count | Details |
|----------|-------|---------|
| Biomes | 2 | Ashlands, Fungal Reaches |
| Creatures | 10 | 6 hostile, 2 neutral, 2 NPCs |
| Weapons | 8 | 1-2 per type |
| Armor Sets | 3 | Light, medium, heavy |
| Spells | 12 | 6 Destruction, 6 Restoration |
| Ingredients | 15 | Full alchemy functional |
| Dungeons | 5 | Procedural templates |
| Settlements | 3 | 1 town, 2 camps |
| Quests | 10 | Tutorial + basic faction |
| God | 1 | Basic fight, 1 domain |

## 5.2 Early Access (12 months)

| Category | Count | Details |
|----------|-------|---------|
| Biomes | 5 | All planned biomes |
| Creatures | 30 | Full variety |
| Weapons | 25 | Multiple tiers |
| Armor Sets | 10 | Multiple tiers |
| Spells | 50 | All 5 schools |
| Ingredients | 50 | Full discovery |
| Dungeons | 20 | Multiple types |
| Settlements | 15 | Full variety |
| Quests | 50 | Faction questlines |
| Gods | 5 | Multiple domains |
| Colony Buildings | 15 | Full management |

## 5.3 Full Release (24 months)

| Category | Count | Details |
|----------|-------|---------|
| Biomes | 7+ | Including Underpale |
| Creatures | 50+ | Unique behaviors |
| All systems | Complete | Balanced, polished |
| NewGame+ | 5+ levels | Scaling difficulty |
| Mod Support | Yes | Workshop integration |

---

# PART 6: DEVELOPMENT TIMELINE

## Phase 1: Foundation (Weeks 1-4)
- [ ] UE5 project setup
- [ ] PSX shader implementation
- [ ] First-person controller
- [ ] Basic movement and interaction
- [ ] Stamina system

## Phase 2: Combat (Weeks 5-8)
- [ ] Melee weapon system
- [ ] Attack types (slash, thrust, overhead)
- [ ] Blocking and stamina
- [ ] Basic enemy AI
- [ ] Damage calculation
- [ ] 3 weapon types working

## Phase 3: Magic (Weeks 9-11)
- [ ] Spell data structure
- [ ] Casting system
- [ ] 2 schools (Destruction, Restoration)
- [ ] 6 spells working
- [ ] Magicka system

## Phase 4: Skills & Alchemy (Weeks 12-14)
- [ ] Skill tracking
- [ ] Learn-by-doing
- [ ] Skill effects on gameplay
- [ ] Alchemy system
- [ ] 15 ingredients
- [ ] Brewing interface

## Phase 5: World (Weeks 15-18)
- [ ] Terrain generation
- [ ] One biome (Ashlands)
- [ ] Structure placement
- [ ] Dungeon generation
- [ ] 5 creature types with AI

## Phase 6: Death System (Weeks 19-20)
- [ ] Death triggers time passage
- [ ] Corpse creation
- [ ] New character spawning
- [ ] Corpse recovery
- [ ] Skill fragment recovery

## Phase 7: NPCs & Quests (Weeks 21-23)
- [ ] Basic NPCs
- [ ] Dialogue system
- [ ] Merchants
- [ ] Faction reputation
- [ ] 5 basic quests

## Phase 8: Integration (Weeks 24-26)
- [ ] Second biome (Fungal)
- [ ] Colony basics (camp only)
- [ ] Basic God (placeholder fight)
- [ ] Save/load system
- [ ] UI polish

## Phase 9: Polish (Weeks 27-30)
- [ ] Art consistency pass
- [ ] Sound implementation
- [ ] Bug fixing
- [ ] Balance pass
- [ ] Playtesting
- [ ] Performance optimization

**TOTAL: ~30 weeks (7-8 months) to prototype**

---

# PART 7: LLM IMPLEMENTATION GUIDE

This section provides explicit instructions for LLMs assisting with development.

## 7.1 Code Style

**Unreal C++ Conventions:**
- Use `UPROPERTY()` and `UFUNCTION()` macros
- Prefix: `A` for Actors, `U` for Objects, `F` for Structs, `E` for Enums
- Use `TArray`, `TMap`, `TSet` for collections
- Expose to Blueprint where appropriate

**Blueprint Conventions:**
- Name: `BP_ClassName`
- Organize in folders matching code structure
- Use interfaces for cross-system communication
- Comment complex graphs

## 7.2 When Implementing Systems

**Combat:**
- Reference Section 3.2 for all formulas
- Damage calculation must match exactly
- Stamina costs must match table

**Magic:**
- Reference Section 3.3 for spell structure
- Cost formula must match exactly
- Spellmaking must allow exploitation

**Skills:**
- Reference Section 3.4 for full skill list
- XP formula must match
- Perks unlock at exact thresholds

**Alchemy:**
- Reference Section 3.5 for ingredient list
- Properties must match table
- Discovery rules must match skill thresholds

**Death System:**
- Reference Section 3.1 for full behavior
- Time passage is critical
- Skill recovery is 25-50%

**Colony:**
- Reference Section 3.6 for buildings and costs
- Delegation must work when player absent

**God:**
- Reference Section 3.8 for domain table
- Weakness system is critical
- NewGame+ scaling must match table

## 7.3 File Naming

```
/Source/Combat/Weapon.h, Weapon.cpp
/Source/Magic/Spell.h, Spell.cpp
/Source/Skills/SkillComponent.h, SkillComponent.cpp
/Content/Blueprints/BP_ThePaleCharacter.uasset
/Content/Creatures/SK_CaveRat.uasset
/Content/Weapons/SM_Longsword.uasset
```

## 7.4 Testing Checklist

Before any feature is complete:
- [ ] Matches GDD specification exactly
- [ ] Edge cases handled
- [ ] Integrates with other systems
- [ ] Performance acceptable
- [ ] Save/load works
- [ ] No crashes

---

# APPENDICES

## Appendix A: Creature Stats (Prototype)

| Creature | HP | Damage | Speed | Behavior | Drops |
|----------|-----|--------|-------|----------|-------|
| Cave Rat | 10 | 3 | Fast | Flee | Rat Tail |
| Ash Hopper | 15 | 5 | Medium | Swarm | Ash Hopper Leg |
| Pale Wolf | 40 | 12 | Fast | Pack | Wolf Heart |
| Fungal Stalker | 60 | 15 | Slow | Ambush | Stalker Fang |
| Shambler | 80 | 18 | Very Slow | Relentless | Bone Meal |
| Bandit | 50 | 10-20 | Medium | Tactical | Equipment |
| Ash Spawn | 100 | 25 | Medium | Magic | Void Salt |
| Dweller | 150 | 30 | Medium | Unique | Dweller Essence |

## Appendix B: Spell List (Prototype)

**Destruction:**
| Spell | Effect | Cost | Skill Req |
|-------|--------|------|-----------|
| Firebolt | 20 fire damage | 15 | 0 |
| Flames | 8 fire/sec for 3s | 20 | 10 |
| Frostbite | 15 frost + slow | 18 | 5 |
| Frost Cloak | 5 frost/sec aura | 30 | 25 |
| Spark | 15 shock + magicka drain | 20 | 10 |
| Lightning Bolt | 35 shock | 40 | 30 |

**Restoration:**
| Spell | Effect | Cost | Skill Req |
|-------|--------|------|-----------|
| Heal Minor | Restore 20 HP | 15 | 0 |
| Heal | Restore 50 HP | 35 | 20 |
| Turn Undead | Fear undead 30s | 25 | 15 |
| Ward | Absorb 30 spell damage | 20 | 10 |
| Cure Poison | Remove poison | 30 | 25 |
| Heal Other | Restore 40 HP to target | 40 | 30 |

## Appendix C: Building Costs

| Building | Wood | Stone | Metal | Gold | Build Time |
|----------|------|-------|-------|------|------------|
| Tent | 10 | 0 | 0 | 0 | 1 hour |
| House | 50 | 20 | 0 | 10 | 1 day |
| Farm | 30 | 0 | 5 | 20 | 1 day |
| Workshop | 40 | 30 | 10 | 50 | 2 days |
| Barracks | 60 | 40 | 20 | 100 | 3 days |
| Market | 80 | 50 | 10 | 200 | 3 days |
| Wall (10m) | 0 | 20 | 5 | 30 | 4 hours |
| Tower | 0 | 50 | 20 | 150 | 2 days |
| Temple | 20 | 100 | 0 | 500 | 5 days |
| Mage Tower | 30 | 80 | 30 | 800 | 5 days |
| Palace | 200 | 500 | 100 | 5000 | 30 days |

---

**Document Version:** 2.0
**Last Updated:** 2026-01-27
**Status:** Complete - Ready for Development

---

*THE PALE — Death is not the end. It's the beginning.*
