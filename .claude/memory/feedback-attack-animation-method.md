---
name: feedback-attack-animation-method
description: "How Ren's best attack animation was made (PixMiniMax chain, momentum prompt, unpinned end) and which methods failed"
metadata:
  node_type: memory
  type: feedback
  originSessionId: d31fd6f8-6ec1-4baf-9211-2f743a9736dc
  modified: 2026-11-30T16:49:19.873Z
---

The user's best attack so far (2026-11-30) is the finisher take `hit3_backhand` (PixMiniMax job ff7ac5a2-9919-48f2-865d-902319eade2b, recovery 8a531131-744f-4b72-a1f2-e7af782c9ed3; listed in `tools/art/hero.json` attack_takes). The user said to remember how it was done and reuse it.

The method:
- `animate_image_pixminimax`, 256 canvas, 12-16 frames, from the attack base (her at 82%, so the raised sword fits).
- Chain the clips: each starts on the previous clip's cleaned last frame (a key), so the look and the pose carry over.
- The prompt describes the motion physically (the sword's weight leads, momentum carries it, her body follows loosely, follow-through, slows on its own), plus "tunic closed over her stomach; no sparks, no dust, no ground drawn".
- Don't pin the last frame when the move needs follow-through. Bring her back with a separate short recovery, both ends pinned, to the guard key.
- Try two seeds side by side; recolour orange smears to the peach of the others at import.
- A swing's direction: say it in picture terms (from the right of the picture to the left) and tie its start to something natural, like the draw itself starting the fan ("her right hand draws from her left hip, so the blade comes out on the right of the picture... one single sweep, no other swing"). Asking it to "carry the sword across her body first" made it swing twice (up attack, 2026-11-30).
- No sparks or dust at her feet, in any attack (the user, 2026-11-30: "how do feet spark"). The animator draws them anyway: give every attack clip `floor_dust` in tools/art/hero.json, and hand-placed `erase_boxes` for dust the colour of her boots.

Guards and other held poses (2026-11-30, her guard):
- A guard keeps the sword close to her, between her and the enemy. A blade held out and down toward the enemy reads as a plunge attack (the user rejected it).
- The user picked the high cross-armed guard from her drawn two-handed guard (job 0424d16c frame 8), even though it turns her chest toward the camera. They had asked for her more sideways; the side-on takes started from the combo's wind-up frame, and they still preferred the frontal one.
- Generate the pose once, unpinned, and let the user pick a frame. Then make every clip from that frame (the hold loop, block, parry) with both ends pinned to it, so each returns to the guard.
- On impact frames the animator draws the enemy's blow as a big arc: erase it with `erase_boxes`.
- A white slash with a warm edge gets eaten by `sparks_anywhere`. Turn it off for clips that draw no sparks.

What the user praised (the whole PixMiniMax combo, hits 1-3): fluid body animation, the cloak and hair flowing with her body. That organic motion is what PixMiniMax does best; keep it.

What failed:
- **Never use `animate_with_skeleton_v3` (skeleton-posed animation) for Ren again** (the user, 2026-11-30: "beyond bad, never go with this again"). Posed from the 3D sketch, it gave exact poses but "the character is lost" (generic look, stiff) and the sword vanished when foreshortened.
- Pinning the end to the guard: the swing stops halfway.
- Asking in text for a hand swap or an exact path: it goes back to two hands and its own path.
- ChatGPT animates badly, though its stills are good.

**Why:** about 20 PixelLab tries went into this one move; only this recipe kept her look and real momentum.

**How to apply:** for any new attack, start with this recipe. Use the polygon sketches (`tools/art/attack_sketch.py`, `spin_sketch.py`) only to agree on the motion with the user, not as generation input. Related: [[project-art-plan-pixel-then-redraw]].
