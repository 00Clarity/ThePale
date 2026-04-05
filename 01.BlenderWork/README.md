## 01.BlenderWork

Blender source-of-truth for The Pale town kit.

### Layout

- `Buildings/` — building shell models (no interactable furniture)
- `Props/` — interactable props extracted from buildings (beds, chests, chairs, tables, etc.)

### Export targets

- Building shells exported to Unity-imported FBX under `Assets/Models/town-prefabs/` with suffix `_shell.fbx`.
- Props exported under `Assets/Models/town-props/` with suffix `_props.fbx`.

This keeps the `VillageSpawner` building prefabs clean while preserving interactables for later systems.

