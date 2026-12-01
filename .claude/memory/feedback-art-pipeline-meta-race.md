---
name: feedback-art-pipeline-meta-race
description: "Running build_character_frames.py with the editor open can make Unity delete frames' .meta files mid-write; check git status for deleted .meta and restore them"
metadata:
  node_type: memory
  type: feedback
  originSessionId: d31fd6f8-6ec1-4baf-9211-2f743a9736dc
  modified: 2026-12-01T13:03:29.885Z
---

`tools/art/build_character_frames.py` rewrites every clip's frames. With the editor open, Unity can refresh while it's
writing, see frames briefly gone and delete their `.meta` files; then the rebuild logs "Missing sprite" and "A meta
data file exists but its asset can't be found". On 2026-12-02 it hit `sword_guard` frames 01-07 (the PNGs were fine
and unchanged).

**Why:** new `.meta` files would get new GUIDs, churning the repo and breaking anything that pointed at the old ones.

**How to apply:** after running the pipeline, check `git status -- Assets/_Project/Art` for ` D ...png.meta` before
rebuilding; restore them with `git checkout -- <those .meta files>`, refresh the AssetDatabase, then rebuild. Related:
[[feedback-live-check-guard]].
