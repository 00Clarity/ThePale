# The Pale — technical implementation

**Engine:** Unity 6 — see `ProjectSettings/ProjectVersion.txt` (e.g. 6000.3.5f2).  
**Rendering:** Universal Render Pipeline (URP) — see `Assets/Default URP Assets` and project graphics settings.  
**Input:** Unity **New Input System** (`com.unity.inputsystem`). Player movement and look use `Keyboard` / `Mouse` devices in `PlayerController`; combat uses the same (`CombatController`).

**AI / navigation:** Unity AI Navigation (`NavMeshSurface`, `NavMeshAgent`).

**MCP (optional):** [mcp-unity](https://github.com/CoderGamester/mcp-unity) (`com.gamelovers.mcp-unity`) — editor bridge for Cursor and other MCP clients. Settings: `ProjectSettings/McpUnitySettings.json`.

---

## Doc map

| Document | Role |
|----------|------|
| `the-pale-complete-gdd.md` | Design vision, systems spec, scope (engine-agnostic sections; see header for Unity note). |
| `ThePale Systems Completed.md` | **As-built** behavior: scripts, scenes, setup steps. |
| `docs/WORLD_WORKFLOW.md` | Terrain regeneration vs locked scenes, NavMesh, spawns. |

---

## Assembly

No `.asmdef` files — default Unity assemblies only (`Assembly-CSharp`).
