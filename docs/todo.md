# To do

The user's queue, newest requests at the bottom of each list. Design decisions are the user's; where a choice is still
open, it says so. Move an item to its design doc when it's built.

## Next (the user, 2026-12-01)

1. ~~**Downward air attack that bounces off enemies**~~ Built 2026-12-02 (`weapons.md`, Down (air)): one timed slash under her feet, facing the camera, bouncing off what it hits. The notes below are kept for reference.
   ("crucial for a good metroidvania"). Down + Attack in the air: a
   downward slash whose hit below her bounces her up, so she can chain bounces and cross hazards.
   - The bounce already exists for the spear's down thrust (`WeaponDefinition.downHitBounces`, `bounceHeight`,
     `PlayerCombat.TryBounce`); turn it on for the sword.
   - New clip: the slash drawn below her feet. Today's `sword_down` swings at chest height while its hit area is below
     her (docs/design/weapons.md).
2. **Two-hit air combo**: a normal two-hit combo in mid-air, instead of the three hits sketched in weapons.md. New clips,
   hit areas measured on them (as for the ground combo).
3. **Air block: a short, tight parry instead of a held block.**
   - Now: she can jump while guarding, and the guard stays up in the air (`PlayerGuard` doesn't check the ground).
   - Jumping while guarding: either not allowed at all, or allowed but it drops the guard, which she raises again by
     pressing Parry. **Open: the user's call.** Claude's suggestion: allow the jump and drop the guard, so guarding never
     roots her in place.
   - In the air, Parry is a few frames of parry, not a held block: a perfect-block window that's much tighter to nail
     than on the ground (the ground window is 0.15 s, plus 0.05 for the sword). Needs a short clip (a quick air
     deflection) and a cooldown so it can't be mashed. Numbers to set with the user.
4. **Dash: shorter and slower.** Now 5 units in 0.18 s (about 28 units/s; `Settings/Player/PlayerDashSettings.asset`).
   A starting point to try: about 3 units in 0.25 s (12 units/s). Check the dash clip's length and the dash rooms' gaps
   (docs/design/testing-ground.md), which were sized for the long dash.

## Also open

- The air up attack borrows the ground fan's clip, so it hits while she's still drawing. It needs its own clip (could
  come with the air combo).
- The yard's haze is at 10% on trial (the user, 2026-12-01).
- `main`'s upstream on GitHub shows as gone; nothing has been pushed. Check the remote before the next push.
