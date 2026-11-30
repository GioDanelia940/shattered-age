---
name: feedback-flat-floors
description: Floors and every walkable surface are flat side-view (straight, level top edge, cross-section below); never perspective/3D floors
metadata:
  type: feedback
---

Every floor, ground and platform is drawn in pure side view: a straight, level top edge where she walks, with the ground's cross-section (slab fronts, earth, stone) below it. Never a perspective floor that shows its top surface receding into depth.

**Why:** the user, 2026-11-30, after the training yard shipped with a perspective flagstone courtyard: "we don't have beat em up, we shouldn't have 3 dimensional floors it should be straight surfaces always". A floor with depth reads as a beat 'em up, where characters move in and out of the screen; this is a side-scroller.

**How to apply:** in PixelLab prompts for ground, say side view at eye level, a perfectly straight level top edge, no top surface visible, no perspective. Check concepts for perspective floors before converting them (ChatGPT concepts often draw them, like the yard's). Her feet stand on the top edge (y = 0); props behind her stand on the same line. Related: [[project-art-plan-pixel-then-redraw]].
