# PROJECT_STATUS.md

Executive summary (audit date: 2026-12-11)
- Rough MVP progress: about 22% of the 9 listed MVP components are substantially implemented (3 of 9 could be considered partial or better).
- 1. No character, HP, skill, or character-selection implementation exists; the GDD's central Rift powers are entirely absent.
- 2. The AI is a pair of movement branches, not an FSM, and it has no Rookie/Tactical/Elite profiles or reaction-time tuning.
- 3. Goal handling is guarded against double scoring, but the match model is point-based (`MaxScore: 2`) rather than HP-based and has no bumper arena or level flow.

## 1. Project structure

### 3-level Assets overview
```text
Assets/
  Art/
    Bg.png
    BgBorder.png
    BgBorderPU.png
    PlayerBlue.png
    PlayerRed.png
    Puck.png
    UI/
      BlackBars.png
      BlueBars.png
      HCt0dPhbQAAiGzl.jpg
      MessageBars.png
      Nahida Silhouette.png
      RedBars.png
  Casual Game Sounds U6/
    CasualGameSounds/
      DM-CGS-01.wav through DM-CGS-50.wav
      license.pdf
  Fonts/
    mplus-1m-*.ttf
    mplus-1m-*.asset
  Scenes/
    Main Menu.unity
    main.unity
  Script/
    MainScene/
      AiScript.cs
      AudioManager.cs
      PlayerMovement.cs
      PuckScript.cs
      ScoreScript.cs
      UiManager.cs
    MenuScene/
      MainMenu.cs
    Types/
      Boundary.cs
  Settings/
    Lit2DSceneTemplate.scenetemplate
    Renderer2D.asset
    UniversalRP.asset
  TextMesh Pro/
    Documentation/
    Fonts/
    Resources/
    Shaders/
    Sprites/
  Puck Material.physicsMaterial2D
```
Third-party/third-party-like content includes the `Casual Game Sounds U6` and TextMesh Pro folders. The project has no `Assets` prefabs or team-written ScriptableObjects found. The Unity settings template scene `Assets/Settings/Scenes/URP2DSceneTemplate.unity` is present but is not in Build Settings.

### Scenes and build order
| Order | Scene | Build status |
|---|---|---|
| 0 | `Assets/Scenes/Main Menu.unity` | Enabled |
| 1 | `Assets/Scenes/main.unity` | Enabled |

No Level 1/2/3 scenes or character-selection scene are in Build Settings.

### Important assets in use
- Prefabs: no `.prefab` files found; gameplay objects are scene-authored in `main.unity`.
- ScriptableObjects: none found.
- Physics material: `Assets/Puck Material.physicsMaterial2D`: friction `0`, bounciness `0.75`.
- Sprites: arena, puck, blue/red striker, and UI sprites under `Assets/Art/`.
- Main-scene audio assignments:
  - puck collision: `DM-CGS-21.wav`
  - goal: `DM-CGS-26.wav`
  - win: `DM-CGS-12.wav`
  - lose: `DM-CGS-43.wav`
- Fonts: M+ 1m fonts and TextMesh Pro assets; no BGM asset is assigned.

### Packages and settings
- Unity: `2023.1.22f1` (`c1416845ad01`).
- Key packages: URP `15.0.7`, TextMesh Pro `3.0.6`, 2D Feature `2.0.0`, UGUI `1.0.0`, Test Framework `1.3.9`, Visual Scripting `1.8.0`. Full package list is in `Packages/manifest.json`.
- Physics2D: gravity `(0, -9.81)`; velocity iterations `8`; position iterations `3`; max linear translation `100`; default contact offset `0.01`; full collision matrix is all `true` (no layer exclusions configured).
- Tags: `AiGoal`, `PlayerGoal`.
- Layers: default layer layout; no named gameplay or UI-specific custom layers beyond UI.
- Input: Legacy `InputManager`/`Input.GetMouseButton`; no evidence of the new Input System package or PlayerInput component. `Fire1` also accepts `mouse 0`.

## 2. Script inventory

| Path | Class | Responsibility | Dependencies | Attached to |
|---|---|---|---|---|
| `Assets/Script/MainScene/PuckScript.cs` | `PuckScript` | Scores goals once, caps puck speed, and resets rally position after a delay. | `ScoreScript`, `AudioManager`, `PuckScript.WasGoal`; Rigidbody2D. | `Puck` in `main.unity`; scene values include `MaxSpeed: 30`. |
| `Assets/Script/MainScene/PlayerMovement.cs` | `PlayerMovement` | Moves the player's mouse-held striker within a boundary rectangle. | `Boundary`, Camera, Rigidbody2D, sprite bounds. | `PlayerRed` in `main.unity`; boundary holder serialized as `PlayerRedBoundaryHolder`. |
| `Assets/Script/MainScene/AiScript.cs` | `AiScript` | Moves the AI toward the puck or defensive starting area using two movement branches. | `PuckScript.WasGoal`, puck Rigidbody2D, `Boundary`, player and puck boundary holders. | `PlayerBlue` in `main.unity`; `MaxMovementSpeed: 15`. |
| `Assets/Script/MainScene/ScoreScript.cs` | `ScoreScript` | Stores player/AI points, updates score text, and triggers the restart canvas at `MaxScore`. | `UiManager`, TMP texts. | `SceneManager` object in `main.unity`; `MaxScore: 2`. |
| `Assets/Script/MainScene/UiManager.cs` | `UiManager` | Displays win/lose state, restarts match components, pauses time, and returns to scene 0. | `AudioManager`, `ScoreScript`, `PuckScript`, `PlayerMovement`, `AiScript`. | Main scene UI manager object in `main.unity`. |
| `Assets/Script/MainScene/AudioManager.cs` | `AudioManager` | Plays one-shot collision, goal, win, and lose clips. | `AudioSource`, assigned `AudioClip` fields. | Scene audio/manager object in `main.unity`. |
| `Assets/Script/MenuScene/MainMenu.cs` | `MainMenu` | Loads the main game scene asynchronously or quits the application. | `SceneManager`, UnityEditor API under an editor-only branch. | `Main Menu` scene objects: Play and Quit buttons call this component. |
| `Assets/Script/Types/Boundary.cs` | `Boundary` | Stores top/down/left/right boundaries for striker/AI clamping. | Struct with no class dependencies. | Constructed in `PlayerMovement.Start` and `AiScript.Start`; no standalone attachment. |

### Component flow
- `PuckScript.OnTriggerEnter2D` receives goal triggers, calls `ScoreScript.Increment`, sets `PuckScript.WasGoal`, starts a one-second reset coroutine, and asks `AudioManager` to play the goal sound.
- `ScoreScript.Increment` updates score text and invokes `UiManager.ShowRestartCanvas` when a score reaches `MaxScore`.
- `UiManager.ShowRestartCanvas` sets `Time.timeScale = 0`, swaps canvases, and plays win/lose audio. `RestartGame` restores time, resets scores, centers the puck, and resets both strikers.
- `PlayerMovement.Update` reads mouse input, tests whether the initial click began on the striker, and drives `Rigidbody2D.MovePosition` inside a marker-derived rectangle.
- `AiScript.FixedUpdate` checks `PuckScript.WasGoal`; while active, it branches on puck position and moves toward the puck or defensive starting area.
- `PuckScript.FixedUpdate` clamps velocity in place; `OnCollisionEnter2D` plays a collision sound.
- `MainMenu.PlayGame` loads build index `1`; `UiManager.BackToMenu` loads build index `0`.
- There is no singleton or event bus. Cross-component references are serialized Inspector fields, and `PuckScript.WasGoal` is the only static shared match-state signal.

## 3. Status per MVP component

| MVP component | Status | Evidence and missing work |
|---|---|---|
| 1. Classic Arena: puck cannot escape bounds | **DONE** | `main.unity` has `Barrier` and goal holder objects with collider components. The arena is bounded by scene geometry rather than code-level clamping. Missing: no explicit perimeter check and no assurance against high-speed tunneling; goal exits are intentionally separate triggers. |
| 2. Mouse control and puck physics: player half, puck speed cap | **PARTIAL** | `PlayerMovement.Update` clamps mouse positions using `Boundary` in `Assets/Script/MainScene/PlayerMovement.cs:29-42`; `PuckScript.FixedUpdate` clamps velocity to `MaxSpeed` in `PuckScript.cs:67`. Evidence scene values: `MaxSpeed: 30`, boundary marker area. Missing: no puck half/bounce-floor clamp, drag/damping tuning is not visible, and no runtime speed/health tuning UI. |
| 3. Goals, HP, rally reset: exactly once, reset works | **PARTIAL** | `PuckScript.OnTriggerEnter2D` uses `if (!WasGoal)` and sets `WasGoal = true` before reset, in `PuckScript.cs:21-40`; reset after `WaitForSecondsRealtime(1)` in `PuckScript.cs:45-61`. Missing: there is no HP model, only points to `MaxScore: 2`; reset does not reset puck velocity until after delay and it only repositions one side based on who scored. Exactly-once guard is present. |
| 4. Basic AI FSM: states/profiles | **PARTIAL** | `AiScript.FixedUpdate` has defensive behavior (`Puck.position.y < puckBoundary.Down`) and chase behavior (`Puck.position.y >= puckBoundary.Down`) in `AiScript.cs:38-70`. Missing: no enum/state machine, entry/exit transitions, Rookie/Tactical/Elite profiles, reaction-time parameter, or difficulty selector. |
| 5. Three character skills | **NOT STARTED** | No Volt, Bastion, or Phantom classes, skill fields, cooldown timers, activation keys, UI states, or counterplay exist. `not found`. |
| 6. Bumper Arena | **NOT STARTED** | No bumper objects, bumper-tag logic, alternate arena scene, or arena selection exist. `not found`. |
| 7. HUD: HP, character, skill/cooldown | **NOT STARTED** | `main.unity` has score text and win/lose UI, but no HP, character name, skill status, or cooldown UI. `not found`. |
| 8. Audio: puck/goal/skill, BGM | **PARTIAL** | `AudioManager` and `main.unity` assign puck, goal, win, and lose clips in `AudioManager.cs:17-35` and scene lines 1768-1771. Missing: any skill SFX and BGM; no audio mixer or volume controls found. |
| 9. Menu/level flow: menu, character select, Levels 1-3, end flow | **PARTIAL** | Main menu Play/quit actions exist in `MainMenu.cs:10-22`; win/lose/restart/menu buttons exist in `UiManager`. Missing: character selection, Level 1-3 progression, level scenes, and win/lose distinction by an HP match rather than score; no direct level menu. |

## 4. Hardcoded values

| Parameter | Value | File:line | Editable from Inspector? |
|---|---|---|---|
| Puck maximum speed | `30` | `main.unity:807`; `PuckScript.cs:10,67` | Yes, serialized `MaxSpeed` |
| Puck physics friction | `0` | `Assets/Puck Material.physicsMaterial2D:10` | Yes, in Physics Material asset |
| Puck bounciness | `0.75` | `Assets/Puck Material.physicsMaterial2D:11` | Yes, in Physics Material asset |
| Puck rebound damping | No explicit value; uses Rigidbody2D/physics material behavior | `Puck Material.physicsMaterial2D` | `not found` as a gameplay parameter |
| Puck reset delay | `1` second (`Realtime`) | `PuckScript.cs:48` | No |
| Match target score | `2` | `main.unity:1644`; `ScoreScript.cs:14` | Yes, serialized `MaxScore` |
| Starting HP | `not found` | `not found` | No |
| HP lost per goal | `not found` | `not found` | No |
| Player striker movement area | Up `-0.96`, Down `-8.72`, Left `-4.48`, Right `4.45` in scene coordinates | `main.unity:709645268`, `2070062312`, `101399468`, `1949745958` | Position area is editable via scene marker transforms, but not as a numeric field |
| AI maximum movement speed | `15` | `main.unity` (serialized at AI component); `AiScript.cs:5,59,70` | Yes, serialized `MaxMovementSpeed` |
| AI defensive movement multiplier | `10%-30%` of `MaxMovementSpeed` | `AiScript.cs:49-50` | No |
| AI chase movement multiplier | `40%-100%` of `MaxMovementSpeed` | `AiScript.cs:59` | No |
| AI random target X offset | `-1` to `1` | `AiScript.cs:46` | No |
| AI reaction time | `not found` | `AiScript.FixedUpdate` runs every FixedUpdate; no delay parameter | No |
| AI player-boundary area | Up `-0.96`, Down `-8.72`, Left `-4.48`, Right `4.45` | `AiScript.cs:25-31`; `main.unity:192469732` and child transforms | Marker transforms editable; not a serialized numeric field |
| AI puck-boundary area | Up world `9.61`, Down world `-0.02`, Left world `-5.38`, Right world `5.43` | `AiScript.cs:33-36`; `main.unity:1314096167` and child transforms | Marker transforms editable; not a serialized numeric field |
| Physics2D gravity | `(0, -9.81)` | `ProjectSettings/Physics2DSettings.asset:4` | Project settings, not Inspector on gameplay component |
| Player striker activation | Left mouse held | `PlayerMovement.cs:29` | No |
| Skill activation key | `not found` | `not found` | No |
| Volt skill cooldown/duration/effect | `not found` | `not found` | No |
| Bastion skill cooldown/duration/effect | `not found` | `not found` | No |
| Phantom skill cooldown/duration/effect | `not found` | `not found` | No |

## 5. Answers to the GDD open questions

- Skill key: **not decided in code**; no skill key exists.
- Starting HP: **not decided in code**; no HP system exists.
- HP lost per goal: **not decided in code**; goals increment points instead.
- Volt effect/duration: **not decided in code**; no Volt implementation.
- Bastion effect/duration: **not decided in code**; no Bastion implementation.
- Phantom effect/duration: **not decided in code**; no Phantom implementation.
- Player/AI path area: partially decided implicitly by scene marker coordinates. Player bounds are about `x [-4.48, 4.45]`, `y [-8.72, -0.96]`; AI puck bounds are about `x [-5.38, 5.43]`, `y [-0.02, 9.61]`.
- Which arena Level 2 uses: **not decided in code**; no level selection or Level 2 implementation exists.
- AI numbers: only one unspecialized `MaxMovementSpeed: 15` and random movement multipliers. No Rookie/Tactical/Elite values exist in code.
- Match score: the implicit decision is two points to win, in `main.unity:1644`, not an HP rule.

## 6. GDD vs code discrepancies

### Exists in code but not evidenced in the GDD context
- The `PuckScript.WasGoal` static flag is a global, one-shot rally-state guard.
- Two red/blue visual strikers and a blue/red score display.
- Realtime 1-second goal pause/reset.
- A random `offsetXFromTarget` for defensive AI behavior.
- Win/lose restart canvas and back-to-menu behavior.
- Static all-layers collision matrix and legacy Input Manager.

### In the GDD but absent from code
- HP instead of/in addition to score.
- Volt, Bastion, Phantom characters and skills.
- Character selection.
- Skill cooldown/status HUD.
- Rookie/Tactical/Elite AI profiles.
- True DEFEND_INTERCEPT and ATTACK FSM states.
- Bumper arena.
- Levels 1-3 and level flow.
- Main-menu level/character flow beyond Play/Quit.
- BGM and skill SFX.
- Windows build delivery verification.

### Out-of-MVP work already started
- No clear out-of-MVP feature was identified. The settings/template scenes and social-media-style image assets appear to be polish/template content, but no specific extra gameplay feature is implemented.

## 7. Technical issues and risks

Ordered by impact:
1. **No HP/match-state model and no GameManager-equivalent FSM:** `ScoreScript` owns only score and UI; `UiManager` owns restart, while `PuckScript.WasGoal` owns rally state. Fragile for a GDD HP-based, character-skills, and level design.
2. **No defender FSM or AI difficulty profiles:** `AiScript.FixedUpdate` is an ad hoc branch with random multipliers, and no Rookie/Tactical/Elite values exist. This is a major gameplay/MVP gap.
3. **Goal/rally reset is stateful and can expose a second goal window:** `PuckScript.WasGoal` is set only after the first trigger and reset after one second, but the puck and AI keep their collision logic active during the delay. No visual/physical freeze is added beyond `WasGoal` stopping AI movement. The intent to prevent double scoring is present.
4. **Puck tunneling risk:** `PuckScript.FixedSpeed` only clamps velocity to `30`; Unity 2D simulation is in discrete mode, and the puck collider/material do not set a continuous collision mode in the visible scene. High-speed crossings through thin goal/wall colliders remain possible.
5. **Puck and striker references can remain null:** public serialized fields are dereferenced in `PuckScript.OnTriggerEnter2D`, `OnCollisionEnter2D`, `AudioManager.Start`, `ScoreScript.Increment`, and `UiManager` methods; null checks are absent.
6. **Repeated `GetComponent` calls:** `PlayerMovement.Update` calls `GetComponent<SpriteRenderer>()` every Update; `GetComponent<Rigidbody2D>()` is used in Start but is not a per-frame risk. Cache the SpriteRenderer and mark missing serialized references in-editor.
7. **Camera/null and input fragility:** `PlayerMovement.Update` dereferences `Camera.main`; no fallback or no-camera check exists.
8. **Physics world uses gravity:** `Physics2DSettings.asset:4` has `(0, -9.81)`, despite the intended top-down arena. No explicit puck Rigidbody gravity setting was identified in code; if enabled in scene, gravity will pull the puck down and affect reset/physics behavior.
9. **Magic numbers scattered:** max speed `30`, max score `2`, AI speed `15`, random ranges, reset delay `1`, and boundary coordinates are split across scene transforms and scripts.
10. **Potential cross-scene stale time scale:** `UiManager.ShowRestartCanvas` sets `Time.timeScale = 0`; `BackToMenu` resets it to `1`, but an external scene load or application exit could not reliably recover if UI calls fail.
11. **No compile diagnostics found in VS Code/Pylance:** `get_errors` reported no C# diagnostics, but this is not a Unity build. The project may still fail in the Unity editor due to missing serialized references or asset/import issues that static diagnostics cannot detect.
12. **No TODO/FIXME/HACK/XXX comments:** no leftover team TODO markers were found.
13. **No prefabs or duplicate gameplay scene variants:** duplication is lower, but scene-authored components make level variants harder to add; no duplicate scripts were found.

## 8. Recommended next steps

1. **Decide and implement the match contract.** Confirm whether score remains or HP replaces it, starting HP, and HP lost per goal. This is required before writing a real match GameManager. **Needs Designer decision.**
2. **Create a small match controller and rally state machine.** Centralize score/HP, goal lock, countdown/reset, restart, and win/lose state. Replace `PuckScript.WasGoal` as the only global state. This depends on step 1.
3. **Fix/complete physics and arena rules.** Choose and add explicit collider/boundary behavior, verify continuous collision for the puck, turn gravity off for top-down motion, and cache the mouse SpriteRenderer. **Needs Designer decision only for final arena dimensions and max puck speed.**
4. **Implement a real DEFEND_INTERCEPT/ATTACK AI state machine.** Add explicit transitions and separate Rookie, Tactical, and Elite parameter profiles. **Needs Designer decision for profile values and reaction times.**
5. **Implement character and skill data model.** Choose the skill activation key, cooldown/duration/effect for Volt, Bastion, and Phantom, and build `CharacterData` or an existing ScriptableObject pattern. **Needs Designer decision.**
6. **Complete HUD and menu flow.** Add HP, character, skill icon/status/cooldown, character selection, Level 1-3 flow, and explicit win/lose/return UI. This depends on steps 1 and 5.
7. **Build bumper arena and level 2 mapping.** Decide whether Level 2 is Classic or Bumper and add the alternate scene/data. **Needs Designer decision.**
8. **Finish audio and Windows verification.** Add skill SFX and BGM, expose volume settings if required, then create and test a Windows build rather than relying on static code diagnostics.
