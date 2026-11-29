---
description: Compare two Unity prefabs/scenes, or a variant against its base — args: [pathA] [pathB?]
---

Load the `unity-yaml` skill.

If only one argument is given, treat it as a prefab variant: parse it with
`preset: "compact"`; the output already contains `variant_of:` and `# $` / `# +` / `# -`
markers describing what differs from the base prefab.

If two arguments are given, parse both with `preset: "compact"` and diff them.
Report only:

- hierarchy changes (GameObjects added, removed, reparented)
- components added or removed per GameObject
- changed serialized field values

Ignore default transforms and internal Unity fields. Summarize; do not dump both outputs.
