# Agent Guidelines (ThreeDGameProject - Dim Time)

- **Do it yourself:** Do not ask the user to perform steps you can safely
  execute yourself (for example: running builds, regenerating Unity scenes in
  batch mode, running tests or verification scripts, or restarting an app to
  release a lock when safe to do so). Only hand off steps that genuinely require
  human input, credentials, hardware, or interactive playtesting/judgment.
- **Preserve baseline scenes:** Keep `Start Screen`, `Level 1`, `Level 2`, and
  `End Screen` untouched unless the user explicitly asks to modify them.
- **Absolute Human Uniqueness Rule:** Zero duplication of 3D platforming structures,
  layout flow, or mechanics. From a human player's perspective, every new 3D level
  must feel as distinct, creative, and unique from prior levels as Level 3 was
  from Level 2 and Level 1. Changing numerical coordinates or sprite tint colors
  on a cloned level structure is strictly forbidden.
- **Camera Sightline Rule:** Zero decorative rings, arch beams, lintels, or pillars
  between the follow camera and the player. Gate pillars and props must be placed off-lane
  (far left/right) so the central 40% camera sightline corridor is 100% unobstructed.
- **Camera Focus & Route Visibility (No Blind UX Traps):** The follow camera does not
  rotate 180°. Every next platform, jump target, or zone exit MUST be clearly visible
  within the camera's forward field of view. Never design jumps or exit routes that force
  the player to jump blindly backward or off-camera.
- **Unified Liquid Planes & Zero Z-Fighting:** Water or liquid surfaces must be constructed
  as a single, continuous horizontal plane at a unified depth. Disconnected floating water
  quads or mid-air water squares are strictly forbidden. All platform deck overlays must use
  explicit vertical offsets (+0.03f) to prevent coplanar mesh flickering (Z-fighting).
- **Unity scene safety:** When rebuilding scenes via C# Editor scripts in batch
  mode, close Unity cleanly (never force-kill unless hung), confirm
  `Temp/UnityLockfile` is gone, inspect the batch log for errors, and reopen the
  project if the user was working in it.

---

# This file should never exceed 200 lines of code, meaning, this line should never be below line number 200. This rule should be always the last one, so we could check that it does not go bellow line 200. If we need to add something to this file, we simply have to remove something less critical.
