# Задание №1 — Пушка и мишени: checklist

Scene: `Assets/Scenes/SampleScene.unity`. Tick each box yourself in Unity.
**[auto]** = already verified by Claude in Play Mode (2026-10-21); still worth looking at with your own eyes.

## 1. Cannon (CannonController)
- [ ] `CannonRoot` has **CannonController**, **TrajectoryRenderer**, **LineRenderer**.
- [ ] Muzzle is a separate child object named **Muzzle** (was `LaunchPoint`) and is assigned to the `Muzzle` field.
- [ ] `Launch Speed` = 35 m/s; `Points Count` (TrajectoryRenderer) = 400.
- [ ] Play: **W/A/S/D** moves the whole cannon along X/Z, **Q/E** turns it around Y.
- [ ] The line starts at the muzzle and moves/turns with the cannon. **[auto]** after moving (3, 0, 2) and turning 30°: line start == muzzle position, line direction turned by 30°.
- [ ] **R/F** (or **↑/↓**) raises/lowers the barrel (rotation around X), 5°–80°, 30°/s; the start angle is 43°. The current angle shows at the top left (`Угол: …°`). The Muzzle turns (it sets the firing direction) and so does the barrel model (`Barrel` field = the `Cannon` mesh inside the cannon), and the line rebuilds right away. **[auto]** at 15° / 43° / 70°: muzzle angle exactly as set, red path == preview at every point (0.0000 m). Example pair: arc peak 4 m / 18 m / 35 m.
- [ ] **Space** fires.

## 2. Random mass and radius per shot
- [ ] Ranges on CannonController: mass 2–6 kg, radius 0.1–0.2 m.
- [ ] One pair (`Next Mass`, `Next Radius`) is rolled in `Start` and after every shot — the same values go to `TrajectoryRenderer.Draw` **and** `QuadraticDrag.SetPhysicalParams` (see `CannonController.Fire` / `UpdateTrajectory`).
- [ ] After each shot the top-left box shows a new pair and the line changes immediately. The Console logs `Выстрел #N: m = …, r = …`. **[auto]** 6 shots → 6 different pairs; the ball got exactly the pair the line was drawn with.
- [ ] Cannonball scale = 2r, collision mode ContinuousDynamic. **[auto]**

## 3. Preview = real flight
- [ ] The live preview is **blue** (`Line Color` on TrajectoryRenderer) and shows **as one solid arc**, with no gaps or dashes. (It used to show in pieces: the transparent fog planes were drawn over it. The lines now use render queue 3100/3101, so they always draw after the fog.)
- [ ] On Space, a **copy of the preview stays** in the scene (semi-transparent blue, `PreviewCopy`, lives 20 s), while the live line redraws for the next ball.
- [ ] The flying ball draws its **real path in red** (`CoreTrail` on the `core` prefab: one point per FixedUpdate, stops at first contact). The red line lies exactly on the blue copy — if it didn't, you'd see them separate. **[auto]** 4 shots: every point of the red path == the matching preview point (max difference 0.0000 m over 206–227 points).
- [ ] The cannonball lands at the end of the line (≤ 1 m). **[auto]** 6 shots, landing points 80–105 m, error 0.00 m every time.
- [ ] Preview uses `Time.fixedDeltaTime` and the same drag formula as `QuadraticDrag.FixedUpdate`.
- [ ] Line is cut by SphereCast with the ball's radius (stops on ground / targets).
- [ ] Optional: set `Wind` on TrajectoryRenderer (e.g. (5, 0, 0)) — line bends, ball still lands at its end (ball gets the same wind via `SetPhysicalParams`).

## 4. Flying targets (TargetSpawner)
- [ ] `TargetSpawner` → `Cannon` field = the Cannon. Distances are measured from the cannon's **start** position along the spawner's forward (+Z), so the zones stay put while the cannon drives.
- [ ] **Side fog walls** `LeftFogPlane` (x = −22) and `RightFogPlane` (x = +22): same `FogDown` material as the bottom fog, no collider (so they don't cut the preview). Assigned to `Left Fog` / `Right Fog` on the spawner.
- [ ] A balloon **appears behind one wall and disappears behind the other**: it spawns 4 m + r past a wall and lives exactly `path / speed` seconds, so it's gone just past the opposite wall. **[auto]** 200 spawns: every one hidden at spawn and at despawn; in a render looking at the left wall, a balloon parked behind it was not visible.
- [ ] **Difficulty grows with hits**: at the start only close, slow "Разминка" balloons; harder types unlock as you score, and the easiest ones retire (`Unlock At Hits` / `Retire At Hits` on each type). The GUI shows `Попаданий: N (новый тип через K)`. **[auto]** checked at 0 / 3 / 5 / 9 / 12 hits: only the types from the table spawned.

  | Type | Unlock at hits | Retire at hits | Distance, m | Height, m | Speed, m/s |
  |---|---|---|---|---|---|
  | Разминка: совсем близко | 0 | 4 | 15–22 | 3–6 | 1–1.5 |
  | Близкая, низкая, медленная | 2 | 10 | 25–35 | 3–6 | 1–2 |
  | Средняя (как в задании) | 4 | — | 38–42 | 7–9 | 2–5 |
  | Дальняя, высокая, медленная | 6 | — | 65–80 | 14–18 | 1–2 |
  | Близкая, высокая, быстрая | 8 | — | 25–35 | 14–18 | 6–9 |
  | Дальняя, низкая, быстрая | 11 | — | 65–80 | 3–6 | 6–9 |

- [ ] Every type can be hit: aim with the barrel angle (R/F) and drive the cannon forward/back (W/S) until the arc passes through the target. At 43° the range is about 55–96 m, depending on the pair (bigger r and smaller m → more drag → shorter).
- [ ] Targets are **your balloons** (`Balloon Prefabs` list: `ball`, `ball.001`, `ball.002`). The balloon model is only the picture: its own colliders and `BalloonMovement` are removed, and the envelope is fitted onto the target's SphereCollider (the basket hangs below). **[auto]** envelope half-width == collider radius == r, centres match, no extra colliders.
- [ ] At most 4 targets at once; a new one appears every 2 s while there's room. **[auto]** counter 4 → 0 after the targets are destroyed.
- [ ] Each target: random mass 1–5 kg, radius 0.4–1 m, Rigidbody, no gravity, horizontal speed taken from its type (table below). **[auto]**
- [ ] Collider matches the radius (scale 2r). **[auto]** world collider radius == target radius for all 4.
- [ ] A target that isn't hit disappears by itself (behind the opposite fog wall).

## Camera (third person)
- [ ] `Main Camera` has **ThirdPersonCamera** (`Target` = Cannon); it follows the cannon and turns with it (Q/E).
- [ ] **Hold the right mouse button and move the mouse** to orbit; **mouse wheel** zooms (2–60 m, 10% per notch).
- [ ] The camera never goes past a fog plane (sides, top, bottom; the `Fog Planes` list). It moves closer instead, so hidden balloons stay hidden. **[auto]** asked for 45 m to the side → camera stopped at x = −21 (wall at −22).

## 5. Optional: hit counting + painting
- [ ] Hit = a collision with an object that has `QuadraticDrag`; ground and other objects don't count.
- [ ] One target counts once (`_isHit` flag), even if the ball touches it for several frames. **[auto]** 400 physics steps after the hit → `Попаданий: 1`.
- [ ] The hit target turns red, falls and disappears after 2 s. **[auto]**
- [ ] Top-left: `Выстрелов: N`, `Попаданий: M`.

## Scene changes made for this assignment
- `BottomFogPlane` got a **MeshCollider** — it's the "ground" where the line ends and the cannonballs land (the island collider is only ~5 m wide).
- `BalloonSpawner`, `BalloonDestoryer`, `ball` (from the previous lesson) are **disabled, not deleted**: their colliders would cut the preview line. Turn them back on if you need them.
- Main Camera is now driven by `ThirdPersonCamera` (its saved position no longer matters).
- Added `LeftFogPlane` / `RightFogPlane`.
- `Muzzle` moved up to the top of the barrel, (-0.06, 0.75, 0.25): it used to sit 2 cm *inside* the island, so every ball spawned touching the ground.
- `TargetTemplate` removed (balloon prefabs are used instead).
- `QuadricDrag.cs` renamed to `QuadraticDrag.cs` (same GUID, the `core` prefab still works).

## Проанализируйте (answers to prepare)
1. **r × 2** (m, v the same): area A = πr² → ×4; drag force at the same speed → ×4; drag acceleration Fd/m → ×4 → range is **shorter**.
2. **m × 2** (r the same): drag force **doesn't change** (depends on ρ, Cd, A, v); drag acceleration Fd/m → **×½** → range is longer. Gravity force mg doubles, but its acceleration is still g. In a vacuum the only acceleration is g for every mass, so mass doesn't affect range.
3. **Same material:** m ∝ r³, A ∝ r² → drag acceleration ∝ r²/r³ = 1/r → the **small** ball is slowed ("blown") more.

Check on the scene: fire a few shots and compare the line length for big-r vs small-r and heavy vs light balls (top-left box shows the pair).
