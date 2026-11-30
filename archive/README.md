# Archive

Art and tools we stopped using, kept for reference. Nothing here is in the game or used by the pipeline. Dropped
designs live in `docs/archive/`.

- `art/hero-pixel-frames/`: the first Ren, pixel art drawn by PixelLab on its own (2026-11-28/29), replaced by the
  clips animated from the user's ChatGPT drawing.
- `art/hero-chatgpt-sheets/`: the ChatGPT frame sheets of 2026-11-29 (idle, run, sprint). ChatGPT redraws every
  frame, so she drifted between frames; replaced by PixelLab's animator run from one drawing. The `retired_clips` in
  `tools/art/hero.json` still point here.
- `tools/`: `spin_skeleton.py` posed the finisher for PixelLab's skeleton tool, which the user banned for Ren ("the
  character is lost"). `briefs/finisher-keys.md` was a ChatGPT brief for the finisher's key poses, never used.
- `drafts/` (only on the machine that made them, not in the repo): every PixelLab take, test and preview, and the
  screenshots from checks, moved out of `Logs/` on 2026-12-01. Rejected takes are also listed by job id in the
  manifests (`attack_takes`, `takes`), and PixelLab can download them again.

The good ones stayed out of the archive: the key frames new art is generated from are in `tools/art/keys/`, and the
takes the user liked but didn't use are in `tools/art/candidates/`.
