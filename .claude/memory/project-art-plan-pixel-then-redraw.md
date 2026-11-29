---
name: project-art-plan-pixel-then-redraw
description: Art plan (2026-11-29) - build the whole game in PixelLab pixel art, redraw every asset hand-drawn with GPT Image at the end; both styles ship with an in-game switch
metadata:
  type: project
---

The user's plan (2026-11-29): the whole game is made in PixelLab pixel art first. Once everything is finished and every asset exists, all of it is redrawn as hand-drawn 2D sprites with GPT Image. The target look is `docs/design/story/concept/protagonist-hand-drawn.png`. Both styles ship: players can switch to pixel art in the settings (D18, proposed: Sprite Library per style, one set of clips keyed on Sprite Resolver labels). So the pixel art is final quality, not a placeholder.

**Why:** GPT Image costs more per try, so trial and error happens in cheap pixel art, and the redraw happens once against a known asset list.

**How to apply:** Keep the redraw cheap while building:
- gameplay in units, not pixels;
- every animation as a manifest clip (name, frame count, fps, pivot at the feet), so redrawn frames drop in without code changes;
- colliders that can be measured again from new art.

Don't tie code to pixel-art specifics beyond D17's camera and import settings. Recommend testing the GPT Image redraw on one clip early: frame-to-frame consistency is the risk, and it's why the user picked pixel art for production. Art and story stay team decisions ([[project-team-decides-art-story]]); see [[project-roadmap]].
