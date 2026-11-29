---
description: Parse a Unity prefab/scene/asset into compact Inspector-like YAML
---

Load the `unity-yaml` skill.

Call `parse_unity_file` (server `unity-parser`) with `filePath: "$ARGUMENTS"` and
`config: { preset: "compact" }`.

If the file is a `.unity` scene, first run it with `preset: "minimal"` and a component
blacklist to get the hierarchy overview, then ask which subtree/component to drill into.

Return the parsed output as-is; do not read the raw file.
