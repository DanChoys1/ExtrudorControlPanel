---
name: Unity YAML
description: Read and edit Unity .prefab, .unity and .asset YAML in this project. Use for inspecting a prefab/scene, comparing variants, or changing serialized values safely.
---

# Unity YAML in this project

Project root: `D:/Projects/ExtrudorControlPanel/Unity/ExtrudorControlPanel` (Unity 2022.3.5f1, Force Text serialization).

Two MCP servers are available and they do different jobs:

| Server | Direction | Use for |
| --- | --- | --- |
| `unity-parser` | read only | cheap, Inspector-like view of a prefab/scene/asset |
| `unityMCP` | read + write | anything that must actually change the project (prefabs, scenes, assets), through the open Editor |

## Reading: prefer `unity-parser` over raw files

Raw `.prefab`/`.unity` YAML costs thousands of tokens and is full of internal fields
(`m_ObjectHideFlags`, `m_CorrespondingSourceObject`, ...). Do not `read` those files unless
the parser output is not enough.

1. `init_unity_project` — once per project; the result is cached in `.unity-mcp-cache.json` (~10 s scan).
2. `browse_unity_project` / `list_unity_assets` — find the file.
3. `parse_unity_file` with `config.preset`:
   - `compact` — normal analysis, ~95% smaller than raw
   - `standard` — same but keeps GUID comments
   - `minimal` — hierarchy only

Scoping the output matters most for scenes (`Assets/Scenes/SampleScene.unity` is 2.5 MB):

```json
{ "preset": "compact", "componentWhitelist": ["Canvas", "CanvasScaler"], "includeHierarchy": false }
```

Prefab variants render only their overrides, with `variant_of: <base>` and `# $` / `# +` / `# -`
markers — that is the cheapest way to see "what differs from the base prefab".

Known limits of the parser (it is a local fork, see `Tools/unity-prefab-parser-mcp/LOCAL-FORK-NOTES.md`):

- Components whose script GUID is not in the GUID cache still show up as `Unknown`.
  The cache covers `Assets/`, `Packages/` and `Library/PackageCache/`; re-run
  `init_unity_project` with `force: true` after adding new packages or scripts.
- It only reads. It never writes and it never opens the Editor.
- Custom `MonoBehaviour` fields are shown by their serialized names (`_attack`, `m_Script`, ...),
  not by the labels you see in the Inspector.

## Writing: prefer `unityMCP` over hand-editing YAML

Hand-editing Unity YAML works for plain value changes but silently corrupts references:
fileIDs, GUIDs, `m_Children`/`m_Father` ordering, `PrefabInstance.m_Modifications` lists and
`.meta` files all have invariants the Editor maintains. Editing them by hand produces
missing scripts and "broken prefab" states that are painful to diagnose.

Order of preference:

1. **`unityMCP` tools** (Editor does the serialization). Use these for adding/removing
   components, reparenting, creating prefabs, wiring references, editing scenes.
2. **Hand-edit** only when the change is a single scalar value inside an existing field and
   `unityMCP` is unavailable. Then: change only the value, keep the key and indentation,
   never touch a line containing `fileID:` or `guid:`, never add/remove documents,
   never reorder documents, and do not edit `.meta` files at all.
3. Always read back the result (`unity-parser` or `unityMCP`) after a hand-edit.

`unityMCP` needs the Editor open with the bridge running
(`Window > MCP for Unity`, HTTP on `http://127.0.0.1:8080`; turn on "Auto-Start on Editor Load"
there). When the bridge is down, the server shows as `failed` in `/mcps` — say so instead of
falling back to YAML surgery on a prefab or scene. After starting the bridge, `/reload` so
OpenCode reconnects.

## Git

Before and after any mutation, `git diff --stat` is the cheapest sanity check: a one-value
change should stay a one-line diff. Unity rewrites whole `.meta` files and can reserialize
touched assets, so a suspiciously large diff usually means the file was opened and saved by
the Editor rather than edited.
