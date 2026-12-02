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
2. ~~**Two-hit air combo**~~ Built 2026-12-02 (`weapons.md`, Air 1 and 2): two slashes from take E. The combo cuts
   her jump; she nearly hangs while it swings (2% of her speed, 1% of her fall speed), then carries on at 90% of her speed;
   one per jump
   (landing, a wall, a double jump or a down-slash bounce gives it back; a bounce counts as a fresh jump and also gives
   back the double jump and the air dash, the user, 2026-12-02). A double jump gives it back too (the user, 2026-12-02:
   "it refreshes of course").
3. **Air block: a short, tight parry instead of a held block.**
   - Now: she can jump while guarding, and the guard stays up in the air (`PlayerGuard` doesn't check the ground).
   - Jumping while guarding: either not allowed at all, or allowed but it drops the guard, which she raises again by
     pressing Parry. **Open: the user's call.** Claude's suggestion: allow the jump and drop the guard, so guarding never
     roots her in place.
   - In the air, Parry is a few frames of parry, not a held block: a perfect-block window that's much tighter to nail
     than on the ground (the ground window is 0.15 s, plus 0.05 for the sword). Needs a short clip (a quick air
     deflection) and a cooldown so it can't be mashed. Numbers to set with the user.
4. ~~**Dash: shorter and slower.**~~ Done 2026-12-02 (the user: 20% shorter and 20% slower, then 20% slower again and
   a longer cooldown): 4 units at about 18 units/s (0.225 s), 0.8 s cooldown (`abilities.md`). The dash room's pits (7 and 8 units) stay: a running jump plus a dash
   carries about 8.8.
5. **Sprint is off** (the user, 2026-12-02: "we might archive that feature"). **Open: archive it or bring it back.**

6. **Parry: do we need it?** (the user, 2026-12-02: "we need to think about parry and if we even need it ... remove it
   for now, we might have unlockable skill with perfect guard + attack"). **Off for now**: the perfect block
   (`PlayerGuardSettings.perfectBlock`, off; the tests keep it on, so the mechanic stays covered). Holding Parry (L)
   still blocks; a well-timed press is an ordinary block, and a blocked shot breaks instead of flying back. The code
   stays (`PlayerGuard`, the attackers' `IParryable`, the sword's wider window), ready for whatever comes back.
   - **Idea: an unlockable skill**, a perfect guard followed by an attack: a counter. **Open: the user's call** (what
     unlocks it, what the counter does, whether the plain perfect block comes back with it).
   - **The parry clip is wrong** (`sword_parry`): it draws another character, short hair and a different face. Redraw
     it, from her approved drawing, if parry or the counter comes back.
   - Item 3 (the air parry) waits on this.

## The charged attack's numbers (2026-12-02)

The charged attack is the overhead slash now, and the crouch attack is slower (both in `docs/design/weapons.md`). Open,
**the user's call after playing it**: whether the charged attack's numbers change too (3 damage, 3 posture, the 0.6 s
charge). Its clip ends in a deep lunge and cuts to standing; a short recovery back to her stance would smooth it, if
the cut shows.

## Balance later

- **The down slash is overpowered** (the user, 2026-12-02: "beyond overpowered", it feels broken so far; keep it for
  now, balance later). Why it may be too strong, as it stands: every slash that lands bounces her and deals full
  damage, with no limit on bounces before she lands, so she can pogo on an enemy indefinitely and stay out of reach;
  the box is wide (2.35 units); and at her fall speed the 0.08 s hit covers about 2 units of drop, so the timing is
  more forgiving than it looks. Knobs, for the user to pick from when balancing:
  - less damage (or none) on a bounce hit, or posture only;
  - a limit on bounces before she touches the ground, or a smaller bounce after each one;
  - a narrower box (the crescent's core under her feet) or a shorter hit;
  - a short pause before she can slash again after a bounce;
  - enemies that punish it (spikes on top, shots upward) rather than changing the move.
  Numbers: `WeaponPresets.SwordAirDown`, `bounceHeight` on the sword asset.

## Also open

- **Saving, menus and the HUD (built 2026-12-02, D25, `core-loop.md`):** a load puts her at her last rest point
  (Claude's default; the user's call to change). The title, pause menu and HUD are placeholder looks, to refine (the
  portrait is cut from her idle frame). Real keys and a gamepad in the new menus are still to try by hand.

- The air up attack borrows the ground fan's clip, so it hits while she's still drawing. It needs its own clip (could
  come with the air combo).
- The yard's haze is at 10% on trial (the user, 2026-12-01).
- `main`'s upstream on GitHub shows as gone; nothing has been pushed. Check the remote before the next push.
