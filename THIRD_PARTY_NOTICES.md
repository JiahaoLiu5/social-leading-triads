# Third-party notices

The MIT licence in [LICENSE](LICENSE) covers the source code in this repository only. It does not cover models, textures, narration, fonts, sprites, Unity samples, or packages. Those keep the terms of their owners, listed below as far as they are known. Where a source or a term could not be confirmed, this is said. This file is information and not legal advice.

## In short

- **Non-commercial use only** while the Ready Player Me avatars are in the project. Remove or replace them (see [Ready Player Me avatars](#ready-player-me-avatars)) before any commercial use.
- **Keep the credits** for Ready Player Me, natcrot, Unity, and the font authors when you redistribute the assets.
- **Builds contain third-party content.** Every build contains all `Resources` folders, among them the 42 avatars and `Assets/For Study/Resources`. The All-in-One build also contains the narration and copies of the boards of the original scenes.
- **Get your own Normcore account.** You accept the Normcore terms when you use the package.
- **Use Unity under the Unity terms.** Unity samples and packages may only be used in Unity projects.

## Summary

| Content | Path | Owner | Covered by this project's MIT licence |
| --- | --- | --- | --- |
| Ready Player Me avatars, their pictures | `Assets/Shared/Avatars/ReadyPlayerMe`, `Assets/For Demo/Avatars/ReadyPlayerMe`, `Assets/For Demo/AllInOne/Content/Thumbnails`, `Assets/For Study/Ready Player Me` | Ready Player Me | No, CC BY-NC-SA 4.0 |
| Ready Player Me rigs and SDK types | `Assets/Shared/Avatars/Rigs`, `Assets/For Study/Compat/ReadyPlayerMe` | Ready Player Me | No, own MIT licence |
| Lamp and white room | `Assets/Shared/Environment/HexagonRoom/LightfromRoom.fbx`, `Assets/Shared/Environment/RoomModel`, `Assets/For Study/RoomModel` | natcrot | No, CC BY 4.0 |
| Narration | `Assets/For Study/Sound/Instruction Recording Triads` | see below | No |
| Character model | `Assets/For Study/VR Body/Ch42_nonPBR.fbx` and its textures | Adobe (Mixamo) | No |
| Hand models | `Assets/For Study/Lets Make a VR Game/Oculus Hands` | see below | No |
| Inter font | `Assets/For Demo/DemoKit/Fonts`, `Assets/For Demo/DemoKit/Runtime/Resources/DemoKit` | The Inter Project Authors | No, SIL Open Font License 1.1 |
| TextMesh Pro, font, sprites | `Assets/ThirdParty/TextMesh Pro` | Unity and others | No |
| XRI starter assets | `Assets/ThirdParty/XRI Starter Assets` | Unity | No |
| Normcore settings and example script | `Assets/Normal`, `Assets/For Study/Normal` | Normal VR | No |
| Scripts adapted from other work | see below | see below | See below |
| Unity packages | `Packages/manifest.json` | Unity and others | No |

## Assets in this repository

### Ready Player Me avatars

| | |
| --- | --- |
| Path | `Assets/Shared/Avatars/ReadyPlayerMe` (14 GLB models in `Final/`, material files in `Final/Body`, `Eye`, `Hair`, `Skin`, and 3 prefabs in `Ultimate/`), `Assets/For Demo/Avatars/ReadyPlayerMe/Ultimate` (39 prefabs), `Assets/For Study/Ready Player Me/Avatars` (one GLB of the original scenes) |
| Derived from them | The 42 portraits in `Assets/For Demo/AllInOne/Content/Thumbnails`, renderings of the avatars |
| Origin | Made with the Ready Player Me avatar service. Every GLB names "Ready Player Me" as generator and copyright holder. The service has been discontinued, so the models are included as local files |
| Owner | Ready Player Me |
| Terms | Creative Commons Attribution-NonCommercial-ShareAlike 4.0 (CC BY-NC-SA 4.0). This is the licence that Ready Player Me stated for its avatars. Its documentation site is no longer reachable, so the statement could not be checked again for this release |
| Changes | Recoloured materials, prefab variants, and portraits. Treat them as adaptations under the same licence |
| What you must do | Credit Ready Player Me, use the avatars for non-commercial purposes only, share adaptations under the same licence |

Licence text: https://creativecommons.org/licenses/by-nc-sa/4.0/

### Ready Player Me rigs and SDK types

| | |
| --- | --- |
| Path | `Assets/Shared/Avatars/Rigs/Feminine_XR.fbx`, `Masculine_XR.fbx`; `Assets/For Study/Compat/ReadyPlayerMe` |
| Origin | Ready Player Me Unity SDK (`com.readyplayerme.core`). The files in `Compat` are small stand-ins for SDK types that the original scripts and prefabs name; they were written for this repository from the SDK's type names |
| Owner | Ready Player Me |
| Terms | MIT, copyright 2024 Ready Player Me. Full text in `Assets/Shared/Avatars/Rigs/LICENSE-ReadyPlayerMe-SDK.md` and `Assets/For Study/Compat/ReadyPlayerMe/LICENSE.md` |
| Also based on it | The skeleton in `Assets/For Demo/Prefabs/Avatar/RPM_Avatar_Rig.prefab` |
| What you must do | Keep the copyright notice |

### White room and lamp

| | |
| --- | --- |
| Path | `Assets/Shared/Environment/HexagonRoom/LightfromRoom.fbx`, `Assets/Shared/Environment/RoomModel/white-room1/textures/` (`Light.mat`, `light-4k-color.png`, `light-4k-emmission.png`); `Assets/For Study/RoomModel` (`WhiteRoomRegrouped2.fbx` and the `room-4k` textures of the original scenes) |
| Origin | "White room1", https://sketchfab.com/3d-models/white-room1-26a61fba0d5d41dcbe01478de9831218 |
| Owner | natcrot |
| Terms | Creative Commons Attribution 4.0 (CC BY 4.0), https://creativecommons.org/licenses/by/4.0/ |
| Changes | The lamp was taken out of the room model |
| Note | The origin was identified from file names and the folder layout. For the room model in `For Study` (`WhiteRoomRegrouped2.fbx`, in the same folder layout) it was not confirmed |
| What you must do | Credit natcrot, link the licence, say that it was changed |

### Narration

| | |
| --- | --- |
| Path | `Assets/For Study/Sound/Instruction Recording Triads` (22 MP3 files with spoken instructions). The All-in-One scene plays them in the full session, and its captions are transcripts of them |
| Origin | Made for the original scenes. The files contain no author, tool, or licence note, and the source of the voice was not confirmed for this release |
| Terms | Not stated. Do not reuse these files outside this project without asking |

### Character model of the original scenes

| | |
| --- | --- |
| Path | `Assets/For Study/VR Body/Ch42_nonPBR.fbx`, `Ch42_nonPBR.fbm/`, `Materials/`. It lies outside `Resources` but is referenced from a prefab there, so it is part of every build. The model file has about 54 MB |
| Origin | A Mixamo character: the file names mixamo.com and the Mixamo rig |
| Owner | Adobe |
| Terms | Adobe's terms for Mixamo. As far as known, Adobe allows use in personal, commercial, and non-profit projects and restricts the distribution of the raw files as such. Read Adobe's current Mixamo FAQ and terms |
| What you must do | Do not take the model out of this repository and publish it as a file of its own |

### Hand models of the original scenes

| | |
| --- | --- |
| Path | `Assets/For Study/Lets Make a VR Game/Oculus Hands` (two hand models, six hand animations, materials, prefabs, `AnimateHandOnInput.cs`) |
| Origin | The model files name an Oculus project folder; the folder name points to a public VR tutorial series. The source was not confirmed |
| Terms | Not confirmed. If they are the Oculus sample hands, Meta's SDK licence applies. Replace them if you need a clear licence |

### Inter font

| | |
| --- | --- |
| Path | `Assets/For Demo/DemoKit/Fonts` (`Inter-Medium.otf`, `Inter-SemiBold.otf`, version 3.015) and the distance field assets made from them in `Assets/For Demo/DemoKit/Runtime/Resources/DemoKit` |
| Owner | Copyright 2020 The Inter Project Authors, https://github.com/rsms/inter |
| Terms | SIL Open Font License 1.1. Full text in [`Inter - OFL.txt`](Assets/For%20Demo/DemoKit/Fonts/Inter%20-%20OFL.txt) |
| What you must do | Keep the copyright notice and the licence text with the fonts, and do not sell the fonts by themselves |

### TextMesh Pro essentials

| | |
| --- | --- |
| Path | `Assets/ThirdParty/TextMesh Pro/` |
| Origin | *TMP Essential Resources* of the TextMesh Pro package |
| Owner | Unity Technologies |
| Terms | Unity Companion License |

Two parts have their own terms:

| Part | Owner | Terms |
| --- | --- | --- |
| `Fonts/LiberationSans.ttf` and the font assets made from it | Google Corporation, Red Hat, Inc. | SIL Open Font License 1.1. Full text in `Fonts/LiberationSans - OFL.txt`. Keep the notice; do not sell the font by itself; renamed versions must not use the reserved names |
| `Sprites/EmojiOne.png`, `Resources/Sprite Assets/EmojiOne.asset` | EmojiOne (now JoyPixels) | Sample sprite sheet that comes with TextMesh Pro. Not covered by the MIT licence; see the terms of the owner. It is only the default sprite asset in `TMP Settings` |

### XR Interaction Toolkit starter assets

| | |
| --- | --- |
| Path | `Assets/ThirdParty/XRI Starter Assets/` |
| Content | `ActionBasedControllerManager.cs`, its assembly definition, `XRI Default Input Actions.inputactions` |
| Origin | *Starter Assets* sample of XR Interaction Toolkit 2.5.4 |
| Owner | Unity Technologies |
| Terms | Unity Companion License |
| Changes | The input actions have additional bindings |

### Normcore settings and example script

| | |
| --- | --- |
| Path | `Assets/Normal/Resources/NormcoreAppSettings.asset` (settings with an empty app key), `Assets/For Study/Normal/Examples/VR Player/Scripts/VoiceMouthMove.cs` |
| Origin | A settings file that Normcore adds to a Unity project, and an example script of Normcore used by the original prefabs. The Normcore editor plug-in may add its own settings below `Assets/Normal/Internal/` |
| Owner | Normal VR, LLC |
| Terms | Normcore terms of service, https://normcore.io |
| What you must do | Use your own account and app key. The Normcore terms restrict redistribution of Normcore and its components. The plug-in itself is not included; Unity downloads it from the Normal registry |

### Unity templates and generated settings

`Assets/Plugins/Android/AndroidManifest.xml` and `mainTemplate.gradle` follow Unity's default templates. `Assets/XR/` and `Assets/XRI/` contain settings that Unity packages generate. Owner: Unity Technologies.

## Source files with external origins

These files were adapted for this project. Each exists in `Assets/For Demo` and, in its original form, in `Assets/For Study`. Their origins, as far as known:

| File | Origin | Terms |
| --- | --- | --- |
| `RpmHandDriver.cs` (`For Demo/Scripts/HandTracking`, `For Study/Scripts/from OBE`) | The joint-to-bone map follows the sample script in the Ready Player Me documentation for XR Hands | No separate licence text is known. The Ready Player Me Unity SDK is under MIT |
| `EyeAnimationHandlerNew.cs` (`For Demo/Scripts/Avatar`, `For Study`) | Adapted from `EyeAnimationHandler` of the Ready Player Me Unity SDK; the original keeps its namespace and menu entry | MIT as far as known. Keep the SDK's notice |
| `IKFootSolver.cs` (`For Demo/Scripts/Avatar`, `For Study/VR Body`) | Follows the procedural foot placement known from Unity's prototype series and VR body tutorials | No licence text is recorded |
| `IKTargetFollowVRRig.cs` (`For Demo/Scripts/Avatar`, `For Study/VR Body`) | Follows the VR body mapping known from Unity VR tutorials | No licence text is recorded |

## First-party assets

Scenes, prefabs, the hexagonal room with its textures (`Assets/Shared/Environment/HexagonRoom/`, except the lamp), boards, panels, `ConfirmButton.png`, the DemoKit, and the scripts, boards, and prefabs of the original scenes in `Assets/For Study` (except the content named above) were made for this project at the Virtual Embodiment Lab. The room was modelled and textured by Zewuzi Meng. The source materials used for the textures are not recorded. The MIT licence covers source code; no separate licence is stated for these assets. Ask through a GitHub issue before you reuse them outside this project.

## Packages that Unity downloads

Not included in this repository. Versions come from `Packages/manifest.json`; licence names come from the licence file in each package.

| Package | Version | Owner | Licence |
| --- | --- | --- | --- |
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

Unity, Meta Quest, Normcore, Ready Player Me, Mixamo, and other names belong to their owners. This project is not affiliated with or endorsed by them.
