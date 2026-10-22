# Задание №2 — Дрон сквозь рамки: checklist

Scene: `Assets/Scenes/DroneGates.unity` (built by **Tools → Drone → Build DroneGates Scene**).
Your motor drone scene `SampleScene` is left as it is. Tick each box yourself in Unity.
**[auto]** = already verified by Claude in Play Mode through Unity MCP (2026-10-22): keys simulated with the Input System, values read from the Rigidbody. Still worth looking at with your own eyes.

## 0. Build the scene
- [ ] Open the `Dron` project in Unity 6. Console has **no compile errors** after the new scripts import. **[auto]**
- [ ] Menu **Tools → Drone → Build DroneGates Scene** → `Assets/Scenes/DroneGates.unity` opens. Console: `Сцена … собрана: 6 рамок`. **[auto]** (already built, so you can just open the scene. Running the menu again asks before overwriting.)
- [ ] New materials appear in `Assets/Materials`: `red.mat`, `gate.mat`. `whilte`, `indigo` and `orange` are reused.
- [ ] `File → Build Profiles / Build Settings` lists `Scenes/DroneGates` (needed for **R** = restart). **[auto]**

## 1. Drone on one Rigidbody (lessons 4 and 5)
- [ ] `Drone` at (0, 2.5, 0): **Rigidbody** Mass 1, Angular Damping 1, Interpolate, Use Gravity on, Is Kinematic off, no Freeze Rotation. BoxCollider (0.6, 0.15, 0.6).
- [ ] Children `Body`, `Rotor1..4`, `Nose` (red, at +Z) have **no colliders**.
- [ ] Components on `Drone`: **DroneLift**, **DroneManualAttitude**, **DroneAutoLevel**, **DroneGateContact**. Only one of each. **[auto]**
- [ ] Play, no input: the drone **hangs**. HUD `Высота` stays ≈ 2.50 m and `Верт. скорость` ≈ 0.00. **[auto]** after 6.5 s: y = 2.500, v = (0, 0, 0).
- [ ] **Space** climbs, **Left Ctrl** descends. **[auto]** Space 1 s → v_y = 7.00 m/s (climbAcceleration 7). After release it keeps rising at 7 m/s: there's no air drag, so stop it with Ctrl.
- [ ] **W** lowers the nose and the drone flies **forward (+Z)**, **S** does the opposite. **A/D** roll, the drone slides sideways. **Q/E** turn around the vertical.
- [ ] Hold W: the tilt stays at roughly **30°**, not more (pilot torque 4 vs `returnGain` 8 → 0.5 rad). Let go: the drone comes back level smoothly with no endless rocking. **[auto]** W held 2 s → tilt 29.3°, v_z = 7.1 m/s, sinking at 1.6 m/s (answer to question 3). 1 s after release: tilt 0.0°, the nose never swung past level.
- [ ] After a short **A** and 4 s without input, HUD `Наклон` < ~3°. **[auto]** A 0.3 s → 6.8°. After 4 s: 0.0°.
- [ ] Q/E still turn the drone with the stabilizer on (it doesn't block yaw). **[auto]** E 1 s → yaw 0° → 42°, tilt 0.0°.

## 2. Stabilizer switch (optional part)
- [ ] **T** toggles: HUD `Стабилизатор (T): ВКЛ / ВЫКЛ`.
- [ ] OFF + a short W: the drone **stays tilted** and keeps going (lesson 4 behaviour). ON again: it levels out. **[auto]** OFF: W 0.3 s → 8.8°, still turning, 54.6° after 1.5 s. T again → 0.1° after 3 s.
- [ ] Optional: tick/untick `Stabilize` on DroneAutoLevel in the Inspector during Play. Same effect.
- [ ] `SampleScene` (motor drone) still works: DroneAutoLevel uses the mixer when `DroneMixer` is there, otherwise `AddTorque`.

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
- `Assets/Scripts/UI/GateHud.cs`: HUD (frames, timer, touches, stabilizer, height/speed/tilt) + **R** restart. Uses UI `Text`, because TMP Essentials aren't imported in this project.
- `Assets/Scripts/Editor/DroneGatesSceneBuilder.cs`: builds the scene, and adds URP camera data so the Console stays clean.
- `ProjectSettings/EditorBuildSettings.asset`: `DroneGates` added.

**Tip for demo:** if the Game view freezes while Unity isn't the focused window, click into the Game view (Player setting *Run In Background* is off).
