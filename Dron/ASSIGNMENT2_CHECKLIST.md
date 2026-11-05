# Задание №2 — Дрон сквозь рамки: checklist

Scene: `Assets/Scenes/DroneGates.unity` (built by **Tools → Drone → Build DroneGates Scene**).
Your motor drone scene `SampleScene` is left as it is. Tick each box yourself in Unity.
**[auto]** = already verified by Claude through Unity MCP (Play Mode 2026-10-22; drag/wind in Edit mode 2026-11-05): keys simulated with the Input System, values read from the Rigidbody. Still worth looking at with your own eyes.

## 0. Build the scene
- [ ] Open the `Dron` project in Unity 6. Console has **no compile errors** after the new scripts import. **[auto]**
- [ ] Menu **Tools → Drone → Build DroneGates Scene** → `Assets/Scenes/DroneGates.unity` opens. Console: `Сцена … собрана: 6 рамок`. **[auto]** (already built, so you can just open the scene. Running the menu again asks before overwriting.)
- [ ] New materials appear in `Assets/Materials`: `red.mat`, `gate.mat`. `whilte`, `indigo` and `orange` are reused.
- [ ] `File → Build Profiles / Build Settings` lists `Scenes/DroneGates` (needed for **R** = restart). **[auto]**

### 0b. After switching to branch `drone/air-physics`
- [ ] Either rebuild with **Tools → Drone → Build DroneGates Scene** (overwrites your scene edits), or keep your scene:
  - add **DroneAirDrag** to `Drone`;
  - run **Tools → Drone → Add Wind Panel And Particles**. It adds `WindPanel` (bottom-left), `WindParticles` and `EventSystem` and refuses to run twice;
  - `ControlsPanel` 560 × 400 with the lines `G — …`, `V — …`, `Ветер — панель «Воздух» слева снизу`;
  - save the scene.

  **[auto]** done this way through Unity MCP (2026-11-05), scene saved, **not** rebuilt. `ControlsPanel` 560 × 400: 11 lines, all 287 characters visible.

## 1. Drone on one Rigidbody (lessons 4 and 5)
- [ ] `Drone` at (0, 2.5, 0): **Rigidbody** Mass 1, Angular Damping 1, Interpolate, Use Gravity on, Is Kinematic off, no Freeze Rotation. BoxCollider (0.6, 0.15, 0.6).
- [ ] Children `Body`, `Rotor1..4`, `Nose` (red, at +Z) have **no colliders**.
- [ ] Components on `Drone`: **DroneLift**, **DroneManualAttitude**, **DroneAutoLevel**, **DroneGateContact**. Only one of each. **[auto]**
- [ ] Play, no input: the drone **hangs**. HUD `Высота` stays ≈ 2.50 m and `Верт. скорость` ≈ 0.00. **[auto]** after 6.5 s: y = 2.500, v = (0, 0, 0).
- [ ] **Space** climbs, **Left Ctrl** descends. **[auto]** Space 1 s → v_y = 7.00 m/s (climbAcceleration 7). After release it keeps rising at 7 m/s: there's no air drag, so stop it with Ctrl. *(Measured before `DroneAirDrag`. With drag on, the speed tops out at ≈ 5.6 m/s and the drone slows down by itself; see 2b.)*
- [ ] **W** lowers the nose and the drone flies **forward (+Z)**, **S** does the opposite. **A/D** roll, the drone slides sideways. **Q/E** turn around the vertical.
- [ ] Hold W: the tilt stays at roughly **30°**, not more (pilot torque 4 vs `returnGain` 8 → 0.5 rad). Let go: the drone comes back level smoothly with no endless rocking. **[auto]** W held 2 s → tilt 29.3°, v_z = 7.1 m/s, sinking at 1.6 m/s (answer to question 3). 1 s after release: tilt 0.0°, the nose never swung past level.
- [ ] After a short **A** and 4 s without input, HUD `Наклон` < ~3°. **[auto]** A 0.3 s → 6.8°. After 4 s: 0.0°.
- [ ] Q/E still turn the drone with the stabilizer on (it doesn't block yaw). **[auto]** E 1 s → yaw 0° → 42°, tilt 0.0°.

## 2. Stabilizer switch (optional part)
- [ ] **T** toggles: HUD `Стабилизатор (T): ВКЛ / ВЫКЛ`.
- [ ] OFF + a short W: the drone **stays tilted** and keeps going (lesson 4 behaviour). ON again: it levels out. **[auto]** OFF: W 0.3 s → 8.8°, still turning, 54.6° after 1.5 s. T again → 0.1° after 3 s.
- [ ] Optional: tick/untick `Stabilize` on DroneAutoLevel in the Inspector during Play. Same effect.
- [ ] `SampleScene` (motor drone) still works: DroneAutoLevel uses the mixer when `DroneMixer` is there, otherwise `AddTorque`.

## 2b. Air drag and wind (optional extra, branch `drone/air-physics`)
`DroneAirDrag` on `Drone`: F = −½·ρ·C<sub>d</sub>·A·|v<sub>rel</sub>|·v<sub>rel</sub>, v<sub>rel</sub> = v − wind (same formula as `QuadraticDrag` in Cannon). ρ = 1.225, C<sub>d</sub> = 1. A is the box's area facing the airflow: sides 0.6 × 0.15 = 0.09 m², top 0.6 × 0.6 = 0.36 m². A tilted drone shows part of its top to the flow. Applied at the centre of mass, so it adds no torque.
- [ ] Scene: `Drone` has **DroneAirDrag**. Controls panel lists **G** and **V**. **[auto]** (see 0b).
- [ ] **Panel «Воздух»** (bottom-left, visible in Edit mode too; `WindPanel` script). **Clickable with the mouse**: the Canvas has a `GraphicRaycaster` (it was missing, so the mouse didn't reach the UI):
  - checkboxes **Сопротивление воздуха (G)** and **Ветер (V)**. They follow the keys: press G or V and the tick changes;
  - the wind as a **vector**, one slider per world axis: **X** −10…+10 m/s (right), **Y** −3…+3 m/s (up; limited, because 7 m/s² of climb can't beat a strong vertical wind), **Z** −10…+10 m/s (along the corridor). No gusts;
  - with wind on and drag off it says "без сопротивления ветер не действует": wind pushes only through drag.

  **[auto]** panel rebuilt through Unity MCP (2026-11-05): Canvas has `GraphicRaycaster`, EventSystem uses `InputSystemUIInputModule` (`DefaultInputActions`, UI/Point + UI/Click), all 10 WindPanel references filled, one panel. Edit-mode render: X = 4.0, Y = 0.0, Z = 0.0, sliders in the right places. *Real mouse clicks in Play mode: not checked, please try.*
- [ ] After clicking a slider or a checkbox, **W/A/S/D and Space still fly the drone**: keyboard navigation is off on the controls, and the selection is cleared once the mouse button is released. *Not checked: needs real key presses.*
- [ ] Defaults: drag **on**, wind **off**, wind (4, 0, 0) m/s (sideways across the corridor).
- [ ] **Wind particles** (`WindParticles`): small semi-transparent blue-grey streaks in a 24 × 8 × 24 m box around the drone. They fly at the wind's speed in world space and stretch along it. More wind gives more particles (25 per second per 1 m/s). Wind off: no new ones, the old ones fade out. A moved slider changes the streaks at once. **[auto]** Edit-mode preview with wind 4 m/s → 299 particles after 3 s, visible as faint streaks on the white ground. Check how they look in Play yourself.
- [ ] Hold W with drag on: speed stops growing at about **6.5 m/s** (top speed). Drag off: it keeps growing (45 m/s after 10 s). **[auto]** in the Editor: a copy of the drone with the tilt locked at 28.6°, the real `DroneLift` + `DroneAirDrag` code, 500 physics steps. Drag: v = (0, −1.66, 6.49) m/s. No drag: (0, −11.97, 46.96) m/s. Matches the calculation (6.50 / −1.66).
- [ ] Space with drag: climbs at most ≈ **5.6 m/s** (drag off: +7 m/s every second). Ctrl: falls at most ≈ 5.6 m/s. *Calculation only.*
- [ ] W for 2 s, then release: 5.2 m/s → 1.6 m/s 3 s later → the drone coasts to a stop by itself. *Calculation only.*
- [ ] Wind on, no input: the drone drifts with the wind (+X), ≈ 2.8 m over 3 s, the time between two frames. To hold course against 4 m/s, roll into the wind ≈ 7° (5 m/s → 11°). That's well under the 30° you get from A/D, so all frames stay reachable. **[auto]** Editor, level drone, wind on: moved 2.81 m in +X in 3 s, v = 1.60 m/s. Wind on + drag off: moved 0.00 m. The roll angles are calculation only.

## 3. Corridor of frames
- [ ] 6 frames `Frame1..Frame6` along +Z every 15 m (z = 12, 27, 42, 57, 72, 87). Opening centres at **y = 2.5, 4, 3, 5, 3.5, 4.5** (all different). **[auto]** opening bottom/top of Frame1 = 0.5 / 4.5 m.
- [ ] Each frame: 4 bar cubes **with colliders** (`Top`, `Bottom`, `Left`, `Right`), opening 5 × 4 m, bar 0.25 m. On the root: **BoxCollider Is Trigger** (5, 4, 0.5) + **Gate** with its 4 Renderers in `Frame`. **[auto]**
- [ ] `GateCourse` object: `Vehicle` = Drone, `Gates` = Frame1..Frame6 in order. **[auto]**
- [ ] Colours: next frame **yellow**, waiting **grey**, passed **green**, passed but touched **red**. **[auto]**

## 4. Flying the course
- [ ] Fly through Frame1. Counter `Рамки: 1 / 6`, the frame turns green, Frame2 turns yellow, the timer starts.
- [ ] Skipping a frame doesn't count the next one (order matters). Flying a frame **backwards** (−Z) doesn't count. **[auto]** backwards through Frame1 → 0, Frame2 first → 0, then 1…6 in order → 1…6, colours green/yellow as expected.
- [ ] Hit a bar on purpose: `Касаний: 1`, Console `Касание рамки FrameN: пролёт не чистый`, the frame turns red once passed. **[auto]** flew into Frame1 `Top` → touches = 1. Then through Frame1 → passed = 1, Clean = false, colour red.
- [ ] Fly all 6 cleanly: `ФИНИШ — чистый пролёт!`, the timer stops, Console prints the time. **[auto]** `Трасса пройдена за 3.52 с, касаний: 0 — чистый пролёт`. The timer stayed at 3.52 after the finish.
- [ ] **R** restarts the scene. **[auto]** passed 1 → 0, drone back at (0, 2.5, 0).
- [ ] Tip: fly slowly. Tap W, let it level, and brake with S before each frame. Without drag the speed doesn't stop growing by itself.

## 4b. UX extras (branch `drone/ux`, started from `drone/air-physics`)
Applied to the existing scene with **Tools → Drone → Add Finish Banner, FPV Camera, Transparent Frames** (safe to run again: nothing is duplicated). The full **Build** calls it too.
- [ ] **Finish banner** `Canvas/FinishBanner` (bottom centre, 800 × 170, `FinishBanner` script):
  - visible in **Edit mode** with sample text, so you can move and restyle it;
  - in Play it's hidden until the finish. Then it shows **«ФИНИШ! Чистый пролёт!»** (green) or **«ФИНИШ — с касаниями»** (red), plus `Время: … с · Касаний: …`;
  - it stays fully visible for `Show Time` = 4 s, then fades out over `Fade Time` = 1 s (CanvasGroup alpha);
  - the result stays in the top-left panel;
  - it doesn't block mouse clicks.
- [ ] **Transparent frames:** `gate.mat` is URP Lit **Surface Type = Transparent** (Alpha blend, no depth write). `Gate` has **Alpha** = 0.4 (0 = invisible, 1 = solid). `Gate.SetColor` keeps that alpha, so the yellow/green/red/grey colours stay see-through. The bar **colliders are unchanged**, so touches still count.
- [ ] **Camera switch C**, in your `DroneCamera`, new header *First Person (C)*:
  - **C** moves the camera onto the drone's nose (`Drone/FpvAnchor` at (0, 0.05, 0.42), just in front of the red `Nose`). The camera turns with the body like a real FPV drone, tilted up by `First Person Up Tilt` = 15°. Otherwise, with the nose down ~30° in forward flight, you'd see only the ground;
  - in first-person the mouse doesn't orbit, and the near clip plane is 0.05 m instead of 0.3 so close bars aren't cut;
  - **C** again: back to the third-person rig, which kept following the drone the whole time.
  - Without an anchor (e.g. the motor drone in `SampleScene`), C does nothing.
- [ ] Controls panel has the line `C — камера: от 3-го / 1-го лица`.

**[auto]** applied through Unity MCP (2026-11-05), scene saved:
- `DroneCamera.firstPersonAnchor` = FpvAnchor at (0, 0.05, 0.42); one FinishBanner with all 4 references filled;
- `gate.mat`: Surface = Transparent, queue 3000, alpha 0.4;
- controls panel 560 × 430, all 319 characters visible.

Edit-mode renders: frames see-through in the third-person view. The view from the nose shows the corridor through the transparent frames, and the banner sits bottom-centre without covering the «Воздух» panel. *In Play, not checked:* pressing C, the banner appearing and fading after a real finish.

## 4c. Desert outpost level (branches `drone/level` → `drone/level-route`)
Scene `Assets/Scenes/DroneOutpost.unity`, built by **Tools → Drone → Build DroneOutpost Scene** (`DroneOutpostSceneBuilder`). `DroneGates` stays as the plain, straight scene for showing the required minimum.
- [ ] The scene is a **copy of DroneGates**: drone with model, GateCourse, camera, HUD, «Воздух» panel, banner. Its straight frames are **replaced by a winding route**, and GateCourse gets the new 9 frames in order. Rebuilding picks up your latest DroneGates.
- [ ] `Ground` → **DesertSand** (a lighter copy of the pack's `Sand`; the pack asset is untouched), 1200 × 1200 m, edge never visible.
- [ ] **Route** (root `Course`, 9 frames, ≈145 m; each frame's +Z faces the way you fly):

  | # | Frame | Where | What happens |
  |---|---|---|---|
  | 1 | 5 × 4 | (0, 2.5, 12) | start, straight |
  | 2 | 5 × 4 | (0, 3, 28) | **slalom**: a column of 2 `Battery_medium` (7.8 m, can't jump it) stands on the line 1 → 2 at z = 20, fly around it |
  | 3 | 5 × 4, turned 50° | (12, 3.2, 38) | `container_big` on the line 2 → 3, fly around it; **crosswind zone** |
  | 4–5 | **3.2 × 2.6** | (16, 2, 52) / (16, 2, 60) | **through Corridor_X #1** along Z (passage 4 × 3.62 m) |
  | 6–7 | 3.2 × 2.6, turned −90° | (2, 2, 80) / (−4, 2, 80) | 90° left turn around a **Cylinder** (3 × 6 m) on the inside of the turn, **through Corridor_X #2** along X |
  | 8 | 5 × 4 | (−14, 3.5, 92) | right turn around the second **Cylinder**; **crosswind zone** |
  | 9 | 5 × 4 | (−14, 3, 106) | finish; **downdraft zone**; landing pad after it (z ≈ 118) |

  Normal frames still have two `Battery_medium` pylons. The rest of the base (torpedo dock, `Corridor_T`, capacitor, generators, containers, shield generator) and 8 silos stand away from the route under **Outpost**.
- [ ] **Wind zones** (root `WindAreas`, script **WindArea**, box trigger + blue streaks inside, gizmo box + arrow in the Scene view):

  | Zone | Size | Wind | Effect without correction |
  |---|---|---|---|
  | `CrossWind_Frame3` | 8 × 7 × 8 | (3, 0, −3.5) = 4.6 m/s across the flight | ≈1.2 m/s² sideways, ≈1.5 m drift; frame margin 2.2 m |
  | `CrossWind_Frame8` | 8 × 7 × 10 | (4, 0, 0) | ≈0.9 m/s², ≈1.8 m drift |
  | `Downdraft_Frame9` | 8 × 8 × 8 | (0, −2.5, 0) | ≈1.4 m/s² down on the 0.36 m² top; Space gives +7 m/s² |

  Zones work only through drag (G), like the panel wind, and they blow regardless of V (they're part of the track). Inside a zone the «Воздух» panel shows `Зона ветра: (x, y, z) м/с`. Zone winds add to the panel wind. The drone's own streaks (`WindParticles`) show only the panel wind now.
- [ ] **Camera inside corridors:** `DroneCamera` *Collision*. A sphere cast (radius 0.25 m) from the rig to the camera: if a roof or wall is in the way, the camera jumps in front of it, then slides back out smoothly once it's clear. Frame bars, triggers and the drone itself don't count.
- [ ] **Sky without a seam:** as before (procedural `DesertSky`, fog sampled from the horizon, two passes).
- [ ] Left out on purpose: plants, `hydroponic`, `projector*`, `Shield Core` (legacy shaders).

**[auto]** built through Unity MCP (2026-11-05):
- 9 frames (4 small with opening 3.2 × 2.6), GateCourse lists Frame1…Frame9 in order;
- 3 wind zones with the values above;
- **route check**: along a test line through all frames and around every obstacle (596 points every 0.25 m), nothing solid within 0.7 m (half the drone 0.3 + 0.4 margin). The tightest spot is the slalom column, 1.25 m free;
- the first build caught the turned container 0.6 m from the line, so the bypass point was moved;
- route ≈145 m, sharpest turn 59°, slopes ≤ 0.10;
- camera arm at Frame 4: the camera stays outside the corridor mouth and sees in;
- renders: the corridor with the small frame inside, the container + pylon at frame 3 with wind streaks, overview;
- Console: no errors.

*Not checked in Play:* actually flying the route, being pushed by the zones, the camera inside corridors. Please fly it; if a spot is too hard, tell me which frame.

## 4d. Drone model from Blender (branch `drone/model`)
- [ ] Source: your `D:\Projects\BlenderProjects\Drone.blend` (**unchanged**). All work is in the copy `D:\Projects\BlenderProjects\Drone_game.blend`.
- [ ] **Optimized:**
  - 4,506 → **2,382** triangles;
  - about 70 objects (the glTF hierarchy of empties) → **5 meshes**: `DroneBody` + 4 propellers;
  - removed the parts you can't see at drone size: internal electronics (PCB, capacitor), thin wires, small white blocks, and the antenna (it would stick ~13 cm above the collider);
  - negative glTF scales baked in, with the faces flipped where needed, so no inside-out normals;
  - smooth shading by angle (35°).
- [ ] **Materials = placeholder colours:** `indigo` frame and battery, `orange` motors and propellers (like the placeholder rotors), `red` front camera and GoPro (the "nose", shows forward), `whilte` small buttons. In Unity they're remapped by name to your `Assets/Materials/*.mat`.
- [ ] **Size and axes:**
  - scale 0.0918, so the whole model including propellers fits the BoxCollider footprint 0.6 × 0.6 m (x ±0.30, z ±0.26, y −0.02…+0.08);
  - the physics is unchanged, and a touch on a frame shows on screen exactly when it counts;
  - FBX `Assets/Models/DroneModel.fbx`: front = Unity **+Z**, rotation 0, scale 1. `Propeller_FrontLeft` at (−0.18, 0.01, +0.14);
  - import: no animation, cameras, lights or colliders.
- [ ] Each propeller has its pivot on its motor axis and is its own object. **PropellerSpin** on `Drone` turns them in proportion to the thrust (`DroneLift.Acceleration`, 5 rev/s at hover), with diagonals turning the same way.
- [ ] Scenes:
  - **Tools → Drone → Use Drone Model** adds `Drone/DroneModel`;
  - it moves the primitives into `Drone/PlaceholderVisual` (switched **off**, switch it on to go back);
  - it moves `FpvAnchor` to the red camera's lens (0, 0.06, 0.18);
  - Build DroneGates calls it too, and DroneOutpost copies DroneGates.

**[auto]** (2026-11-05, Blender MCP + Unity MCP):
- Blender preview render: colours as above, red camera at the front;
- Unity import: identity rotation, scale 1, front +Z, all 5 renderers use `Assets/Materials/*.mat`;
- DroneGates and DroneOutpost: model in, placeholders hidden (6 parts), PropellerSpin with 4/4 propellers and `Lift`, FpvAnchor (0, 0.06, 0.18), still **1** collider on the drone; both scenes saved;
- renders: close-up OK; the first-person view shows no part of the drone's own body; Console has no errors.

*In Play, not checked:* the propellers spinning faster on Space and slower on Ctrl.

## 5. Console
- [ ] The whole run has **no errors (red) and no warnings (yellow)** in Console. Only the info logs from GateCourse. **[auto]** no errors or warnings during all the play tests above.

## Oral questions — short answers to learn
1. **Why angular velocity in the stabilizer?** Return by angle alone is a spring with no damper. The body passes through level at top speed and swings forever (θ̈ = −kp·θ). The `−kd·ω` term brakes the rotation, so the swing dies out. Zero angle ≠ rotation stopped: like a pendulum at the bottom, its speed is highest there.
2. **Why `Quaternion.FromToRotation` instead of Euler angles?** It gives the shortest turn from `transform.up` to the world vertical directly as one axis + angle. No 0/360 wrap, no order-of-rotations problems, no gimbal lock. Its axis is ⟂ to up, so the correction never touches yaw.
3. **Why does a tilted drone sink even when it flies forward?** The thrust tilts with the body. Its vertical part is a·cosθ < g, so it no longer holds the weight. The rest (a·sinθ) goes sideways and becomes forward acceleration. More throttle (Space) is needed to hold height.

## What was added / changed
- `Assets/Scripts/DroneLift.cs`, `DroneManualAttitude.cs`: lesson 4 code (your style: no namespace, `body`).
- `Assets/Scripts/DroneAutoLevel.cs`: works **with or without** DroneMixer; added `Stabilize` + **T** toggle.
- `Assets/Scripts/Gates/Gate.cs`, `GateCourse.cs`: helper from the task, plus bar-touch counting (`Touches`, `Clean`, red colour).
- `Assets/Scripts/Gates/DroneGateContact.cs`: on the drone, reports a bar collision to its Gate.
- `Assets/Scripts/DroneAirDrag.cs` (branch `drone/air-physics`): quadratic drag + constant wind vector, **G** / **V** toggles, setters for the panel.
- `Assets/Scripts/UI/WindPanel.cs`: the «Воздух» panel (toggles + wind X/Y/Z sliders).
- `Assets/Scripts/WindParticles.cs`: wind streaks around the drone.
- Builder: new menu **Tools → Drone → Add Wind Panel And Particles** (also called by Build); creates an `EventSystem` with `InputSystemUIInputModule`.
- `Assets/Scripts/UI/GateHud.cs`: HUD (frames, timer, touches, stabilizer, height/speed/tilt) + **R** restart. Uses UI `Text`, because TMP Essentials aren't imported in this project.
- `Assets/Scripts/Editor/DroneGatesSceneBuilder.cs`: builds the scene, and adds URP camera data so the Console stays clean.
- `ProjectSettings/EditorBuildSettings.asset`: `DroneGates` added.
- `Assets/Scripts/DroneMixer.cs` (motor drone, `SampleScene`): comments on every non-obvious part. The default motor array size went from 6 to 4.
- `Assets/Scripts/DroneThrottle.cs` + `Drone.prefab`: `minCosTilt` 5 / 1 → **0.5**. Before, `Max(cosθ, minCosTilt)` was always ≥ 1, so tilt compensation did nothing. *Not checked in Play.*

**Tip for demo:** if the Game view freezes while Unity isn't the focused window, click into the Game view (Player setting *Run In Background* is off).

## Formulas cheat sheet (for the oral questions)
There are two drones, and some numbers differ:
- **Gates drone** (`DroneGates`, `DroneOutpost`): `DroneLift` + `DroneManualAttitude` push the whole Rigidbody. Mass 1 kg, climb +7 m/s², Angular Damping 1.
- **Motor drone** (`SampleScene`, `Drone.prefab`): `DroneThrottle` + `DroneMotorAttitude` → `DroneMixer` → 4 × `DroneMotor`. Mass 1 kg, 4 × 6 N, k = 0.05, climb +5 m/s², Angular Damping 0.05.

Both use `DroneAutoLevel` with kp = `returnGain` = 8 and kd = `dampingGain` = 3.

### 1. Thrust vs gravity
| Formula | Meaning | Numbers |
|---|---|---|
| `F = m·a` | Newton's 2nd law | — |
| `T_hover = m·g` | thrust to hang still | 9.81 N (motor drone: 2.45 N per motor) |
| `a_up = g + a_climb` | `DroneLift`: `-Physics.gravity.y + climb·climbAcceleration`, never < 0 | Space: 16.8 m/s², Ctrl: 2.8 m/s² |
| `a_vert = a·cosθ − g`, `a_horiz = a·sinθ` | thrust tilts with the body (`AddRelativeForce`) | 30° tilt, no throttle: −1.3 m/s² (sinks), 4.9 m/s² forward |
| `T = m·g / cosθ` | tilt compensation (motor drone, `DroneThrottle`, limited by `minCosTilt` = 0.5) | 30°: ×1.15 |
| `a_max = ΣT_max/m − g` | fastest climb, motor drone | 24 − 9.81 = 14.2 m/s² |
| `cosθ_max = m·g / ΣT_max` | steepest tilt that still holds height, motor drone | θ ≤ 66° |

### 2. Rotation
| Formula | Meaning |
|---|---|
| `τ = I·α` | rotational `F = m·a`. `ForceMode.Acceleration` in `DroneManualAttitude` skips `I` and sets α directly. `DroneMixer.AddAngularAcceleration` multiplies by the inertia tensor |
| `τ = r × F = (−z·T, 0, x·T)` | torque from one motor at arm `r` (from the centre of mass) |
| `τ_yaw = ±k·T` | propeller reaction torque, 0.05·2.45 = 0.12 N·m. Opposite pairs cancel at hover |
| `T_i = F/4 − τx·z_i/Σz² + τz·x_i/Σx² + τy·s_i/(4k)` | mixer formula. Exact only if `Σx = Σz = Σxz = Σs = 0` |
| equal shift of all 4 `T_i` | changes the total force, not the torque: desaturation (`preserveAttitude`) |

### 3. Stabilizer = PD controller
`α = −kp·θ − kd·ω` → `θ̈ + kd·θ̇ + kp·θ = 0` (damped oscillator; P = spring, D = damper). The Rigidbody's Angular Damping acts like extra kd.

| | Formula | Gates drone (kd ≈ 3 + 1) | Motor drone (kd ≈ 3 + 0.05) |
|---|---|---|---|
| natural frequency | `ω₀ = √kp` | 2.83 rad/s | 2.83 rad/s |
| damping ratio | `ζ = kd / (2√kp)` | 0.71 | 0.54 |
| overshoot | `e^(−πζ/√(1−ζ²))` | ≈ 4% | ≈ 13% |
| settling time | `≈ 4 / (ζ·ω₀)` | ≈ 2 s | ≈ 2.6 s |
| no overshoot when | `kd = 2√kp` | 5.66 | 5.66 |

- **Held tilt:** pilot α = 4 against kp = 8 → `θ = 4/8 = 0.5 rad = 28.6°` (the "≈ 30°" in section 1).
- **Without kd:** `θ̈ = −kp·θ` swings forever with period `2π/√kp ≈ 2.2 s`.

### 4. Air drag and wind
`F = −½·ρ·Cd·A·|v_rel|·v_rel`, `v_rel = v − v_wind`, with ρ = 1.225, Cd = 1, A = 0.09 m² (side) / 0.36 m² (top).
- **Area:** `A = A_x·|dir_x| + A_y·|dir_y| + A_z·|dir_z|` in the drone's axes, so a tilted drone shows part of its top to the flow.
- **Top speed:** drag = push. Climbing: `½·1.225·0.36·v² = 7` → **v ≈ 5.6 m/s**. Forward at 28.6°: ≈ 6.5 m/s.
- **Example:** sideways at 10 m/s: ½·1.225·1·0.09·100 = 5.5 N.
- **Wind** acts only through drag: no drag, no wind effect. Holding against 4 m/s takes a lean of ≈ 7°. The top face (0.36 m²) adds to the side face as the drone tilts.

### 5. Motor lag (motor drone)
`T += (T_cmd − T)·Δt/τ_m`, a first-order lag with `τ_m = responseTime` = 0.05 s: ~63% of a new command after 0.05 s, ~95% after 0.15 s.

### 6. Simulation step
Unity uses semi-implicit Euler with `Δt = Time.fixedDeltaTime` = 0.02 s: first `v += a·Δt`, then `x += v·Δt`. All forces are applied in `FixedUpdate`.
