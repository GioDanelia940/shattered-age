---
name: metroidvania-design
description: Game design for Shattered Age as a metroidvania. Covers abilities and how they gate the world, lock-and-key structure, area and room layout, the main path versus optional content, backtracking and shortcuts, save points, the map, enemy roles and bosses, pacing, rewards and secrets, plus level-design numbers derived from the movement settings. Use for design discussions, when proposing or reviewing abilities, enemies, areas or rooms, when planning progression, and when writing the design docs in docs/design/.
---

# Metroidvania design

## Ground rules

- **The user owns the design.** Offer 2–3 options with trade-offs and a recommendation. Never present an ability list, story, world or enemy roster as settled until the user has chosen it. Record each choice in `docs/design/`.
- **Keep it original.** Use the genre's patterns, but don't lift signature abilities, characters, place names, layouts or story beats from existing games.
- **Design with numbers the code can check.** Geometry follows the movement numbers below, and a proposal names the abilities the player has at that point.
- **Implementation goes through other skills:** `architecture`, `new-enemy`, the future `new-ability`, and `new-room` once the room system exists.

## Design docs (`docs/design/`)

Create each file when the topic first comes up, not all at once.

| File | Holds |
|---|---|
| `pillars.md` | 3–5 pillars: the fantasy, the feel, what the game is not |
| `abilities.md` | One entry per ability (template below), in the order the player gets them |
| `world.md` | Areas, how they connect, and the gating table: which ability opens which lock, where |
| `enemies.md` | Roster: role, behaviour, where it appears, health in hits, damage |
| `metrics.md` | The level-design numbers below, recomputed whenever movement tuning changes |

## Lock and key

- **Abilities are keys; obstacles are locks.** A good ability:
  - opens at least 2–3 kinds of lock across the world;
  - stays useful in movement or combat everywhere afterwards, not as a single-use key;
  - makes old areas play differently, with new routes, shortcuts and secrets.
- **Kinds of lock:**
  - hard locks, where an ability is required;
  - soft locks, gated by difficulty or knowledge;
  - one-way paths (drops, collapsing floors, doors that only open from one side), which build loops and control sequence;
  - event locks (a boss, a switch).
- **Make locks readable.** Each ability's locks share one visual language, so players remember them and come back.
- **Gating table** (`world.md`): for each area, list what's needed to enter it, to finish it, and to reach each optional pocket.
- **No softlocks.** A softlock is a state the player can't get out of. Every one-way path must lead somewhere the player can leave with the abilities they have, and every area must have a route back to a save point.
- **Sequence breaking:** decide per ability whether skilled early access is allowed. Plan the breaks you allow; block the ones that break progression.

## Abilities

- **Kinds:** traversal (vertical, horizontal, environmental), combat (new attacks and their directions), and utility (map, revealing secrets).
- **Order:** early abilities should make moving more fun, and later ones combine with earlier ones. Avoid two abilities that open the same locks. Aim for roughly one major ability per area, with minor upgrades (health, damage) between.
- **Teaching:** introduce each ability in a safe room where using it is the only way out. Test it shortly after, then combine it with earlier abilities later.
- **Already built:** run, variable jump, coyote time, jump buffer, and a directional melee attack (forward; up; down while airborne).
- **Template** for `abilities.md`:
  ```
  ## <Name>: <one-line verb, what the button does>
  - Input: <Gameplay action: Dash, Interact, ...>
  - Numbers: <distance, height, duration, cooldown; these become a settings asset>
  - Opens: <lock types and where>
  - Combat use: <how it helps in fights>
  - Combos: <with earlier abilities, and the new reach that creates (update metrics.md)>
  - Taught in: <room/area, how>
  - Feedback: <animation, effect, sound>
  ```

## World and rooms

- **Structure:** a hub with spokes and loops. Each area has:
  - its own look, music, enemy set and hazard;
  - at least one entrance and a main path;
  - one major reward (an ability or a boss) and optional pockets;
  - at least one shortcut that loops back to a known place and opens from the far side.
- **Backtracking should be quick and pay off.** Shortcuts shrink return trips, new abilities reveal new paths in old areas, and fast travel arrives later.
- **Every room has a purpose:** traversal challenge, fight, rest or save point, secret, connector, or landmark. Landmarks are memorable rooms that help players navigate.
- **Every dead end gives something:** an upgrade, a fragment, currency, lore, or a map piece.
- **Save points:** at hubs, before bosses, and spaced so that dying costs a couple of minutes at most. Decide the death penalty explicitly. Right now the player respawns at the start; checkpoints are planned.
- **Map:** decide early whether rooms snap to a grid of map cells. A grid lets the map be built automatically from room bounds. This is also an architecture choice for the room system (D6).

## Level-design numbers

These come from the tuned assets as of 2026-11-21; the run figures were updated on 2026-11-29, when the run slowed from 9 to 7.2 units/s. Recompute them when movement settings change.
- **Body:** about 2 units tall (collider 1.9 × 0.8), pivot at the feet. Corridors need at least 2.5 units of headroom; the sandbox's low ceiling uses 2.6.
- **Run:** 7.2 units/s. One screen width takes about 3.5 s. Sprint (an unlock) is ×1.5, 10.8 units/s; walk is 2.
- **Full jump:** set to 3.2 units high, but the real apex is about 3.0 with 0.02 s physics steps. The apex comes after 0.38 s, with about 0.66 s in the air on flat ground. At top speed it carries about **4.8 units horizontally** (about 7.1 from a sprint).
  - gaps ≤ 3.5 are comfortable;
  - 4–4.8 is a challenge;
  - wider needs a new ability.
  - Landing 2.5 units higher shortens the carry to about 3.6.
- **With dash** (5 units in 0.18 s, one per jump): a jump plus a dash at the top carries about 8.2 units, so gaps up to 7 are comfortable and 8 is a challenge. A ground dash and then a jump carries about 9.8. (Estimates scaled from the 9 units/s figures; measure before building rooms.)
- **With double jump** (full height): about 6 units of total height, so ledges up to 5.5 are reachable.
- **With wall jump:** any wall can be climbed. Two facing walls about 3 apart are fast (about 3 units per kick); a single wall is slower (over 7 units in 4 s). Sticking is automatic, so any vertical Ground surface the player touches in the air grabs them; leave a gap if a ledge face shouldn't.
- **Ledges:** ≤ 2.5 high is comfortable (the sandbox staircase); about 3 needs an almost-full jump; above about 3 is unreachable without a new ability.
- **Slopes:** up to 50 degrees are walked on (stairs are drawn over a straight ramp collider); her run speed is measured along the slope, so a 45-degree flight covers 0.71 of the usual ground per second. Steeper is a wall she slides off. Over a crest, down a slope or down a step of up to 0.35 she stays on the ground; a bigger drop is a ledge. Try them in `TestingGround_Slopes`.
- **Short hop:** a quick tap gives roughly 0.8–1.3 units.
- **Falling:** caps at 24 units/s after about 3.6 units of fall.
- **Forgiveness:** coyote time 0.1 s and jump buffer 0.12 s.
- **Attack:** 0.3 s in total.
  - forward: reaches about 1.85 units ahead, covering 0.45–1.55 above the feet;
  - up: covers 1.75–3.15 above the feet;
  - down (airborne only): covers 1.2 below to 0.1 above the feet, 1.3 wide.
  - Each hit deals 1 damage. Enemy health is counted in hits.
- **Camera view:** 14 units tall and about 25 wide (16:9), framed 1.5 units above the player.
- **Formulas**, from `PlayerMovementSettings`:
  - g = 2·jumpHeight / timeToJumpApex²
  - takeoff speed = g · timeToJumpApex
  - fall gravity = g · fallGravityMultiplier
  - time to fall a height h = √(2h / fall gravity)
  - horizontal carry = maxRunSpeed · airtime
  - For exact figures, simulate in 0.02 s steps (the controller applies the jump cut, then physics integrates), or measure in play mode with the `verify` skill.

## Enemies and bosses

- **One clear idea per enemy.** Common roles:
  - walker: ground pressure (the Crawler);
  - flyer: a vertical threat;
  - shooter: ranged pressure that forces movement;
  - charger: a telegraphed lunge;
  - armoured: only hurt from one direction, rewarding the up or down attack;
  - area denial: hazard-like.
- **Fair threats:** every attack is telegraphed (a windup of about 0.3–0.6 s, one consistent visual language). Every enemy can be countered with the abilities the player has where it appears.
- **Encounters:** introduce each enemy alone and safely, then combine two roles, and use the room's geometry.
- **Health in hits:** fodder 1–3, mid-tier 4–8. Keep fights short. Contact damage is the baseline threat, and the player's invulnerability window (about 1 s) prevents repeated hits.
- **Bosses:** test the newest ability; 2–3 phases with learnable patterns; a save point right before, and a fast retry.

## Pacing and rewards

- Alternate tension with rest: safe rooms, vistas, save points.
- Difficulty climbs within each area and resets slightly at the next.
- Optional challenge rooms reward skilled players.
- Hint at secrets subtly but consistently (for example, cracked walls). They should feel discoverable, not random.

## Checking a design proposal

- [ ] Does each new ability open at least 2 kinds of lock, stay useful, and get taught safely?
- [ ] Is the gating table updated, and is there no possible softlock (each one-way path has a way out, each area a way back to a save)?
- [ ] Does every room have a purpose, and every dead end a reward?
- [ ] Are return trips short, and are save points spaced so that dying costs little?
- [ ] Are new enemies readable, telegraphed and counterable at that point in the game?
- [ ] Do gaps, heights and corridors respect the numbers above for the abilities available there?
- [ ] Is it original rather than a copy of a known game's ability, place or layout?
- [ ] Has the user's decision been recorded in `docs/design/`?
