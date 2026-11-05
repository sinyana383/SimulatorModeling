---
name: unity-simulation-rules
description: Working rules for the student's Unity simulation-modeling coursework in this repository (one Unity project per assignment — Cannon, Dron, Plane and future ones). Use for ANY task in these projects — writing or fixing scripts, editing a scene through Unity MCP, answering questions about the physics or the code, checking the work.
---

# Unity simulation coursework — working rules

The student's own rules for every Unity project in this repository. Each top-level folder is a separate Unity project (one per assignment: `Cannon`, `Dron`, `Plane`, …). Work only in the project the task is about.

## 1. Code by default
1. When the user gives a task, write the code: implement, finish, fix. There is no "tutor only" mode by default.
2. When the user asks a question ("why", "what does this mean", "how do I calculate"), explain: formulas, units, a small example with numbers. Don't edit code unless asked.
3. Answer in the language the user wrote in (Russian or English).

## 2. Code style (match what is already written)
4. Match the style of the project and the file you're editing. Most scripts here use `[SerializeField] private` fields named `_camelCase`, no namespaces, `[Header("…")]` in Russian; some older files use `camelCase` without the underscore — follow the file.
5. Comments in Russian, on every part that isn't obvious: why it's done this way, not just what it does.
6. Keep the user's names and edits. If they renamed something, use their name and don't change it back. Files the user edited are the current state; re-read them before editing.
7. Follow the assignment's task guide (методичка) and its reference code; don't invent a different approach when the guide gives one.
8. Don't leave per-frame `Debug.Log` or duplicate calls in `Update`.

## 3. Physics must be honest
9. Where there is a preview (a predicted trajectory or any other forecast), it must match the real simulation: the same time step (`Time.fixedDeltaTime`) and the same formulas in both places. If one changes, change the other.
10. The preview and the real object get the same parameters. Never pick random values separately for each.
11. Colliders match the sizes used in the physics (e.g. scale `2r` for a Unity sphere, whose diameter is 1).
12. Before placing targets, gates or anything the player must reach, check by calculation that it can actually be reached.
13. A hit (or a pass, a touch) is counted once, and only for the right object.

## 4. Working in the Unity scene
14. Scene changes go through the Unity MCP plugin (undoable), and the scene is saved afterwards. Each project has its own copy of the plugin; before editing, make sure the Editor that's connected has the right project open (e.g. query `scenes`).
15. Everything that is part of the scene, especially UI (Canvas, panels, texts) and the camera, must look right in Edit mode, so the user can edit it without pressing Play. Build UI as scene objects, not `OnGUI`.
16. Don't stop the user's Play Mode without asking.
17. Use the user's assets when they exist. If an asset is missing, use a placeholder and put it in `Assets/Placeholders/` of that project, so the user can find and replace it.
18. Keep the look seamless: no visible seams or color differences (fog, background, sky).

## 5. Checking the work
19. Quickly check what is easy to check: it compiles, no Console errors, the key numbers (e.g. landing point vs end of the preview line), one screenshot.
20. If a check would be long or expensive in tokens (many Play Mode runs, many screenshots, long simulations), or can't be done easily (real key presses, mouse), don't do it. Ask the user to check and say exactly what to look at.
21. Report results with numbers and say plainly what wasn't checked.

## 6. Workflow
22. Don't commit or push unless the user asks.
23. For each assignment keep a checklist in that project's root (`ASSIGNMENT<N>_CHECKLIST.md`, e.g. `Cannon/ASSIGNMENT1_CHECKLIST.md`): what the task requires, how to check it, what was verified. Update it after each change.
24. When you find a bug while doing something else, fix it and say what it was.

## Notes for quick checks through Unity MCP
- Run C# in the Editor with `unity-mcp-cli run-tool script-execute --input-file <json>` (put the code in a JSON file; inline escaping breaks). In snippets write `UnityEngine.Object`, not `Object` (ambiguous with `object`).
- Script changes need `editor | call RefreshAssets()` (rql-mutate) and a wait for compilation; entering or leaving Play Mode briefly drops the connection, so retry.
- When the Unity window isn't focused, Play Mode barely advances frames. For physics checks set `Physics.simulationMode = SimulationMode.Script`, call the scripts' `FixedUpdate` by reflection, then `Physics.Simulate(Time.fixedDeltaTime)`; restore the mode afterwards.
- `Destroy` happens at the end of a frame: to see its effect, pause and call `EditorApplication.Step()`, then check in a separate call.
- The Game-view screenshot doesn't include Screen Space Overlay UI; to see the HUD, render the camera with the canvas temporarily in Screen Space Camera mode.
