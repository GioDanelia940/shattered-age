# Core loop

Currency, death, healing, rest points and enemy respawning. The user decided the rules on 2026-11-26, including three proposals of mine they accepted. Numbers marked *starting value* are tuning defaults; they go into settings assets and get tuned by playing.

Built in the testing ground on 2026-11-26. Tune healing in `Settings/Player/PlayerHealingSettings.asset`. A Crawler gives 10 currency (`CurrencyReward` on its prefab). Healing only starts on the ground.

## Currency (decided)

- **One resource** serves as both currency and exp. It's earned from enemies and found in the world, and spent at shops and on upgrades (both come later).
- Its name is open.

## Death (decided: drop and recover)

- Everything the player carries drops where they died, as a marker.
- Touching the marker gives it all back.
- Dying again before reaching it loses it for good: the new death's marker replaces the old one.
- If the death happens somewhere unreachable (a pit, a hazard), the marker goes to the last safe ground instead.
- Otherwise, dying works like resting at the last rest point. The player comes back there with full health and full heal charges, and regular enemies come back. This is the genre's usual rule, and it keeps "only when resting" from leaving rooms empty after a death.

## Healing (decided: charges refilled at rest points)

- The player has a few heal charges. Using one takes a moment, during which the player can't move or attack.
- Charges refill only at rest points (and on death, which counts as a rest). Upgrades add charges later.
- *Starting values:* 2 charges; each heals 2 of the player's 5 HP; using one takes 0.8 s.
- Getting hit while healing cancels it without spending the charge.
- A new Heal input, on Q on the keyboard and the left shoulder button on a gamepad.

## Rest points (decided)

- Interact to rest. Resting:
  - refills health and heal charges;
  - sets this rest point as the respawn;
  - brings back defeated regular enemies everywhere (bosses stay dead).
- Resting saves the campaign at once (D25), and a load puts her back here.

## Enemies coming back (decided: only when resting)

- Defeated regular enemies stay dead when the player leaves and re-enters a room, until the player rests.
- The game remembers defeated enemies per room by a stable id (D8's `PersistentId`).
- Bosses never come back.

## Saving (decided 2026-12-02, D25)

The user: "3 character saves, we won't have saves at any moment ... 1 save slot will be entire progression ... what you do is pretty much always latest on 1 save, another save could be used for new campaign".
- **Three slots,** each one whole campaign. The title menu: Start, then the slots; an empty slot starts a new campaign, a filled one continues it. A filled slot can be erased, after a confirmation.
- **Always the latest:** the game saves by itself as she plays (rests, deaths, unlocks at once; currency within two seconds; on quitting). No quicksave, no loading an earlier moment.
- **Loading puts her at her last rest point** (Claude's default, as in Hollow Knight): refilled, with regular enemies back, carrying what she carried. Open for the user to change.
- **Pause menu:** Resume, Quit to title, Quit game.
- **HUD** (placeholder look, to refine): her portrait, a health bar, a guard bar, heal charges and currency.
