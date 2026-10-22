# Задание №1 — Пушка и мишени: checklist

Scene: `Assets/Scenes/SampleScene.unity`. Tick each box yourself in Unity.
**[auto]** = already verified by Claude in Play Mode (2026-10-21); still worth looking at with your own eyes.

## 1. Cannon (CannonController)
- [ ] `CannonRoot` has **CannonController**, **TrajectoryRenderer**, **LineRenderer**.
- [ ] Muzzle is a separate child object named **Muzzle** (was `LaunchPoint`) and is assigned to the `Muzzle` field.
- [ ] `Launch Speed` = 35 m/s; `Points Count` (TrajectoryRenderer) = 400.
- [ ] Play: **W/A/S/D** moves the whole cannon along X/Z, **Q/E** turns it around Y.
- [ ] The cannon **can't leave the flying island**: a move is allowed only if the island collider (`Ground` = `island/mesh1`) is under the cannon's centre and under 4 points `Edge Margin` = 0.3 m around it; at the edge it slides along it. It also follows the island's relief (keeps its start height above the surface). **[auto]** driving 8 m in 6 directions: stopped at the edge every time, island still under it (e.g. x = −1.2 … 2.1, z = −1.9 … 1.5).
- [ ] The line starts at the muzzle and moves/turns with the cannon. **[auto]** after moving (3, 0, 2) and turning 30°: line start == muzzle position, line direction turned by 30°.
- [ ] **R/F** (or **↑/↓**) raises/lowers the barrel (rotation around X), 5°–80°, 30°/s; the start angle is 43°. The Muzzle turns (it sets the firing direction) and so does the barrel model (`Barrel` field = the `Cannon` mesh inside the cannon), and the line rebuilds right away. **[auto]** at 15° / 43° / 70°: muzzle angle exactly as set, red path == preview at every point (0.0000 m). Example pair: arc peak 4 m / 18 m / 35 m.
- [ ] **Space** fires.

## 2. Random mass and radius per shot
- [ ] Ranges on CannonController: mass 2–6 kg, radius 0.1–0.2 m.
- [ ] One pair (`Next Mass`, `Next Radius`) is rolled in `Start` and after every shot — the same values go to `TrajectoryRenderer.Draw` **and** `QuadraticDrag.SetPhysicalParams` (see `CannonController.Fire` / `UpdateTrajectory`).
- [ ] After each shot the HUD's bottom-left panel (`Ядро`: `m = …`, `r = …`, in random mode) shows a new pair and the line changes immediately. The Console logs `Выстрел #N: m = …, r = …`. **[auto]** 6 shots → 6 different pairs; the ball got exactly the pair the line was drawn with.
- [ ] Cannonball scale = 2r, collision mode ContinuousDynamic. **[auto]**
- [ ] The cannonball **is destroyed after any collision** (ground, balloon, anything): `Destroy On Any Hit` in `ProjectileHit` on the `core` prefab. The hit still counts, because the balloon gets its collision in the same physics step and `Destroy` only happens at the end of the frame. Old cannonballs no longer lie on the ground cutting the preview. **[auto]** the ball hit the ground at ~86 m and was gone on the next frame.

## 3. Preview = real flight
- [ ] The live preview is **blue** (`Line Color` on TrajectoryRenderer) and shows **as one solid arc**, with no gaps or dashes. (It used to show in pieces: the transparent fog planes were drawn over it. The lines now use render queue 3100/3101, so they always draw after the fog.)
- [ ] On Space, a **copy of the preview stays** in the scene (semi-transparent blue, `PreviewCopy`, lives 20 s), while the live line redraws for the next ball.
- [ ] The flying ball draws its **real path in red** (`CoreTrail` on the `core` prefab: one point per FixedUpdate, stops at first contact). The red line lies exactly on the blue copy — if it didn't, you'd see them separate. **[auto]** 4 shots: every point of the red path == the matching preview point (max difference 0.0000 m over 206–227 points).
- [ ] The cannonball lands at the end of the line (≤ 1 m). **[auto]** 6 shots, landing points 80–105 m, error 0.00 m every time.
- [ ] Preview uses `Time.fixedDeltaTime` and the same drag formula as `QuadraticDrag.FixedUpdate`.
- [ ] Line is cut by SphereCast with the ball's radius (stops on ground / targets).
- [ ] **Wind**: the `Ветер, м/с` sliders X/Y/Z (−15…+15) in the HUD set `TrajectoryRenderer.Wind`; the line bends at once and each new ball gets the same wind via `SetPhysicalParams`. **[auto]** X = 8 m/s → landing point moved 9.6 m sideways, red path == preview at every point (0.0000 m).

## 4. Flying targets (TargetSpawner)
- [ ] `TargetSpawner` → `Cannon` field = the Cannon. Distances are measured from the cannon's **start** position along the spawner's forward (+Z), so the zones stay put while the cannon drives.
- [ ] **Side fog walls** `LeftFogPlane` (x = −22) and `RightFogPlane` (x = +22): same `FogDown` material as the bottom fog, no collider (so they don't cut the preview). Assigned to `Left Fog` / `Right Fog` on the spawner.
- [ ] No visible seam between the fog planes: all four fog planes, the scene fog and the camera background are the same colour, (0.784, 0.831, 0.835). `FogUp` was a bit darker and showed as a vertical stripe between the side walls. All four fog planes are scaled ×300 (3 km), wider than the camera's view distance (1 km).
- [ ] A balloon **appears behind one wall and disappears behind the other**: it spawns 4 m + r past a wall and lives exactly `path / speed` seconds, so it's gone just past the opposite wall. **[auto]** 200 spawns: every one hidden at spawn and at despawn; in a render looking at the left wall, a balloon parked behind it was not visible.
- [ ] **Difficulty grows with hits**: at the start only close, slow "Разминка" balloons; harder types unlock as you score, and the easiest ones retire (`Unlock At Hits` / `Retire At Hits` on each type). The HUD's score panel shows `Новый тип мишени через: K`. **[auto]** checked at 0 / 3 / 5 / 9 / 12 hits: only the types from the table spawned.

  | Type | Unlock at hits | Retire at hits | Distance, m | Height, m | Speed, m/s |
  |---|---|---|---|---|---|
  | Разминка: совсем близко | 0 | 4 | 8–12 | 3–5 | 1–1.5 |
  | Близкая, низкая, медленная | 2 | 10 | 12–18 | 3–6 | 1–2 |
  | Средняя | 4 | — | 20–25 | 5–8 | 2–5 |
  | Дальняя, высокая, медленная | 6 | — | 28–33 | 10–13 | 1–2 |
  | Близкая, высокая, быстрая | 8 | — | 14–18 | 12–15 | 6–9 |
  | Дальняя, низкая, быстрая | 11 | — | 30–35 | 3–5 | 6–9 |

- [ ] **Every zone can be hit by every cannonball.** The worst ball is the light, big one (m = 2 kg, r = 0.2 m: most drag per kg). It flies only ~52 m on flat ground and reaches ~49 m at 3 m height and ~40 m at 14 m, so the zones were moved closer (the farthest corner is 35 m ahead + 22 m to the side at the wall ≈ 41 m). **[auto]** in the engine, with the worst ball forced and the cannon aimed at the farthest corners (centre and at the wall), an angle between 5° and 80° was found every time where the preview passes within 0.08–0.21 m of the point (smallest balloon radius is 0.4 m). Offline check of all zone corners for the worst and the best ball (6 kg, 0.1 m): all reachable.
- [ ] Targets are **your balloons** (`Balloon Prefabs` list: `ball`, `ball.001`, `ball.002`). The balloon model is only the picture: its own colliders and `BalloonMovement` are removed, and the envelope is fitted onto the target's SphereCollider (the basket hangs below). **[auto]** envelope half-width == collider radius == r, centres match, no extra colliders.
- [ ] At most 4 targets at once; a new one appears every 2 s while there's room. **[auto]** counter 4 → 0 after the targets are destroyed.
- [ ] Each target: random mass 1–5 kg, radius 0.4–1 m, **kinematic** Rigidbody, no gravity, horizontal speed taken from its type (table below). Kinematic = forces and impacts don't move it: the script moves it with `MovePosition` at a constant speed every physics step, so cannonballs and other balloons can't knock it off course. The mass is still set on the Rigidbody, but a kinematic body ignores it. Collisions use `ContinuousSpeculative`. **[auto]** in 1 s the balloon moved exactly its velocity; a hit on it still counts and explodes.
- [ ] Collider matches the radius (scale 2r). **[auto]** world collider radius == target radius for all 4.
- [ ] A target that isn't hit is deleted **as soon as it passes the exit point behind the opposite fog wall** (4 m + r past it; checked every physics step in `Target.FixedUpdate`). A backup timer (twice the crossing time) catches a balloon that got pushed off course.

## Camera (third person)
- [ ] `Main Camera` has **ThirdPersonCamera** (`Target` = Cannon); it follows the cannon and turns with it (Q/E).
- [ ] **Moving the mouse** orbits the camera (no button; the cursor is hidden and locked in the game window). **Esc** frees the cursor, a click in the game window captures it again. The **mouse wheel** zooms (2–60 m, 10% per notch).
- [ ] The camera never goes past a fog plane (sides, top, bottom; the `Fog Planes` list). It moves closer instead, so hidden balloons stay hidden. **[auto]** asked for 45 m to the side → camera stopped at x = −21 (wall at −22).

## 5. Optional: hit counting + painting
- [ ] Hit = a collision with an object that has `QuadraticDrag`; ground and other objects don't count.
- [ ] One target counts once (`_isHit` flag), even if the ball touches it for several frames. **[auto]** 400 physics steps after the hit → hits = 1.
- [ ] A hit balloon **explodes**: the `VFX/FX_Explosion_A_1_air` effect plays at its position scaled to the balloon's radius (`Explosion Scale Per Radius` = 1.6) and slowed down (`Explosion Speed` = 0.4 → the particles play 2.5× slower), and the balloon is removed at once. The effect object deletes itself when its particles finish. **[auto]** explosion spawned at the target's position, hits 0 → 1, balloon gone.
- [ ] **HUD** (Canvas `Canvas` + `EventSystem` in the scene, visible in Edit mode too; `GameHud` script fills in the numbers during play):
  - top-left `ScorePanel`: **СЧЁТ** (hits) and **Точность** %;
  - top-right `ControlsPanel`: WASD, Q/E, R/F, Пробел, Мышь — вращение камеры, Колёсико — зум (fixed text, edit it right in the scene);
  - bottom-left `ProjectilePanel` (**interactive**): checkbox **Случайные m и r** (on = random pair every shot, as the task requires; off = you set m 1–10 kg and r 0.05–0.4 m with the sliders and the pair stays after each shot); **Дальность по превью** (ground distance from the muzzle to the end of the line); wind sliders X/Y/Z. To use the sliders press **Esc** (frees the cursor), then click back in the game to return to the camera. Clicks on the panel don't capture the cursor, and a slider loses focus after you release the mouse (so arrows/Space keep controlling the cannon).
  **[auto]** manual m = 3 kg: r = 0.15 → range 78.5 m, r = 0.30 → 40.7 m (×0.52), which answers analysis question 1. The pair didn't change after a shot; switching back to random locks the sliders and shows the random pair.
  **[auto]** after 1 hit with 1 shot: `СЧЁТ: 1`, `Точность: 100%`; bottom panel shows the next ball's mass, radius and barrel angle.

## Scene changes made for this assignment
- `BottomFogPlane` got a **MeshCollider** — it's the "ground" where the line ends and the cannonballs land (the island collider is only ~5 m wide).
- `BalloonSpawner`, `BalloonDestoryer`, `ball` (from the previous lesson) are **disabled, not deleted**: their colliders would cut the preview line. Turn them back on if you need them.
- Main Camera is driven by `ThirdPersonCamera`, in Edit mode too (`[ExecuteAlways]`): the Game view shows the same framing before you press Play. To move it in the editor, change Yaw / Pitch / Distance on the component; dragging the camera by hand snaps it back.
- `FogUp` material colour set to the fog colour; fog planes scaled to 300.
- Added `LeftFogPlane` / `RightFogPlane`.
- `Muzzle` moved up to the top of the barrel, (-0.06, 0.75, 0.25): it used to sit 2 cm *inside* the island, so every ball spawned touching the ground.
- `TargetTemplate` removed (balloon prefabs are used instead).
- `QuadricDrag.cs` renamed to `QuadraticDrag.cs` (same GUID, the `core` prefab still works).

## Проанализируйте (answers to prepare)
1. **r × 2** (m, v the same): area A = πr² → ×4; drag force at the same speed → ×4; drag acceleration Fd/m → ×4 → range is **shorter**.
2. **m × 2** (r the same): drag force **doesn't change** (depends on ρ, Cd, A, v); drag acceleration Fd/m → **×½** → range is longer. Gravity force mg doubles, but its acceleration is still g. In a vacuum the only acceleration is g for every mass, so mass doesn't affect range.
3. **Same material:** m ∝ r³, A ∝ r² → drag acceleration ∝ r²/r³ = 1/r → the **small** ball is slowed ("blown") more.

Check on the scene: untick **Случайные m и r**, set m and r with the sliders and read **Дальность по превью**. Q1: r ×2 (m = 3) → 78.5 → 40.7 m. Q2: m ×2 with the same r → the range grows. Q3: compare small and big balls of the same material (m ∝ r³).
