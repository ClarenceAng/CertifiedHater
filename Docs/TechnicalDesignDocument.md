# Certified Hater — Technical Design Document

**Engine:** Unity 6000.6.0f1 · **Render pipeline:** URP · **Input:** Input System · **Platform:** Windows

## 1. Overview

A first-person comedy / time-management game. The player writes reviews by mashing keys, handles distractions in the bedroom and wins forum arguments, all before midnight. The game has 5 days plus a bonus day 6.

## 2. Project structure

```
Assets/
  Scripts/            Game code (one folder per system)
  ScriptableObjects/  Games, review phrases, arguments, events, config
  Scenes/             MainMenu, Bedroom
  Prefabs/            Room, interactables, UI
  Art/  Audio/  UI/   Models, materials, textures, sounds, fonts
  Editor/             Scene/asset builder and build script
  Tests/PlayMode/     Automated play mode tests
Docs/                 Documentation
Tools/                Art generation script
```

## 3. Game flow

`MainMenu` → `Bedroom` (day intro → playing → midnight or sleep → results) → next day → … → final results after day 5 → bonus day 6.

| Phase | Clock | Input |
|---|---|---|
| Intro | stopped | none |
| Playing | running | yes |
| Paused | stopped (`Time.timeScale = 0`) | menu only |
| Day over | stopped | results screen only |

## 4. Scripts

### Core
| Script | Purpose |
|---|---|
| `GameManager` | Starts the day, handles pause, day end and scene navigation. |
| `TimeManager` | In-game clock from 8:00 AM to midnight (600 real seconds). Fires the day-end event. |
| `ScoreManager` | Score, reputation and daily stats (`DayStats`). |
| `GameSession` | Keeps campaign progress between scenes and saves it with PlayerPrefs. |
| `SceneLoader` | Fades and loads scenes asynchronously. |

### Player and interaction
| Script | Purpose |
|---|---|
| `PlayerController` | First-person movement, mouse look, sprint, sitting and computer camera states. |
| `InteractionManager` | Raycasts from the screen centre, highlights objects and shows the "E" prompt. |
| `InteractableBase` | Base class for all interactable objects. |
| `InventoryManager` | Holds one item; plays eat/drink animations. |
| `TrashItem`, `TrashBin`, `DisposalBin` | Trash pickup, small bin (capacity 5) and big bin for emptying. |
| `Consumable` | Coke, burger and pizza. Coke gives a typing speed boost. |
| `ComputerInteractable`, `ChairInteractable`, `BedInteractable` | Use the PC, sit, sleep (ends the day). |

### Computer and reviews
| Script | Purpose |
|---|---|
| `ComputerManager` | PC interface and switching between apps (Hit List, Review Editor, Forum, Profile). |
| `KeyboardTypingInput` | Counts any key press as typing. |
| `ReviewManager` | Review progress, generated text from phrase lists, submission and scoring. Blocks typing during tasks and arguments. |
| `BrowseApp`, `ReviewEditorApp`, `ForumApp`, `ProfileApp` | The four PC apps. |

### Arguments
| Script | Purpose |
|---|---|
| `ArgumentManager` | Sends forum notifications; each has a 20% chance to start an argument. Handles replies, the crowd meter, escalation (5 levels), warnings and bans. |
| `ArgumentScenario`, `ArgumentConfig` | Opponents, their lines and the reply options. |
| `Censor` | Censors curse words. |

### Distractions
| Script | Purpose |
|---|---|
| `DistractionManager` | Picks a random task at random intervals, tracks deadlines and awards or removes points. |
| `DistractionEventDefinition` | Base ScriptableObject for a task type. |
| `SpawnItemDistraction`, `EmptyBinDistraction` | Spawn trash/food tasks and the full-bin task. |
| `ConsumableSpawner` | Places trash and food on the desk or floor. |

### Environment, audio, UI
| Script | Purpose |
|---|---|
| `DayNightController` | Changes sun, sky and room lights based on the clock. |
| `AudioManager`, `AudioLibrary` | Plays sound effects and music. |
| `GameSettings` | Volume, mouse sensitivity, invert Y, graphics quality, fullscreen. Saved with PlayerPrefs. |
| `HUD`, `NotificationManager` | Clock, score, task timers, prompts and pop-up notifications. |
| `MainMenu`, `PauseMenu`, `SettingsPanel`, `ConfirmDialog`, `DayResultsPanel` | Menus, exit confirmation and results screen. |

## 5. Techniques and Unity features

- **Raycasting** for selecting objects to interact with.
- **Physics and collisions** for trash (Rigidbody) and the player (CharacterController).
- **Coroutines** for camera transitions, eating animations, fades and UI effects.
- **ScriptableObjects** for all content (games, phrases, arguments, events, scoring), so content changes without code changes.
- **UI (uGUI + TextMesh Pro)**, including a world-space canvas on the monitor.
- **Input System** for movement and "any key" typing.
- **URP lighting and post-processing** for the day/night cycle, monitor glow and bloom.
- **Audio** with pooled sources and 3D ambience.
- **Scene management** with async loading and fades.
- **PlayerPrefs** for settings and save data.
- **Editor scripting** to build the scenes, prefabs and assets automatically.
- **Unity Test Framework** with 16 play mode tests.

## 6. Testing

`Assets/Tests/PlayMode/GameplayTests.cs` runs the real scenes and checks typing, submitting reviews, trash and food tasks, arguments, the 20% argument chance, pause, midnight, day progression, menus and settings. Run them from **Window → General → Test Runner → PlayMode → Run All**.
