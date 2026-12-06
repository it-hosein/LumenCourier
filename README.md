# Lumen Courier

Lumen Courier is a 2D endless runner about a lantern-powered courier navigating a city after dark. Jump over ground hazards, crouch under low drones, fire lantern pulses, and collect signals to keep a score chain alive. Dash gives a short forward surge, slows your fall in midair, and recharges faster when you collect a signal.

## Play

Download the [editable Unity project archive](https://github.com/it-hosein/lumen-courier-unity/blob/main/LumenCourier-Source.zip) if you are viewing the GitHub repository. Unzip it, open the extracted `LumenCourier` folder in **Unity 6000.6.3f1**, and let the packages import. Open `Assets/Lumen/Scenes/MainMenu.unity` and press Play. The Windows build command is **Lumen Courier → Build Windows Player**.

| Action | Keyboard | Gamepad |
|---|---|---|
| Jump | W, Up Arrow, or Space | South button |
| Dash | D, Right Arrow, or either Shift | Right shoulder |
| Crouch | Hold Down Arrow or S | Hold D-pad Down or Left Stick Down |
| Fire | Hold F | Hold West button |
| Pause or resume | Escape | Start |
| Navigate menus | Arrow keys, Tab or Shift+Tab | D-pad or left stick |
| Confirm a menu item | Enter | South button |
| Go back from a submenu | Escape | East button |

Rare pink hearts restore one missing power cell, up to three. Lantern pulses destroy drones in one hit and ground hazards in two hits. Keyboard focus is outlined in gold and mouse hover in mint.

| Route | Rules |
|---|---|
| Tidal Observatory | Flooded rooftops and balanced acceleration |
| Ember Viaduct | Faster starting pace and stronger gravity |
| Frost Archive | Lower gravity and longer jumps |

| Mission | Goal |
|---|---|
| Free run | Go as far as the three power cells allow |
| Time trial | Survive 45 seconds |
| Signal relay | Recover 18 signals |

## Project layout

- `Assets/Lumen/Scenes` contains the main menu and three playable scenes.
- `Assets/Lumen/Resources/Lumen/Prefabs` contains the courier, both hazards, the signal collectible, and the energy heart. The route settings in the adjacent `Routes` folder control speed, gravity, colors, and scenery.
- `Assets/Lumen/Animations` contains editable Run, Jump, Dash, Crouch, Shoot, Hit, DefeatFall, and Death clips and the Animator state machine.
- The Run clip uses eight distinct poses and increases cadence as a route speeds up. On a fatal airborne collision, the courier falls to the floor, then the Animator plays the kneeling defeat pose before the results appear.
- `CourierControls.inputactions` is the New Input System action asset. The Canvas menus also use `InputSystemUIInputModule`.
- `RunDirector` handles encounters, scoring, and mission state. The ground hazard, aerial hazard, and signal share the `Interactable` base. Records are saved with PlayerPrefs for each route and mission.

## Credits

Prototype design, implementation, route illustrations, collectible art, and synthesized audio were developed with OpenAI Codex. The home-menu key art and courier frames were generated with the built-in OpenAI ImageGen tool and imported under `Assets/Lumen/Resources/Lumen`. The user-provided artwork supplied the sprite reference. The prompts requested the same teal hood, mint visor eyes, long patterned orange scarf, brass lantern, and weathered mechanical limbs, with dimensional lighting and realistic cloth and metal textures. The two updated run sheets use a transparent background and a right-facing three-quarter view. Each sheet covers a heel strike, weight transfer, midstance, and toe-off with alternating leading legs and counter-swinging arms. [Unity Input System Manual](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/manual/index.html)
