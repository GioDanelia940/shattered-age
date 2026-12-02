# Systems map

Modules, what each owns, what each may depend on, and their public surface. Update this file whenever a module gains a type, an event or a status change. Decisions referenced (D1–D12) are in `docs/architecture/decisions.md`.

## Dependency rules

```
UI, Audio ──(read only)──▶ Player, Enemies, World, Combat, Core
Player  ──▶ Combat ──▶ Core
Enemies ──▶ Combat
World   ──▶ Combat
every runtime module ──▶ Core
DebugTools (dev builds only), Editor tools, Tests ──▶ anything
```

- Combat knows nothing about Player, Enemies or World.
- Nothing depends on Player except UI and Audio (read only). Others reach the player through layers, physics queries and event channels.
- Enemies find the player with physics queries on the Player layer, never through Player types.
- UI and Audio observe (events, `GameSession`) and change gameplay only through event channels (pause, menu choices).
- All of this is one assembly for now (D10), so the compiler doesn't enforce it. Review does.

## Modules

### Core (built: rooms, session, saving, the game's flow, channels, persistent ids)
`Scripts/Core/`, `ShatteredAge.Core`
- `EventChannel` (no payload) and `EventChannel<T>` (base `EventChannelBase`): channel assets (D7). Event `Raised`, `Raise(...)`. All listeners are dropped at `SubsystemRegistration`. For a payload, make a sealed subclass per type. Assets: `Settings/Events/RoomTransitions.asset`, `Settings/Events/Rested.asset` (an `EventChannel` the session raises on every rest or death), `RestMenuRequested.asset` (rest points ask for the rest menu), `MenuOpen.asset` (a `BoolEventChannel`: a menu opened or closed, D14), `WeaponChosen.asset` (a `WeaponChannel`), and for D25 `TitleRequested.asset`, `SaveSlotRequests.asset` (a `SaveSlotChannel`), `QuitToTitle.asset`, `PauseRequested.asset`.
- `WeaponChannel` (`WeaponId` payload) and `BoolEventChannel`.
- `MenuPause`: sets `Time.timeScale` to 0 while the menu channel says a menu is open (D14), and back to 1.
- `RoomTransitionChannel` carrying `RoomTransitionRequest`: room scene name plus spawn id (an empty spawn means the room's default), plus `Reload` / `WithReload()` to load a room fresh even when the player is already in it (respawning). Raised by exits, doors, death and the debug menu.
- `GameFlow` (Core scene, D25): from Core it raises `titleRequested`; a `SaveSlotRequest` (Play or Erase, on the `SaveSlotChannel`) plays a slot (`session.Begin(slot)`, then `loader.Go(session.Respawn.WithReload())`) or erases it (not the active one); `quitToTitle` ends the session (saves), `loader.LeaveRoom()`, and shows the title again. With a room scene already open (Play pressed in a room) it does nothing: a development session. `OnTitle`, `Configure`.
- `SaveStore` (D8, D25): `SlotCount` 3, `DefaultDirectory` (`persistentDataPath/saves`), `Exists`, `Load` (null if empty or unreadable, with a warning), `Save` (temporary file, then swapped in), `Delete`, `PathOf`, static `IsSlot`. `SaveData`: the saved fields (rest point, currency, dropped currency, abilities, weapons, bosses beaten, play time, `savedAt`, `version`).
- `GameSession`: the one global accessor, `GameSession.Current` (D9). It saves itself (D25): `Begin(slot)` plays a slot (new or saved; refills through the rested channel), `End()` saves and stops, `SaveNow()`; rests, unlocks, weapon changes and bosses write at once, currency within `saveInterval`, and quitting writes the rest. `ActiveSlot` (-1: never saves), `PlaySeconds`, `Store` (tests set their own), `ToSaveData()`. It holds:
  - `CurrentRoom` and `Respawn` (the last rest point);
  - `Currency` (also exp) and `Dropped` (a `DroppedCurrency`: room, position, amount);
  - defeated ids, until the next rest or forever;
  - unlocked abilities (`HasAbility`, `UnlockAbility`, `RemoveAbility` for debug);
  - owned weapons and the equipped one (`WeaponId`, D13): `StartingWeapon` (sword and shield, always owned), `HasWeapon`, `UnlockWeapon`, `RemoveWeapon` (debug), `EquipWeapon` (owned only), `EquippedWeapon`. It listens to the `weaponChosen` channel and equips the choice.

  Methods: `AddCurrency`, `RecoverDroppedCurrency`, `IsDefeated`/`MarkDefeated(id, forever)`, `Rest(at)` (sets the respawn, forgets regular kills, raises the rested channel), `HandlePlayerDeath(dropAt)` (drops currency, rests at the respawn, returns the respawn with a reload), `NotifyRoomEntered`, `Configure`.
- `Room`: root of a room scene. `Id` (the scene name), `Bounds` (trigger on RoomBounds, used by the camera confiner), `DefaultSpawn`, `FindSpawn(id)`, and static `FindIn(scene)`. `RoomSpawnPoint`: `Id`, feet position.
- `RoomLoader` (Core scene): handles transition requests (the channel, or `Go(request)`); `LeaveRoom()` unloads the room for the title (D25). It freezes the player (Rigidbody2D constraints), fades out, unloads the old room, loads the new one additively and makes it the active scene, then places the player, re-targets `CinemachineConfiner2D` and snaps the camera, and fades in. A same-room request only moves the player. If loading fails, it goes back to the previous room. `CurrentRoom`, `IsTransitioning`, event `RoomEntered(Room)`, `SceneSource` (`IRoomSceneSource`; tests swap it). Pressing Play in a room scene starts in that room; otherwise `GameFlow` starts the game. `FindOpenRoom()` (static).
- `ScreenFader`: IMGUI full-screen fade (placeholder), `Alpha`, `FadeTo(target, seconds)`.
- `CoreSceneBootstrap`: when the first scene loaded is a room, loads `Core` additively.
- `IInteractable`: `Prompt` (what Interact does there, shown above it: "Rest", "Talk", "Enter: Hub") and `Interact(GameObject interactor)`. Implemented by World objects; triggers sit on the Interactable layer.
- `IUnstableGround`: a marker for ground that moves or can vanish (moving and crumbling platforms). `PlayerSafeGround` never records it as safe.
- `INoiseSource`: `NoiseRadius`, how far something's noise carries right now (0: silent). The player's `PlayerNoise` implements it; enemies' `Senses` find it on the collider their physics query returned, so they never reference Player types.
- `WeaponId`: SwordAndShield, Greatsword, TwinDaggers, Spear. Add new values at the end.
- `DialogueChannel` carrying `DialogueLine` (speaker, text): NPCs raise it, and the UI's `DialogueBox` shows it. Asset `Settings/Events/Dialogue.asset`.
- `AbilityId`: the unlockable abilities (Dash, WallJump, DoubleJump, DownSlam). Add new ones at the end.
- `PersistentId`: a stable string `Id` for objects the session remembers (D8). Generated rooms use "<room>/<object name>". Without an id, an object isn't remembered. There's no editor tool yet for ids on hand-placed objects.
- Depends on: nothing in our code (Cinemachine for the camera hooks).

### Combat (built)
`Scripts/Combat/`, `ShatteredAge.Combat`
- `Health`: hit points, invulnerability window, `MakeInvulnerable(seconds)` (dodges), `MakeVulnerable(seconds, multiplier)` (stunned by a parry), `Invincible` (debug). Hazard hits ignore invulnerability windows.
  - `TakeHit(hit)` returns a `HitOutcome`: Ignored, Landed, Blocked, Chipped or Parried.
  - An optional `Guard` delegate (the player's `PlayerGuard`) sees each non-hazard hit first and answers with a `GuardResult`: none, `Block(damageThatGetsThrough)` or `Parry`.
  - `TryTakeDamage` is true when damage was applied.
- `IParryable`: `OnParried(by, stunSeconds)`, implemented by `PatrolWalker`, `Lunger`, `MeleeAttacker` and `Shooter`. The guard calls it on a parried hit's source. `TryTakeDamage(in DamageInfo)`, `Heal`, `ResetToFull`, `Configure(max, invuln)`. Events: `Damaged(DamageInfo)`, `Died`, `Changed(current, max)`.
- `DamageInfo`: amount, source position, source object, `ReturnsToSafeGround` (hazard hits), `Tags` (`HitTags`: Heavy, FromAbove, Shot (every `Projectile` hit, fired or reflected); `Has(tag)`), `WithAmount(n)`. `HorizontalDirectionFrom(position, fallback)` gives the knockback direction.
- `ContactDamage`: hurts overlapping targets each physics step (bodies, spikes). `TargetLayers`, `ReturnsToSafeGround`. A hazard is a trigger on the Hazard layer with `ContactDamage` and `ReturnsToSafeGround` set.
- `HitFlash`: tints sprites on `Damaged`, and on demand with `Flash(color, seconds)`. A tint can't brighten real art, so it's a placeholder until a flash shader exists.
- `HitShapeSet` (with `HitShapeClip`, `HitShapeTick`, `HitShapeRect`; D23): hit areas cut from attack frames, read from a `<Name>.hitshapes.json` `TextAsset` (`Parse`, `Find(clip)`); `HitShapeClip.AddRects(seconds, feet, mirror, list)` adds the boxes of the tick on screen in world space.
- `ClipHurtbox` (D24): shapes a hurtbox (capsule or box) per animation clip from a `<Name>.hurtboxes.json` `TextAsset`: the clip of the sprite on screen (`ClipOf(sprite)`: its name without `_<n>`), mirrored to the sprite's facing; a clip without a shape leaves it as built. `CurrentClip`, `HasShape`, `Refresh()`, `Configure(file, sprite, hurtbox)`. Ren's (her `PlayerHurtbox` capsule) and the Husk's (a trigger box).
- `IHitboxSource`: `GetActiveHitboxes(List<Rect>)`, the boxes an attack is checking for hits right now (world space, axis-aligned; nothing while it isn't attacking). Implemented by `PlayerCombat`, `PlayerDownSlam` (its one-step impact, shown 0.2 s), `MeleeAttacker` and `TrainingDummy`. A view hook for DebugTools' `HitboxOverlay`; gameplay never reads it. `Hitboxes.Around(centre, size)` makes the `Rect`.
- `HitShake`: on `Damaged`, shakes a target transform (a sprite) side to side for `seconds`, dying away, then puts it back. For real art, which a tint can't light up. `IsShaking`.
- `ShardBurst`: on `Damaged`, emits `perHit` particles from a body box on its `ParticleSystem` (emission off), away from the hit and up; on `Died`, `onDeath` all round, then lets the system go (unparented, destroyed after their lifetime) so they outlive the body. The system's look (sprites, gravity, 2D collision, fade) is set up by the builder. `LastBurst`, `Configure(system)`. The Husk's porcelain shards.
- `CombatQueries.FindHealth(Collider2D)`: the collider's Health (on its body, else a parent).
- `Projectile`: a straight-flying shot (a trigger on EnemyHitbox, kinematic body, 1-HP `Health` so attacks destroy it).
  - `Launch(velocity, source, targets, blockers)`.
  - Each step it moves, then uses physics queries: blockers break it; the first Health on its target layers takes `damage` (tagged `Shot`; the source is whoever fired or reflected it), and the shot is used up.
  - When a hit on a target comes back `Parried`, the shot reflects (`Reflect(newTargets, reflector)`) at the layer of whoever fired it. `Velocity`, `Source`, `IsReflected`.
  - Its lifetime ends it. `Configure(damage, lifetime)` for builders and tests.
- Depends on: Core only.

### Player (built: movement, attack, healing, damage response; planned: abilities)
`Scripts/Player/`, `ShatteredAge.Player`
- `PlayerController2D`: run, variable jump, coyote time, jump buffer, and the jump-family abilities, gated by `PlayerAbilities`:
  - Wall jump: auto-stick on wall contact in the air (a brief hang, then a slide; pressing away lets go), and Jump kicks off. Two walls are fast to climb, a single wall slower.
  - Double jump (`airJumps`, refilled on landing and on walls).
  - A jump press picks ground jump (or coyote), then wall jump, then air jump.
  - State: `IsOnWall`, `WallSide`, `AirJumpsLeft`; events `WallJumped`, `AirJumped`.
  - Jump-through floors: floors on `oneWayLayers` (PlatformEffector2D, one-way) count as ground only with the feet on top. Jump with Down held (`dropThroughInput`) drops through instead (`dropThroughSpeed`); the floor is ignored for `dropThroughSeconds`, and until the body is clear of it. Down + Jump on solid ground is a normal jump. One-way floors never count as walls.
  - Moving ground: each step it takes off `CarriedVelocity` (what it added last step), works in its own velocity, then adds the velocity of the kinematic body under the feet. Nothing in World is referenced; any kinematic body moved by its velocity carries the player. In the air it keeps the sideways part until landing or touching a wall. A zero velocity at the start of a step (a teleport) clears it. `ApplyKnockback` and `ApplyRecoil` are relative to the moving ground.

  Intent: `MoveInput`, `JumpHeld`, `PressJump()`. Also `ApplyKnockback`, `ApplyRecoil`, `IsGrounded`, `FacingDirection`, `Velocity`, `IsControlLocked`, `InputLocked` (roots the player: no move, jump or attack), `Face(direction)`, and the movement override for bursts: `BeginOverride(velocity)`, `EndOverride(exitVelocity)` and `IsOverridden` (no gravity or input; a jump press stays buffered). `Bounce(height)` sends the player up (the spear's down thrust, the sword's down slash); it counts as a fresh jump: air jumps refill and the `Bounced` event lets `PlayerDash` refill (the attack gives back its own air combo). `BeginAirHold(sidewaysSpeed, fallShare)` / `EndAirHold(exitSidewaysSpeed)` / `EndAirHold()` / `IsAirHeld` (the air combo): in the air she drifts at that sideways speed and falls no faster than that share of her top fall speed, the jump's rise cut; ending it in the air under her own control sets her sideways speed; knockback still moves her. Events: `Jumped`, `Landed`. Settings: `PlayerMovementSettings`.
- `PlayerCombat`: melee with the equipped `Weapon` (a `WeaponDefinition`, D13): startup, active and recovery phases; aims forward, up, or down in the air; Down on the ground is the crouch attack (`AttackDirection.Crouch`). On the ground the forward attack is the weapon's `combo`, and up and crouch are its ground moves (`groundUp`, `crouch`), each a `ComboHit` with its own timing, hit area and damage. In the air the forward attack is its `airCombo` (`IsAirCombo`, `ComboStep`), and down is `airDown`. The air combo cuts her jump and nearly holds her still while it swings (`IsHoldingInAir`, through `controller.BeginAirHold(startSpeed * airComboMomentum, airComboFallShare)`; knockback ends it), and when it ends she carries on at `startSpeed * airComboExitMomentum` (`EndAirHold(speed)`), once per time in the air (`AirComboUsed`; landing or a wall gives it back, and until then Attack in the air does nothing). Its query includes triggers and targets Enemy plus EnemyHitbox, so swings destroy shots. Changing `Weapon` cancels any attack or charge. With `HitShapes` (D23), a swing hits with the boxes cut from the frame of its clip on screen (the weapon's prefix and the animator's state name: `sword_combo1`, `sword_up`...), else its move's box.
  - Charged attack: `AttackHeld` (set each frame by the reader). Holding while idle after a swing charges (`IsCharging`, `ChargeProgress`, `IsCharged`). Releasing a full charge does the weapon's `chargedKind` (`IsHeavy`; event `HeavyStarted`): a `HeavySwing` (`heavyReachMultiplier`, `heavyHeightMultiplier`), or a `DashStrike` / `LungeThrust` that carries the player `chargedTravel` during the active phase through the controller override, hitting everything on the way.
  - Charging sets `controller.AttackSpeedMultiplier` to `chargeMoveMultiplier`; a normal swing sets it to `swingMoveMultiplier`.
  - Hits are tagged `Heavy` (charged, or every hit with `allHitsHeavy`) and `FromAbove` (down attack).
  - With `downHitBounces`, a down attack overlapping `bounceLayers` (enemies, shots, spikes) calls `controller.Bounce(bounceHeight)` once per swing; event `Bounced`.
  - Uses `Health.TakeHit`; a `Blocked` outcome (armour) raises `HitBlocked` and bounces the player back by `blockedHitRecoil`. Intent: `PressAttack()`. Events: `AttackStarted(AttackDirection)`, `HitLanded(Health)`, `ChargeFilled` (once per charge, the moment it's full). Its `slashVisual` and `chargeVisual` placeholders are switched off on the prefab once the hero has drawn swings.
- `WeaponDefinition` (D13): one weapon asset in `Settings/Player/Weapons/` (formerly `PlayerCombatSettings`). Identity (`id`, `displayName`, `description`, `animationPrefix` for the hero's attack clips, default "sword"), damage, timings, hitboxes, the charged attack, and trait values: `swingMoveMultiplier`, `allHitsHeavy`, `meterGainMultiplier`, `blockStopsAllDamage`, `parryWindowBonus`, `downHitBounces`, `bounceLayers`, `bounceHeight`. Field defaults are a plain sword with no trait (what the base combat tests use).
- `WeaponPresets`: each weapon's starting numbers (`Create`, `Apply`, `ApplyIdentity`), shared by the builders and tests.
- `PlayerWeapons`: the `Catalog` of every weapon (menu order) and the `Equipped` one. With a session it applies `GameSession.EquippedWeapon` every physics step; without one, `Equip(id)` picks any catalog weapon. `Owned()`, `Find(id)`, `Configure`.
- `PlayerDamageResponse`: knockback on hurt. A hazard hit (`ReturnsToSafeGround`) instead freezes the player briefly and puts them on `PlayerSafeGround.LastSafePosition`. On death it disables control; then, with `RoomTransitions` set and a `GameSession` running, it raises `session.HandlePlayerDeath(lastSafe)` on the channel; otherwise it returns to `RespawnPoint` (the sandbox, tests). `SetPlayable(true)` re-enables `PlayerInputReader`. Event: `Respawned`.
- `PlayerHealing`: heal charges. Intent `PressHeal()`. Healing needs the player grounded and below max health; they stand still for `useSeconds` (`InputLocked`), then heal. A hit cancels it and keeps the charge. Refills health and charges on the rested channel. `Charges`, `MaxCharges`, `IsHealing`; events `HealStarted`, `Healed`, `HealCancelled`. Settings: `PlayerHealingSettings` (`Settings/Player/PlayerHealingSettings.asset`).
- `PlayerGuard`: block and perfect parry (the perfect block is off unless `PlayerGuardSettings.perfectBlock`, off since 2026-12-02; the test world turns it on). Intent: `ParryHeld` (hold to block) and `PressParry()`. Settings: `PlayerGuardSettings`.
  - **Blocking** sets `controller.SpeedMultiplier` and `combat.Suppressed`. Front hits are reduced by `blockDamageReduction` (to nothing with the weapon's `blockStopsAllDamage`, the shield), with a push back.
  - **Perfect parry:** a press within `parryWindow` (plus the weapon's `parryWindowBonus`) before a front hit parries it. The source's `IParryable`s are stunned, and its `Health` is made vulnerable (`stunnedDamageMultiplier`).
  - Events `Blocked`, `Parried`. It sets `Health.Guard`.
- `PlayerAnimator` (D16): the hero's animation view.
  - Each frame it picks a `State` (Idle, RunStart, Run, JumpRise, Fall, Land, Dash, Hurt, Death, Heal, WallSlide) from gameplay: death, recent damage, healing, dash, slam, grounded, wall, and her own velocity (minus `CarriedVelocity`, so riding a platform isn't running).
  - It plays the Animator state of the same name on the sprite under `Visual`. A missing state falls back to a close one; wall_slide has no clip yet, so it shows the fall.
  - Attacks: while `PlayerCombat.IsAttacking` it plays the equipped weapon's clip, its `WeaponDefinition.animationPrefix` plus _forward, _up, _down, _crouch (the crouch attack), _combo1-3, _air_combo1-2 or _heavy (a charged release); while charging, _charge_raise once (the sword lifted, `ChargeRaise`), then the _charge loop. A weapon without its own clips shows the sword's (`DefaultWeaponPrefix`). Each new swing restarts the clip.
  - A clip drawn facing the camera (the up attack) has a `_left` variant (`sword_up_left`, its frames pre-flipped by the pipeline's per-frame `flip`), played when she faces left, so the mirrored visual still shows the sword in her right hand. Its move sets `ComboHit.drawnFacingCamera`, so the hit area doesn't mirror either.
  - Guard (`PlayerGuard`): while `IsBlocking`, _guard_raise into the _guard loop, or _guard_walk / _guard_walk_back while she moves toward where she faces or away (blocking holds her facing through `PlayerController2D.FacingHeld`); on `Blocked` _block and on `Parried` _parry (each restarting on the next, and chip damage through a block isn't shown as a hurt); while `IsGuardBroken`, _guard_break.
  - When a charge fills (`PlayerCombat.ChargeFilled`) it tints her through `HitFlash.Flash` (`chargeFullTint`), until a flash shader exists.
  - It never drives gameplay. `Current` and `PlayCount` are exposed for tests.
- `PlayerSafeGround`: `LastSafePosition`, updated while grounded, with ground under the centre that isn't `IUnstableGround`, and no hazard overlap.
- `PlayerAbilities`: `Has(AbilityId)`. It uses the session's unlocks when a `GameSession` runs, otherwise its own list (`SetWithoutSession`; the prefab lists every ability, for the sandbox).
- `PlayerDash`: intent `PressDash()`. Dashes `distance` in `duration` (no gravity, held direction or facing), invulnerable for `invulnerableSeconds`, with a cooldown, and `airDashes` per time in the air (refilled on landing or with `RefillAirDashes()`). It needs the Dash ability and stops when hit. `IsDashing`, `AirDashesLeft`, `Direction`; events `DashStarted`, `DashEnded`. Settings: `PlayerDashSettings` (`Settings/Player/PlayerDashSettings.asset`).
- Walking (in `PlayerController2D`): intent `WalkHeld` (Ctrl); a stick tilted past the deadzone but under `walkTiltThreshold` walks too. `IsWalking`; top speed `walkSpeed` (2) instead of the run speed. Walking never sprints.
- `PlayerHurtbox` (D22): her hurtbox, a narrow capsule child on the Player layer (her movement capsule is on PlayerBody). Shaped per animation by `ClipHurtbox` (D24); for a clip without a shape, as built, dropping with her body while `LowBody`. `Collider`, `Configure(capsule)`.
- `PlayerNoise`: Core's `INoiseSource` for enemies' hearing. `NoiseRadius`: `runRadius` while running on the ground (not `IsWalking`), `dashRadius` while dashing, `landRadius` for `landSeconds` after `Landed`; walking, standing and the air are silent. Reads the controller and the dash only.
- `PlayerLook`: no intent of its own; reads `MoveInput.y`. Standing still on the ground and not busy, Down crouches and Up looks up (`IsCrouching`, `IsLookingUp`); after `panDelay` it eases `PanOffset` to `downDistance`/`upDistance` and back. It implements Core's `ICameraPan`; Core's `CameraPan` (a Cinemachine extension on the player camera, after the confiner) moves the camera by it from where the confiner put it, then clamps it to the room box. A pose only: the collider doesn't change.
- `PlayerSlide`: no intent of its own; Down pressed while running (`minRunShare` of run speed) slides: speed falls from `startSpeed` to `endSpeed` over `duration` (via `ApplyRecoil`), with `PlayerController2D.SetLowBody(true, lowHeight)`. Ending under something low (`CanStandUp()` false) leaves her `IsCrawling` at `crawlSpeed` until she can stand; `JumpBlocked` meanwhile. Ends on leaving the ground, dash, attack, damage. `IsSliding`, `IsCrawling`, `Direction`, `StopSliding()`; events `SlideStarted`, `SlideEnded`. Settings: `PlayerSlideSettings` (`Settings/Player/PlayerSlideSettings.asset`). The controller gained `LowBody`, `SetLowBody`, `CanStandUp` and `JumpBlocked` for it.
- `PlayerSprint` (**off since 2026-12-02**: the builder takes it off the player; kept until the user decides whether to archive it): no intent of its own; reads `PlayerController2D.MoveInput`. With the Sprint ability, 2 s of unbroken running on the ground (measured by how far she really moves) or a dash ending with its direction held sets `PlayerController2D.SprintMultiplier` (1.5). Ends on letting go, turning, stopping, attacking, charging, blocking, control locks (heal, knockback, dash) and damage; a jump keeps it. `IsSprinting`, `RunSeconds`, `Interrupt()`; events `SprintStarted`, `SprintEnded`. Settings: `PlayerSprintSettings` (`Settings/Player/PlayerSprintSettings.asset`).
- `PlayerDownSlam`: intent `PressSlam()`, in the air only. Plunges at `plungeSpeed` through the controller override. On landing, everything in `impactSize` on `targetLayers` (Enemy, plus Ground for weak floors) takes `damage` once, then the input locks for `recoverySeconds`. It needs the DownSlam ability and stops when hit. `IsSlamming`, `IsRecovering`; events `SlamStarted`, `SlamLanded(count)`. Settings: `PlayerDownSlamSettings`. Its hits are tagged `Heavy | FromAbove`. `PlayerInputReader` sends Down + Dash in the air here when the player has the slam, and to the dash otherwise.
- `PlayerInteractor`: intent `PressInteract()`. Every physics step it finds the nearest `IInteractable` trigger it overlaps on `InteractableLayers` (`Current`, with `CurrentBounds`); a press uses it.
- `PlayerInputReader`: the only reader of the Gameplay map (D1): Move, Jump (K / Space / south button), Attack (J), Dash (Left Shift / right trigger), Parry (L / left trigger), Interact (E), Heal (Q / left shoulder). Map and Pause exist but aren't wired yet. While the `menuOpen` channel says a menu is open (D14), it turns the map off and clears the intent (`MenuOpen`, `MenuOpenChannel`).
- Abilities: unlocks live in `GameSession`. Bursts (dash, slam) are separate components that use the controller override; jump-family abilities (wall jump, double jump) go in the controller's jump logic. The `new-ability` skill has the recipe.
- Depends on: Combat, Core.

### Enemies (built: Crawler, Charger, Shooter, Armoured, Flyer, the training dummy)
`Scripts/Enemies/`, `ShatteredAge.Enemies`
- `PatrolWalker`: walks, turns at walls and ledges (standing `turnPauseSeconds` first, if set; `IsPausingToTurn`), knocked back and stunned when hit, destroyed after dying. Needs `Health`. Hooks for other behaviours: `Paused`, `IsStunned`, `PathBlockedAhead`, `IsWalking` (walking under its own power), `Face(direction)` (turn now, for a chase). `ConfigureHitReaction(knockback, stun, deceleration)`: a `stunDeceleration` slows the knockback on the ground during the stun (the Husk's shove, no hop).
- `WalkerAnimator`: a walker's animation view (states idle and walk) from `PatrolWalker.IsWalking`; while stunned, `hurt`, or `hurt_back` after a hit from behind (`LastFlinchFromBehind`), or a frozen pose if the controller has neither; with a `MeleeAttacker`, also each attack (the state named after it, restarted per `AttackCount`) and the walk sped up while it chases (`Speed` = chase speed / walk speed). The Burnished Husk (`Prefabs/Enemies/Husk.prefab`, in the Husk yard) uses it.
- `Senses` (what an enemy notices; the Husk's): added to a `PatrolWalker`, runs before the behaviours that read it. Sight (a box `sightRange` ahead and `sightBehind` behind, line of sight against `sightBlockers`), hearing (`hearingRange` all round, of an `INoiseSource` whose `NoiseRadius` carries that far), touch (`touchRadius` from its middle) and being hit (`Health.Damaged` with the player as source). Seen, it knows the player at once; heard, felt or hit, it stands `reactSeconds` first (`IsReacting`). `Target` (a `Collider2D`), `NoticedBy` (Sight, Hearing, Touch); forgets after `forgetSeconds` without sensing, at once beyond `loseRange`. `PlayerLayers` (its attacks use them). For the overlay: `SightBox`, `Middle`, `HearingRange`, `TouchRadius`.
- `MeleeAttacker` (the Husk's fighting): added to a `PatrolWalker` with `Senses`. With `HitShapes` (D23), an attack hits with the boxes cut from the frame of its clip (named as the attack) on screen. While its senses have the player it chases (pauses the walker, stands while `IsReacting`, then turns it with `PatrolWalker.Face`, closes in at `chaseSpeed`, stands at `stopDistance`). Its `Attack`s (serialized: animation state name, reach band, `onlyWhileChasing`, weight, windup/active/recovery seconds, move speed in windup and active, damage, hit box) are picked at random among those in reach; `AimlessChancePerSecond` swings at nothing. Hits are an `OverlapBox` once per attack; a landed hit stops a lunge; a dodged one (`HitOutcome.Ignored`) doesn't count. Stops its attack when the walker is stunned (hit) or parried (`IParryable`). State: `CurrentAttack`, `CurrentPhase` (None, Windup, Active, Recovery), `AttackCount`, `IsAimless`, `IsChasing`, `IsClosingIn`.
- `Lunger` (the Charger, `Prefabs/Enemies/Charger.prefab`): added to a `PatrolWalker`. It senses the player in front (a box on `playerLayers`, plus a line of sight against `sightBlockers`), pauses the walker, shows the `telegraph` during `windupSeconds`, lunges `lungeDistance` at `lungeSpeed` (stopping at walls and ledges), recovers, then cools down. `CurrentPhase` is Patrol, Windup, Lunge or Recovery. Its damage is the body's `ContactDamage`.
- `ArmouredFront` (the Armoured, `Prefabs/Enemies/Armoured.prefab`): added to a `PatrolWalker`; sets `Health.Guard` so hits from the side it faces are blocked unless tagged `Heavy` or `FromAbove`. `PatrolWalker.MoveSpeed` is settable.
- `Shooter` (`Prefabs/Enemies/Shooter.prefab`): stands still and faces the visible player within `detectRadius` (with line of sight).
  - Cycle: windup (shows the `telegraph`), then it fires a clone of `projectilePrefab` at the player's centre (`EnemyShot.prefab`), then cools down.
  - A hit during the windup interrupts the shot.
  - Event `Fired(Projectile)`; `CurrentPhase` is Idle, Windup or Cooldown; `Facing`. Prefab: `Prefabs/Enemies/Crawler.prefab` (with `ContactDamage`, `HitFlash`, `CurrencyReward`, `PersistentId` and `StayDefeatedUntilRest`; the builder sets each placed instance's id).
- `Diver` (the Flyer, `Prefabs/Enemies/Flyer.prefab`): no gravity; moves only by setting its velocity. Its pivot is its centre (`RoomBuild.Flyer` takes a centre, not feet).
  - Hovers at home until it sees the player (`playerLayers`, with a line of sight against `sightBlockers`), then drifts to a point above and beside them.
  - Cycle: windup (shows the `telegraph` and shakes `visual`), a straight dive at the player's centre (it ends when time runs out or the body stops moving, meaning it hit something), recovery, then a climb back up and a cooldown.
  - A hit knocks it away and cancels a windup or dive; a parry puts it in recovery for the stun. `CurrentPhase` is Hover, Windup, Dive, Recovery or Climb; also `IsTracking`, `IsStunned`, `DiveTarget`. Its damage is the body's `ContactDamage`.
- `TrainingDummy`: a target for trying moves (the combat wing). Needs `Health` and a `Rigidbody2D` (kinematic).
  - It never dies: its health refills when it drops to half, and after `resetAfterSeconds` without a hit.
  - It tallies each round of hits: `HasHit`, `LastHit` (a `Hit`: damage, tags, `Blocked`, `Stunned`, `FromShot` from the `Shot` tag), `RoundDamage`, `RoundHits`, `RoundSeconds`, `RoundOver`.
  - Modes (`Mode`): Idle; Strike (faces the player within `senseRadius`, telegraphs, strikes a box in front with `Health.TakeHit`, records a `StrikeResult`; a parry stuns it through `IParryable`); Shoot (enables its `Shooter`); Guard (front hits blocked unless Heavy or FromAbove, like `ArmouredFront`).
  - `SetMode`, `NextMode`, `CurrentStrikePhase`, `LastStrike`; events `HitRecorded`, `StrikeResolved`, `ModeChanged`. `Configure`, `ConfigureTimings` for builders and tests.
- `TrainingDummySwitch`: `IInteractable` on a child trigger (Interactable layer) that calls `NextMode`; its prompt is "Mode: <mode>".
- `TrainingDummyAnimator`: the dummy's animation view (states idle, hit, windup, strike, recover) from its mode, strike phase and hits. The combat wing also has a hanging sack, a dummy with no modes (`HangingDummy` in the builder).
- Depends on: Combat, Core.

### World (built: exits, doors, rest points, rewards, hazards, platforms; planned: secrets)
`Scripts/World/`, `ShatteredAge.World`
- `RoomExit`: an open room edge. When the player enters its box (a Player-layer query, no collider), it raises its `Destination` once per entry. A player who arrives inside doesn't trigger it.
- `Door`: `IInteractable` with a trigger on the Interactable layer; raises its `Destination`. Its `label` (where it leads) goes in its prompt.
- `RestPoint`: `IInteractable`; calls `GameSession.Rest` with its scene and its `SpawnPoint`. Event `Rested`.
- `CurrencyReward`: adds `Amount` to the session when its `Health` dies.
- `StayDefeatedUntilRest`: with a `PersistentId`, deactivates itself in `Awake` if the session remembers it as defeated, and records the kill on death (`Permanent` for bosses).
- `CurrencyMarker` (Core scene): shows `GameSession.Dropped` when it's in the current room, and gives it back when the player walks in (not during a transition, and not when the player arrives inside it).
- `WeakFloor`: a Ground-layer block with `Health` that deactivates when it dies; only the slam reaches it. The builder adds `PersistentId` and a permanent `StayDefeatedUntilRest` so it stays broken.
- `AbilityPickup`: unlocks its `AbilityId` in the session when the player walks in. It's hidden while the player has the ability.
- `WeaponPickup`: adds its `WeaponId` to the session's owned weapons when the player walks in (not equipped). Hidden while owned.
- `RestPoint` also raises its `RestMenuRequested` channel after resting, to open the rest menu.
- `BuildingCutaway`: a walk-in building (docs/design/hub.md). While the player overlaps its interior box, its `front` sprites fade to `insideAlpha`, and they fade back when the player leaves (`PlayerInside`, `FrontAlpha`).
- `ParallaxLayer`: a background layer. In LateUpdate, after Cinemachine has moved the camera, it moves by a share (`follow`, per axis) of the camera's offset from where the layer was placed, and snaps to its texel grid. The hub's far view uses (0.95, 0.5) at twice its art's size.
- `Npc`: `IInteractable` (a trigger on Interactable). Each Interact raises its next line (looping) on the dialogue channel with its `DisplayName`; event `Spoke`. Greetings only for now.
- `MovingPlatform`: a kinematic Ground-layer body that shuttles forever between its start and `travel` away, at `speed` with `pauseSeconds` at each end. It moves by velocity and runs early (`DefaultExecutionOrder(-100)`), so the controller reads this step's velocity. `IUnstableGround`.
- `CrumblingPlatform`: a static Ground-layer block. While the player stands on it (a thin box query above its top, on `playerLayers`), `StandTime` grows and the `visual` shakes; at `shakeSeconds` it falls (collider off, visual drops and fades). Stepping off resets `StandTime`. It returns after `returnSeconds` once its space is clear of the player. `Crumble()`, events `Crumbled` and `Restored`. `IUnstableGround`.
- Will own: gates, item pickups, levers, breakable walls, platforms.
- Depends on: Combat, Core. Talks to Player through channels and physics layers.

### DebugTools (built; development builds only)
`Scripts/DebugTools/`, `ShatteredAge.DebugTools`
- `TrainingDummyReadout`: IMGUI text above a `TrainingDummy`: its mode, the last hit, the round's total and damage per second, and its last strike in Strike mode (`Describe()`). Hidden while a menu is open.
- `DebugMenu`: IMGUI menu at the top right. Shows hitboxes and enemies' senses (its `HitboxOverlay`), jumps to any room in the build list under `/Scenes/Rooms/`, refills health, toggles `Health.Invincible`, adds 100 currency, toggles each ability. Disables itself outside development builds (D12).
- `HitboxOverlay` (on the debug menu's object): with `ShowHitboxes`, outlines every collider in the camera's view on `bodyLayers` (found with `Physics2D.OverlapArea`; Ren green, enemies yellow or orange when their `ContactDamage` is on, shots and hazards red) and fills every attack box its owners report through `IHitboxSource` (Ren's cyan, enemies' red); with `ShowSenses`, each `Senses`' sight box, hearing and touch circles. Draws with GL quads (`lineWidth` pixels) in `RenderPipelineManager.endCameraRendering` for game cameras, so it shows in the Game view and builds, not in a camera rendered by hand; a legend at the bottom left.
- Depends on: anything runtime. Nothing depends on it.

### UI (built: the title, pause and rest menus, the HUD)
`Scripts/UI/`, `ShatteredAge.UI`; UXML, USS, the theme and `PanelSettings` in `Assets/_Project/UI/` (D14).
- `RestMenu`: opens on the `RestMenuRequested` channel (rest points), lists `PlayerWeapons.Owned()` with the equipped one selected, raises `MenuOpen` (true/false) and, on `Confirm`, `WeaponChosen`. Intent: `MoveSelection(delta)` (wraps), `Select(index)`, `Confirm()`, `Close()`. `IsOpen`, `Options`, `SelectedIndex`, `Selected`; events `Opened`, `Closed`. The view is a `UIDocument` with `UI/RestMenu/RestMenu.uxml` (elements `restMenu`, `weaponList`); rows are built in C# and styled only through USS classes. Works without a document (tests). Mouse: hover selects, click equips.
- `DialogueBox`: shows lines from the dialogue channel at the bottom of the screen for `showSeconds`, a new line replacing the old one. It doesn't pause anything. `IsShowing`, `Current`, `Show`, `Hide`; UXML `UI/DialogueBox/DialogueBox.uxml`. Works without a document (tests).
- `InteractPrompt`: above the player's `PlayerInteractor.Current`, shows the Interact key (`PlayerInputReader.InteractKeyName`) and the target's `Prompt`; hidden while a menu is open. Placed from viewport coordinates, so the pixel-perfect upscale doesn't shift it. `IsShowing`, `Key`, `Action`; UXML `UI/InteractPrompt/InteractPrompt.uxml`. Works without a document (tests).
- `IMenu`: `IsOpen`, `Navigate(dx, dy)`, `Confirm()`, `Back()`. The title, pause and rest menus implement it.
- `TitleMenu` (D25): opens on `TitleRequested`; screens `Main` (Start, Quit), `Slots` (three rows: Play, or Erase on a filled slot; it starts on the most recent save) and `ConfirmErase` (Keep it / Erase it). Raises `SaveSlotRequests` and `MenuOpen`. `Store` (tests), `Slots`, `SelectedSlot`, `EraseSelected`, `YesSelected`, static `PlaceName(room)` and `PlayTime(seconds)`. UXML `UI/TitleMenu/TitleMenu.uxml`. Works without a document (tests).
- `PauseMenu` (D25): opens on `PauseRequested` (the player's input reader raises it on Pause); Resume, Quit to title (raises `QuitToTitle`), Quit game; Cancel resumes. A note says whether the session saves. UXML `UI/PauseMenu/PauseMenu.uxml`.
- `GameHud` (D25, placeholder look): portrait (`UI/GameHud/PortraitPlaceholder.png`, cut from her idle frame), health bar with a draining trail, guard bar (red while broken), heal pips, currency. Reads the player and the session every frame; hidden while a menu is open. UXML `UI/GameHud/GameHud.uxml`.
- `MenuInputReader`: the only reader of the UI map (D14): Navigate (with repeat, both axes), Submit (Enter, Space, E, south button), Cancel (Esc, east button), on unscaled time, into the open `IMenu` among its `menus`. A menu gets no input in the frame it opens.
- `DebugHud`: IMGUI development notes along the bottom (room, slot, dropped currency, abilities, controls); editor and development builds only.
- Will own: the map screen, options and other menus.
- Depends on: anything runtime, read only.

### Audio (planned)
`Scripts/Audio/`, `ShatteredAge.Audio`
- Will own: mixer setup and reacting to gameplay events with sound. Plays, never decides gameplay.

### Editor tools (built)
`Editor/`, `ShatteredAge.EditorTools` (assembly `ShatteredAge.Editor`)
- `PixelArtImporter` (D17): an `AssetPostprocessor`. Every texture under `Art/` (not `Art/Placeholder/`) imports as a crisp sprite: 48 PPU (`PixelArtImporter.PixelsPerUnit`), point filter, no compression or mipmaps, full-rect mesh, pivot at the bottom centre (the feet).
- `CharacterAnimationBuilder` (D16): builds a character's `.anim` clips (sprite swaps on the Animator's own SpriteRenderer, with a closing key so the last frame holds its time) and an AnimatorController with one state per clip and no transitions, from the `<Name>.clips.json` that `tools/art/build_character_frames.py` writes.
- `SandboxBuilder` (rebuilds `MovementSandbox`; `EnsureSharedAssets()` generates missing placeholder art, settings and prefabs), `TestingGroundBuilder` (rebuilds the Core scene and the testing-ground rooms, puts them first in the build list), `BuildList` (edits the build list without dropping scenes), `PhysicsLayerSetup` (collision matrix), `LightingTools`, `BatchTools` (headless screenshots).
- Menu items live under *Tools > Shattered Age*.

### Tests (built)
`Tests/PlayMode/`, `ShatteredAge.Tests` (assembly `ShatteredAge.Tests.PlayMode`)
- `TestWorld` (shared builders and physics-step waits), `CodeRooms` (rooms built as runtime scenes, an `IRoomSceneSource`), `PlayerMovementTests`, `CombatTests`, `RoomTransitionTests`, `SaveTests`, `GameFlowTests`, `MenuTests` (save tests write to a temporary folder of their own). Conventions in D11 and the `playmode-test` skill.
