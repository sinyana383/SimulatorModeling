# Задание №3 — Самолёт «Кукурузник»: checklist

Scene: `Assets/Scenes/SampleScene.unity` (your scene, edited through Unity MCP and saved).
Tick each box yourself in Unity. **[auto]** = Claude checked it through Unity MCP on 2026-11-05. The physics was stepped by script (`Physics.Simulate`), and pilot input was written straight into the rudder deflections, because an unfocused Editor doesn't pass keys to the Input System. **Keys themselves were not checked. Check them yourself (section 4).**

## 1. Plane body
- [ ] `Plane` → **Rigidbody**: Mass 500, Linear Damping 0.02, Angular Damping 0.2, **Interpolate**, **Continuous Dynamic**. **[auto]**
- [ ] Centre of mass (0, 0, 0) and inertia (2000, 2500, 1500) kg·m² are set in `PlaneControllerGroupOne.Awake`. **[auto]** In Play mode: `I=(2000, 2500, 1500) com=(0, 0, 0)`.
- [ ] Colliders only on `Body` (fuselage) and the three wheels, all with `Assets/Materials/Slippery.physicMaterial` (static 0.02, dynamic 0.03, Minimum). Ground uses Slippery too. Visual parts (Wings, Shoulder, YawController, visual HorizontalTail, visual Propeller) **have no colliders**. Claude removed those 5 BoxColliders.
- [ ] Main wheels moved to z = −0.3 (a little behind the centre of mass, so the plane rests on the nose wheel and doesn't sit back on its tail). Nose wheel lowered to y = −0.8, so the plane stands **level** on the ground. **[auto]** at rest: pitch 0.00°.

## 2. Modules (separate components)
| Object | Component | What it does |
|---|---|---|
| `Plane` | `PlaneControllerGroupOne` | reads the Action Map, sets rudder deflections and throttle, sets CoM/inertia |
| `LeftWing`, `RightWing` | `AeroSurfaceGroupOne` | wings, 8 m² each, slope 5, zero-lift −3°, Cd0 0.03, ailerons ±4° |
| `HorizontalTail` (empty, with the script) | `AeroSurfaceGroupOne` | stabiliser 3 m², slope 4.5, zero-lift 0°, Cd0 0.02, elevator ±25° |
| `VerticalTail` | `AeroSurfaceGroupOne` | fin 1.5 m², slope 4, zero-lift 0°, Cd0 0.02, rudder ±10°, rotated so its "up" points left |
| `Propeller` (empty, in the nose) | `PlaneEngineGroupOne` | thrust 3500 N, zero-thrust speed 80 m/s, response 2 1/s; spins the visual propeller |
| `Plane` | `PlaneHudGroupOne` | telemetry into `HudCanvas/TelemetryPanel/Text` |
| `Main Camera` | `PlaneCameraGroupOne` | chase camera; **C** switches to the cockpit view (`Plane/CockpitView`) |

- [ ] Every surface: area, lift slope, zero-lift angle, drag; forces via `AddForceAtPosition` in `FixedUpdate`, using the velocity **of the surface point** (`GetPointVelocity`). Lift is `Cross(flowDir, right)` (perpendicular to the flow); drag is `−flowDir`.
- [ ] Wings have ±4° dihedral (the right wing's right end is raised, and so is the left wing's left end).

## 3. Stall
- [ ] CL drops after 15° from the zero-lift angle (wing AoA ≈ 12°) and drag grows (`AeroMath`, form drag `1.2·sin²α·stallDepth`).
- [ ] Climb hard at 40 m/s, throttle 25%, hold S: **[auto]** stall after 0.3 s (v 39 m/s, AoA 13°). The nose peaks at 43°, then drops; the plane sinks at up to −16 m/s.
- [ ] Recovery (W + throttle): **[auto]** the stall clears in 0.5 s, the plane loses ~59 m and is back to level flight at 41 m/s.
- *Why the elevator authority is 25°:* the wing lift acts right at the centre of mass, so with full elevator the AoA settles at about authority + trim. With 15°, full S gave only 10.5° AoA: the plane looped, slowed to 1.5 m/s, then slid back tail first and stalled at 70° pitch, only recovering 8 m above the ground. With 25° the stall comes as described in lesson 8. A short S tap (0.2–0.4 s) at 30 m/s still does **not** stall it. **[auto]**

## 4. Controls: `Assets/PlaneControls.inputactions`, map **Plane**
- [ ] 4 actions Value / Axis, 1D Axis composites: **Pitch** W(−)/S(+), **Roll** A(−)/D(+), **Yaw** Q(−)/E(+), **Throttle** Ctrl(−)/Shift(+). Gamepad: left stick (Y inverted) = pitch/roll, right stick X = yaw, right stick Y = throttle. **[auto]** controls resolve (`/Keyboard/w,/Keyboard/s`).
- [ ] The controller's 4 fields point to `PlaneControls/Plane/…`. **[auto]**
- [ ] **Check with keys (not verified):** Play → Shift for 2 s → `Газ` 100%, `Тяга` ≈ 3.5 kN at a standstill. Release it and the throttle **stays**. S: the nose goes up. D: roll to the right. E: the nose turns right.
- Signs: positive deflection = more lift on that surface. Elevator = −pitch (tail lift down → nose up), left wing = +roll, right wing = −roll, rudder = +yaw.

## 5. Engine
- [ ] T = 3500 · throttle · (1 − v/80): thrust **[auto]** 2.6 kN at 20 m/s, 2.0 kN at 34 m/s, 1.7 kN at 40 m/s. Smoothed with `MoveTowards` (0 → 100% in 0.5 s). Applied along the nose (`transform.forward`) at the engine position.

## 6. HUD (uGUI Text on `HudCanvas`, visible in Edit mode)
- [ ] Speed m/s and km/h, altitude, AoA, vertical speed, throttle % and thrust kN, roll / pitch / heading, g-force, red **СВАЛИВАНИЕ** when a wing stalls. **[auto]** screenshot in Edit mode.
- [ ] Standing still: g ≈ 1.0 **[auto]** (1.00); level flight ≈ 1.0 **[auto]** (0.99 in the climb).
- [ ] Top right: the controls panel. **R** restarts the scene (SampleScene is build index 0).

## 7. Scene
- [ ] Ground 4 × 4 km (scale 400), dark `Runway` 30 × 800 m with a white centre line, no collider (`Assets/Placeholders/Runway.mat`, `RunwayMarking.mat`: placeholders, replace if you like).
- [ ] The plane starts at the runway start (0, −0.3, −360), on its wheels. The camera follows it from behind and above and doesn't roll.
- [ ] Linear fog 400–1900 m in the sky's horizon colour. It only softens the ground edge a little: in Claude's screenshot the far ground is still a bit darker than the sky.

## 8. Extras (optional): wind, route, environment (2026-11-05)
Built through Unity's MCP Server under the scene object `Level`. Compiles with no Console errors **[auto]**. **None of it was flown in Play mode. Please test it with the keys.**
- [ ] **Wind:** `Level/Wind` → `PlaneWindGroupOne`: direction (world Vector3, normalised) + strength in m/s. Each `AeroSurface` subtracts `Wind.Velocity` from its point velocity. The engine uses airspeed along the nose. The HUD shows airspeed, ground speed and the wind.
- [ ] **Wind panel** (bottom left, `HudCanvas/WindPanel`, `WindPanelGroupOne`): toggle, X/Y/Z direction sliders (−1…1), strength slider 0…15 m/s, and the resulting vector. After you click, the slider is released, so A/D and W/S keep flying the plane (EventSystem with `InputSystemUIInputModule` added). **Check:** a crosswind of X = 1 at 8 m/s on the takeoff roll should push the plane sideways (friction is ~0), and the HUD's "путевая" (ground speed) should differ from "Скорость" (airspeed).
- [ ] **Route** (`Level/Course`, `PlaneCourseGroupOne` + 5 × `PlaneGateGroupOne`, openings 30 × 20 m, no colliders on the bars). A gate counts once, only in order and only in its forward direction. Colours: yellow = next, green = passed.
  - Gates: (0, 40, 350) → (0, 60, 850) → (300, 70, 1150) facing +X → (600, 45, 850) facing −Z → (600, 22, 450) facing −Z.
  - Reachable by calculation: liftoff at z ≈ −230, climb 5 m/s at 40 m/s → by Gate 1 (580 m, 14.5 s) the plane can be at ~70 m; it needs 41. The 180° turn has a 300 m radius: r = v² / (g·tan φ), so at 40 m/s that's φ ≈ 30° of bank, n ≈ 1.15 g, well below the stall. Gate 5 to touchdown: 23 m over ~300 m → a 4.4° glide path.
- [ ] **Start / finish:** green stripes ahead of the plane on runway 1 (`StartPoint`); `LandingRunway` at x = 600 (land heading −Z), orange stripes at its threshold, and a trigger `LandingZone` 30 × 5 × 800 m. The timer starts when the plane moves off. **Finish** = all 5 gates passed and the plane slows below 2 m/s inside the zone. HUD: "Рамки n/5", time, "ФИНИШ — посадка выполнена!", or "Сначала пройдите все рамки".
- [ ] **Environment** (`Level/Environment`, LowPoly Environment Pack): 568 props in total: trees (9–15 m), bushes, rocks and logs, plus 28 mountains (180–420 m) near the ground edge. Props are kept clear of both runways, their extended centrelines and the turn. Fixed random seed 3.
  - Claude switched the pack's 39 materials from Built-in `Standard` to **URP/Lit** (they rendered magenta). The pack's `Skybox` material was converted by mistake and then restored to `Skybox/Procedural`.
  - New placeholders: `Assets/Placeholders/Ground.mat` (green ground), `Gate.mat`, `StartMarking.mat`, `FinishMarking.mat`.
  - Trees and rocks keep the pack's colliders: flying into them is a real crash.

## Show at the defence (verified by script, look at it yourself)
1. **Takeoff:** Shift → 100%, at ~30 m/s tap S. **[auto]** liftoff at **31 m/s** after 8.5 s, ~130 m along the runway (800 m long); drifts 2.8 m sideways at most (runway is 30 m wide); heading 0.2°.
2. **Climb, hands off:** **[auto]** at full throttle, pitch held at 8°: ~5 m/s climb at 40 m/s. Hands off from 45 m/s at 300 m, 40% throttle, 20 s: roll 0°, pitch ≤ 8°, altitude ≥ 242 m (the teacher's test needs > 100 m after 15 s). Knocked to 20° roll and 10° pitch up, it does not tumble: roll 15° after 10 s, 8° after 30 s (slow return from the dihedral).
3. **Stall and recovery:** see section 3.
4. **HUD:** see section 6.
5. **Modules:** see the table in section 2.
- Control response at 40 m/s **[auto]**: D for 1 s → 53° roll; E for 1 s → heading +14.5°.

## Oral questions — short answers
1. **Why the surface point's velocity?** The body rotates, so the tail moves differently from the centre of mass. When the nose pitches up, the tail moves down and sees the flow from below. That restoring force is where stability and rotation damping come from; with the centre-of-mass velocity there would be none.
2. **Why a tail?** It works like a weather vane's tail: the stabiliser is far behind the centre of mass and turns the nose back along the flow in pitch, and the fin does the same in yaw. Without it the plane tumbles, and the elevator/rudder have nothing to steer with.
3. **Zero-lift angle:** the AoA at which CL = 0. A cambered wing still lifts at 0°, so its zero-lift angle is negative (−3°) and it carries the weight at level attitude (trim ≈ 44 m/s). The stabiliser is symmetric (0°), so at trim it carries almost no load and only stabilises.
- *Stall* comes from the angle of attack, not the speed: CL can't rise past CLmax = 5 · 0.26 ≈ 1.31, so Vstall = √(2mg / (ρ·S·CLmax)) = √(9810 / (1.225·16·1.31)) ≈ 19.5 m/s (~70 km/h).
- *Elevator "minus" for nose up:* a positive deflection means more lift on the tail. For the nose to go up, the tail must be pushed down.
- *Thrust limit:* the factor (1 − v/80): at 80 m/s the propeller gives nothing, so the speed can't grow without bound.
