---
description: Find Unity assets by name — args [search] [prefab|unity|asset|all?]
---

Load the `unity-yaml` skill.

Search term: `$1`. Asset type filter: `$2` — if that is empty, use `all`.

Call `list_unity_assets` (server `unity-parser`) with
`directory: "D:/Projects/ExtrudorControlPanel/Unity/ExtrudorControlPanel/Assets"`,
`search: "$1"`, `type: <filter>`. Add `exact: true` when the term looks like a complete
asset name, otherwise leave it off so substrings match.

Return the matching paths relative to `Assets/`, ready to pass to `/unity-parse`.
