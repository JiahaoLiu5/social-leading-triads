# Third-party notices

The MIT licence in [LICENSE](LICENSE) covers the source code in this repository only. It does not cover models, textures, fonts, sprites, Unity samples, or packages. Those keep the terms of their owners, listed below as far as they are known. This file is information and not legal advice.

## In short

- **Non-commercial use only** while the Ready Player Me avatars are in the project. Remove or replace `Assets/SocialLeadingTriad/Avatars/ReadyPlayerMe/` before any commercial use.
- **Keep the credits** for Ready Player Me, natcrot, Unity, and the font authors when you redistribute the assets.
- **Get your own Normcore account.** You accept the Normcore terms when you use the package.
- **Use Unity under the Unity terms.** Unity samples and packages may only be used in Unity projects.

## Assets in this repository

Paths are relative to `Assets/`.

### Ready Player Me avatars

| | |
|---|---|
| Path | `SocialLeadingTriad/Avatars/ReadyPlayerMe/` |
| Content | 14 GLB models in `Final/`, material files in `Final/Body`, `Eye`, `Hair`, and `Skin`, and 42 prefabs in `Ultimate/` |
| Origin | Made with the Ready Player Me avatar service. Every GLB names "Ready Player Me" as generator and copyright holder. The service has been discontinued, so the models are included as local files |
| Owner | Ready Player Me |
| Terms | Creative Commons Attribution-NonCommercial-ShareAlike 4.0 (CC BY-NC-SA 4.0). This is the licence that Ready Player Me stated for its avatars. Its documentation site is no longer reachable, so the statement could not be checked again for this release |
| Changes | Recoloured materials and prefab variants. Treat them as adaptations under the same licence |
| What you must do | Credit Ready Player Me, use the avatars for non-commercial purposes only, share adaptations under the same licence |

Licence text: https://creativecommons.org/licenses/by-nc-sa/4.0/

### Ready Player Me rigs

| | |
|---|---|
| Path | `SocialLeadingTriad/Avatars/Rigs/Feminine_XR.fbx`, `Masculine_XR.fbx` |
| Origin | Ready Player Me Unity SDK (`com.readyplayerme.core`) |
| Owner | Ready Player Me |
| Terms | MIT, copyright 2024 Ready Player Me. Full text in `SocialLeadingTriad/Avatars/Rigs/LICENSE-ReadyPlayerMe-SDK.md` |
| Also based on it | The skeleton in `SocialLeadingTriad/Prefabs/Avatar/RPM_Avatar_Rig.prefab` |
| What you must do | Keep the copyright notice |

### White room lamp

| | |
|---|---|
| Path | `SocialLeadingTriad/Environment/HexagonRoom/LightfromRoom.fbx`, `SocialLeadingTriad/Environment/RoomModel/white-room1/textures/` (`Light.mat`, `light-4k-color.png`, `light-4k-emmission.png`) |
| Origin | "White room1", https://sketchfab.com/3d-models/white-room1-26a61fba0d5d41dcbe01478de9831218 |
| Owner | natcrot |
| Terms | Creative Commons Attribution 4.0 (CC BY 4.0), https://creativecommons.org/licenses/by/4.0/ |
| Changes | The lamp was taken out of the room model |
| Note | The origin was identified from file names and the folder layout |
| What you must do | Credit natcrot, link the licence, say that it was changed |

### TextMesh Pro essentials

| | |
|---|---|
| Path | `ThirdParty/TextMesh Pro/` |
| Origin | *TMP Essential Resources* of the TextMesh Pro package |
| Owner | Unity Technologies |
| Terms | Unity Companion License |

Two parts have their own terms:

| Part | Owner | Terms |
|---|---|---|
| `Fonts/LiberationSans.ttf` and the font assets made from it | Google Corporation, Red Hat, Inc. | SIL Open Font License 1.1. Full text in `Fonts/LiberationSans - OFL.txt`. Keep the notice; do not sell the font by itself; renamed versions must not use the reserved names |
| `Sprites/EmojiOne.png`, `Resources/Sprite Assets/EmojiOne.asset` | EmojiOne (now JoyPixels) | Sample sprite sheet that comes with TextMesh Pro. Not covered by the MIT licence; see the terms of the owner. It is only the default sprite asset in `TMP Settings` |

### XR Interaction Toolkit starter assets

| | |
|---|---|
| Path | `ThirdParty/XRI Starter Assets/` |
| Content | `ActionBasedControllerManager.cs`, its assembly definition, `XRI Default Input Actions.inputactions` |
| Origin | *Starter Assets* sample of XR Interaction Toolkit 2.5.4 |
| Owner | Unity Technologies |
| Terms | Unity Companion License |
| Changes | The input actions have additional bindings |

### Normcore settings

| | |
|---|---|
| Path | `Normal/` |
| Content | `Resources/NormcoreAppSettings.asset` (settings with an empty app key) |
| Origin | A settings file that Normcore adds to a Unity project. The Normcore editor plug-in may add its own settings below `Normal/Internal/` when you open the project |
| Owner | Normal VR, LLC |
| Terms | Normcore terms of service, https://normcore.io |
| What you must do | Use your own account and app key. The Normcore terms restrict redistribution of Normcore and its components. The plug-in itself is not included; Unity downloads it from the Normal registry |

### Unity templates and generated settings

`Plugins/Android/AndroidManifest.xml` and `mainTemplate.gradle` follow Unity's default templates. `XR/` and `XRI/` contain settings that Unity packages generate. Owner: Unity Technologies.

## Source files with external origins

These files were adapted for this project. Their origins, as far as known:

| File (below `Assets/SocialLeadingTriad/Scripts/`) | Origin | Terms |
|---|---|---|
| `HandTracking/RpmHandDriver.cs` | The joint-to-bone map follows the sample script in the Ready Player Me documentation for XR Hands | No separate licence text is known. The Ready Player Me Unity SDK is under MIT |
| `Avatar/IKFootSolver.cs` | Follows the procedural foot placement known from Unity's prototype series and VR body tutorials | No licence text is recorded |
| `Avatar/IKTargetFollowVRRig.cs` | Follows the VR body mapping known from Unity VR tutorials | No licence text is recorded |

## First-party assets

Scenes, prefabs, the hexagonal room with its textures (`SocialLeadingTriad/Environment/HexagonRoom/`, except the lamp), boards, panels, and `ConfirmButton.png` were made for this project at the Virtual Embodiment Lab. The room was modelled and textured by Zewuzi Meng. The source materials used for the textures are not recorded. The MIT licence covers source code; no separate licence is stated for these assets. Ask through a GitHub issue before you reuse them outside this project.

## Packages that Unity downloads

Not included in this repository. Versions come from `Packages/manifest.json`; licence names come from the licence file in each package.

| Package | Version | Owner | Licence |
|---|---|---|---|
| `com.normalvr.normcore` | 2.12.0 | Normal VR, LLC | Normcore terms of service |
| `com.unity.animation.rigging` | 1.2.1 | Unity Technologies | Unity Companion License |
| `com.unity.cloud.gltfast` | 6.0.1 | Unity Technologies and the glTFast authors | Apache License 2.0 |
| `com.unity.ide.visualstudio` | 2.0.22 | Unity Technologies, Microsoft Corporation | MIT |
| `com.unity.inputsystem` | 1.7.0 | Unity Technologies | Unity Companion License |
| `com.unity.profiling.core` | 1.0.3 | Unity Technologies | Unity Companion License |
| `com.unity.test-framework` | 1.1.33 | Unity Technologies | Unity Companion License |
| `com.unity.textmeshpro` | 3.0.6 | Unity Technologies | Unity Companion License |
| `com.unity.ugui` | 1.0.0 | Unity Technologies | Unity Companion License |
| `com.unity.xr.hands` | 1.3.0 | Unity Technologies | Unity Package Distribution License |
| `com.unity.xr.interaction.toolkit` | 2.5.4 | Unity Technologies | Unity Companion License |
| `com.unity.xr.management` | 4.5.0 | Unity Technologies | Unity Companion License |
| `com.unity.xr.openxr` | 1.9.1 | Unity Technologies | Unity Companion License (source), Unity Package Distribution License (rest) |

Resolved as dependencies: `com.unity.burst` 1.8.11 (Unity Companion License and Unity Package Distribution License), `com.unity.editorcoroutines` 1.0.0, `com.unity.mathematics` 1.3.1, `com.unity.xr.core-utils` 2.2.3, `com.unity.xr.legacyinputhelpers` 2.1.10 (all Unity Companion License), `com.unity.ext.nunit` 1.0.6 (NUnit), and the built-in Unity modules.

Unity and its packages also fall under the Unity terms of service.

## Trademarks

Unity, Meta Quest, Normcore, Ready Player Me, and other names belong to their owners. This project is not affiliated with or endorsed by them.
