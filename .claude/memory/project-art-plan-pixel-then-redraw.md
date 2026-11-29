---
name: project-art-plan-pixel-then-redraw
description: Art plan (2026-11-29) - ChatGPT draws stills only (4K character sheet is the reference); animation comes from those stills via a motion tool (PixelLab animator); PixelLab's own drawings are legacy
metadata:
  type: project
---

First plan (2026-11-29): the whole game in PixelLab pixel art, then everything redrawn hand-drawn with GPT Image at the end. Both styles ship with an in-game switch (D18, proposed). The target hand-drawn look is `docs/design/story/concept/protagonist-hand-drawn.png`.

**Changed the same day:** the user moved the art to ChatGPT (GPT Image). PixelLab's own drawings read cartoony and childish, off the game's tone. The hero also looked like two characters: her movement clips were PixelLab's redraw of the concept sheet, while the combo was ChatGPT's drawing converted to pixels.

**Why:** ChatGPT's drawings match the tone (Blasphemous and Tevi as the bar). One drawing has to stand behind every clip of a character, or switching clips changes who she is.

**How to apply:**
- Make every clip of a character from the same ChatGPT source, never mixing in PixelLab redraws.
- Ask the user before reaching for PixelLab again.
- Then decided (same day): the user generates in ChatGPT, and everything PixelLab made is legacy, to be replaced. Don't scale or style new hand-drawn art to match the pixel art. The first hand-drawn clip (the human idle) is in: `HandDrawn/Human/`, 233 px per unit, `HandDrawnArtImporter`. Still open: the camera and resolution for hand-drawn art (the pixel-perfect camera of D17 shrinks her to 96 px), and whether D18's pixel/hand-drawn switch still ships.
- Then (same day, after ChatGPT's own animation packages fell apart: frames redrawn from scratch drift, crops cut her off, scale differs per sheet, one-legged run): ChatGPT is for stills only. A 4K ChatGPT character sheet is the reference going forward. Animation is made from approved stills with a motion tool (PixelLab's animator from a ChatGPT frame, maybe with ChatGPT key poses pinned first and last; rigging as the fallback). Don't ask ChatGPT for frame sequences.
- Either way, gameplay stays in units, and clips stay manifest data with the pivot at the feet, so the art can be swapped.
- Art and story stay team decisions ([[project-team-decides-art-story]]); see [[project-roadmap]].
