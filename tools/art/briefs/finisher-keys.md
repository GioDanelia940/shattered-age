# Brief: key poses for Ren's combo finisher (for ChatGPT)

Five stills of Ren, one per message, for the third hit of her sword combo. PixelLab will animate between them, so each
still must match her design and size exactly. The motion is designed in `tools/art/spin_sketch.py`; the pose guides
are `Logs/art-tests/attack-sketch/finisher-guides/pose-<n>.png` (regenerate them with
`python tools/art/spin_sketch.py`). Pose 1 is hit 2's last frame, already drawn (`Logs/art-tests/anim-test/key-high.png`:
the sword raised back over her shoulder). Pose 2 (the blade level behind her) is left to PixelLab's in-betweens.

After the stills: background removed and scaled to the attack base (82%, feet on the base's floor row), then PixelLab
animates 1 -> 3 -> 4 -> 5 -> 6 -> 7 with both ends of each piece pinned.

## First message (once)

Attach: `docs/design/story/concept/protagonist-master-reference-v2.png`, `docs/design/story/concept/protagonist-primary-view.png`, `docs/design/story/concept/ren-longsword.png`.

> I need five separate still images of this character (Ren, the master reference attached) holding her longsword (the sword sheet attached), each in one key pose of a sword attack. They become key frames for a 2D side-scroller animation, so every image must follow these rules exactly:
> - Same character, same outfit, colours and proportions as the reference. Her tunic stays closed over her stomach.
> - The same longsword in every image, the whole sword visible.
> - Full body, head to boots, nothing cropped. She fills about two thirds of the image height, centred, with room around her for the sword.
> - Camera: a straight side-on view at her waist height, like a side-scrolling game. No tilt, no perspective from above or below, no close-up.
> - She stands on an invisible flat floor: both boots at the same height whenever both are down.
> - Background: one flat, uniform dark grey (#1E2130). No gradient, no texture, no floor, no shadow.
> - No motion lines, smears, sparks, dust or glow. Just her and the sword, frozen in the pose.
> - Square image.
> Left and right below mean the left and right of the picture unless I say "her left" or "her right". I'll send one pose per message, each with a stick-figure guide: follow the guide's pose, and the description where they differ.
>
> The attack: after a rising two-handed slash that ends with the sword raised back over her shoulder, the blade carries on round and drops behind her shoulder, she lets go with her right hand, and the sword's weight swings her through one full turn to her left, the blade sweeping a full flat circle at chest height, until it slows to a stop behind her. It is loose and flowing, driven by her hips, not stiff.

## Pose 3: the sword behind her shoulder, right hand letting go (guide: pose-3.png)

> Pose 3. Side view, she still faces right, her hips just starting to turn away from the viewer, knees beginning to bend. Her left hand (the far one) holds the sword at the pommel end, up beside her far shoulder at head height, elbow bent. The blade hangs back and down behind her shoulders, pointing down and to the left at about 45 degrees, its tip behind her back near hip height. Her right hand has just let go of the grip and opens in front of her chest.

## Pose 4: turned away, the blade swinging toward us (guide: pose-4.png)

> Pose 4. She has turned away from the viewer: we see her from behind and a little from her left, her back and cloak toward us, her head turned to the left of the picture. Knees bent, low. Her left arm reaches out toward the viewer and to the left, holding the sword at the pommel end, and the blade swings round low, pointing toward the viewer (foreshortened). Her right arm is out to the right for balance. Her cloak and ponytail fly out to the left, trailing the turn.

## Pose 5: the hit, facing us (guide: pose-5.png)

> Pose 5. She now faces the viewer (front view), in a wide, low stance with bent knees, her body leaning to the left of the picture, against the pull of the sword. Her left arm (on the right of the picture) is extended out to the right at chest height, loose at the elbow, holding the sword at the pommel end; the blade extends straight out to the right, level, its whole length visible. Her right arm (on the left of the picture) is thrown out to the left and down for balance, hand open. Her cloak and ponytail swing out to the right, trailing the turn.

## Pose 6: the blade passing behind her (guide: pose-6.png)

> Pose 6. She still faces the viewer, beginning to turn toward the right, knees bent. The sword has swung round behind her: her left arm reaches back behind her left side (the right of the picture), and the blade is behind her body, pointing away from the viewer; only the hilt and part of the blade show beside her hip. Her right arm is out to the left, starting to come back in. Cloak and ponytail still swinging.

## Pose 7: settled (guide: pose-7.png)

> Pose 7. Side view, she faces right again, balanced, knees slightly bent, the momentum spent and her body relaxed. Her left arm is extended back behind her at chest height, holding the sword at the pommel end, and the blade continues straight back to the left, nearly level, slightly down. Her right hand rests in front of her stomach, ready to take the grip again. The cloak settling.
