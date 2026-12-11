# Game Jam Development Guide

## Project Facts

- Unity editor: 6000.6.6f1.
- Render pipeline: URP 17.6.0, with Mobile and PC pipeline assets under Assets/Settings; the current quality tier is Mobile.
- Input: the new Input System is active (activeInputHandler: 1). An input actions asset is referenced by the project.
- Main game-content root: Assets/_GameAssets; it currently contains Scenes/SampleScene.unity. No first-party scripts or assembly definitions were found there during inspection.
- Existing art to reuse: PolyOne cartoon dog/cat assets and Synty / SyntyStudios packs (including PolygonCity, PolygonDungeon, PolygonHorrorMansion, PolygonKaiju, PolygonNightclubs, PolygonAdventure, PolygonKnights, and related packs). Treat imported packs as third-party content.
- Relevant packages include CoplayDev Unity MCP 10.3.0, Input System 1.20.0, URP/Shader Graph 17.6.0, Netcode for GameObjects 2.14.0, Multiplayer Play Mode 3.0.0, Multiplayer Tools 2.2.13, Multiplayer Services 2.3.3, uGUI 2.6.0, and Unity Test Framework 1.8.0. A dependency's presence does not prove that gameplay uses it.
- MCP status: the Unity MCP package is installed. No Unity or Blender MCP tools were exposed in the Codex session at inspection time; Unity's initialize request succeeded but tools/list returned 404. Do not claim MCP tool access until a tool is actually available and a read-only probe succeeds. No Blender MCP was detected in the project or session.

## Game Jam Priorities

Prioritize, in order: working gameplay, development speed, stability, fun, performance, visual quality, and code architecture.

- Optimize for a playable result quickly. Keep systems simple, modular, and working; avoid speculative architecture and abstraction.
- Reuse existing code, prefabs, scenes, packages, and art before creating replacements. Keep changes scoped to the requested feature.
- Expose useful tuning values in the Inspector with serialized fields.
- Avoid avoidable per-frame allocations, repeated scene searches, and other obvious performance costs.
- Make small implementation decisions independently. Ask only before critical or hard-to-reverse choices.
- Do not refactor unrelated systems. Prefer the smallest fix unless a critical defect requires broader work.

## Efficient Agent Workflow

- Inspect only files needed for the current task. Do not scan the whole project without a concrete reason.
- Avoid reading Library/, Temp/, Logs/, generated outputs, and third-party asset folders unless the task specifically requires them.
- Batch independent MCP reads when possible. Use a short script or automation for repetitive operations.
- Do not reread unchanged files. Keep planning, explanations, and reports concise.
- Use MCP for Unity editor state and scene/prefab inspection when its tools are available. Do simple file operations directly; use Computer Use only when direct file access or MCP cannot do the job.
- Never alter a scene or prefab through the Editor without checking the target and preserving user changes.

## Implementation and Validation

- Follow the project's active Input System and URP setup. Reuse the referenced input actions and existing Mobile/PC quality assets where relevant.
- Prefer small, Inspector-configurable components over global frameworks for jam features.
- After code changes, check Unity Console/compiler errors when MCP or the Editor is available. If unavailable, use a safe project-level compile check only when its setup is known; report validation limits clearly.
- Run tests only when requested or needed to verify the change. Do not change unrelated files to silence pre-existing errors.
