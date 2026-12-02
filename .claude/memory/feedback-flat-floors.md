---
name: feedback-flat-floors
description: Walkable surfaces are pure side view (a 2D edge her feet sit on, no depth plane like a beat 'em up); slopes and stairs are fine and should be walkable
metadata:
  type: feedback
---

Every floor, ground, platform, slope and stair is drawn in pure side view: the walkable surface is a 2D edge her feet sit on, with the ground's cross-section (slab fronts, earth, stone) below it. Never a perspective floor that shows its top surface receding into depth, where characters could move in and out of the screen.

Slopes and stairs are welcome and should be walkable (the user, 2026-12-02: "we should be able to walk on slopes, what I meant is that every surface should be more or less 2d so her feet fits properly"). The rule is about depth, not about level.

**Why:** the user, 2026-11-30, after the training yard shipped with a perspective flagstone courtyard: "we don't have beat em up, we shouldn't have 3 dimensional floors it should be straight surfaces always". I first read that as "level only" and told them stairs broke the rule; they corrected it on 2026-12-02.

**How to apply:** in PixelLab prompts for ground, say side view at eye level, no top surface visible, no perspective; a slope or stair is a side-view edge too. Check concepts for perspective floors before converting them (ChatGPT concepts often draw them, like the yard's). Her feet stand on the edge; props behind her stand on the same line. Related: [[project-art-plan-pixel-then-redraw]].
