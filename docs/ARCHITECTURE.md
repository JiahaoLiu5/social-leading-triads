# Architecture

How the system is put together, what runs where, and in which order. [ALL_IN_ONE.md](ALL_IN_ONE.md) describes the integrated demo, [COMPONENTS.md](COMPONENTS.md) lists every script with its fields, and [CUSTOMIZE.md](CUSTOMIZE.md) has recipes.

Contents: [Folders and assemblies](#folders-and-assemblies), [Clients and scenes](#clients-and-scenes), [Components and data flow](#components-and-data-flow), [Avatar hierarchy](#avatar-hierarchy), [Movement links](#movement-links), [Maths](#maths), [Update order](#update-order), [Networking](#networking), [Hand tracking](#hand-tracking), [Avatars](#avatars), [Session steps](#session-steps), [Touch panels](#touch-panels), [Files written](#files-written), [Rendering](#rendering), [DemoKit](#demokit).

## Folders and assemblies

| Folder | Assembly | Contents |
| --- | --- | --- |
| `Assets/For Demo` | `SocialLeadingTriad.Demo` | Scenes, scripts, prefabs, avatar prefabs, boards of the role scenes |
| `Assets/For Demo/DesktopDemo/Editor` | `SocialLeadingTriad.Demo.Editor` | Builder of the desktop demo |
| `Assets/For Demo/AllInOne` | `SocialLeadingTriad.AllInOne`, `SocialLeadingTriad.AllInOne.Editor` | The integrated demo, see [ALL_IN_ONE.md](ALL_IN_ONE.md) |
| `Assets/For Demo/DemoKit` | `DemoKit`, `DemoKit.Editor` | Interface and input kit, see [DemoKit](#demokit) |
| `Assets/For Study` | `Assembly-CSharp` | The original scenes of research made with the platform, kept for the record with their own scripts and prefabs |
| `Assets/Shared` | none | Avatar models, materials, and rigs; the hexagonal room and its mirrors; rig prefabs; sprites. No code |
| `Assets/ThirdParty` | `Unity.XR.Interaction.Toolkit.Samples.StarterAssets` | TextMesh Pro essentials, XRI starter assets |

Many classes exist twice, for example `GetPartnerTransform`: once in `For Demo` and once in `For Study`. They do not meet. The demo assemblies are not referenced automatically, so `Assembly-CSharp` does not see them. A script that should use the demo classes belongs in `Assets/For Demo`, or in an assembly definition that references `SocialLeadingTriad.Demo`. The All-in-One scene uses narration and boards from `For Study`; otherwise the two folders are independent.

## Clients and scenes

All in `Assets/For Demo/Scenes`.

| Scene | Client | Networked avatar it spawns | Rig start (x, z) in metres |
| --- | --- | --- | --- |
| `AllInOne` | Any headset or PC, any role | `AllInOne Player`, or `AllInOne Operator` for an operator | The seat of the role, see [ALL_IN_ONE.md](ALL_IN_ONE.md#roles-seats-and-avatar-sync) |
| `User_Leader` | Headset | `Demo Complete L`, tag `LeaderTag` | (0, -2) |
| `User_Follower` | Headset | `Demo Complete F`, tag `FollowerTag` | (-1.732, 1) |
| `User_Observer` | Headset | `Demo Complete O`, tag `ObserverTag` | (1.732, 1) |
| `Monitor` | Windows PC | `Demo Extension VR Player Transparent Controller` | moves with the step |
| `DesktopDemo` | Editor | none | three simulated avatars, 1.15 m from the centre |

The rest of this page describes the four role scenes (`User_Leader`, `User_Follower`, `User_Observer`, `Monitor`) and the parts that all scenes share. The three headset rigs stand on a circle of 2 m radius, 120 degrees apart, and face the room centre. The four scenes contain the prefab `Realtime + VR Player Complete Prefab 3`, which holds the Normcore `Realtime` and `RealtimeAvatarManager` components. It joins the room named `Test Room` when the scene starts. `RealtimeAvatarManager` instantiates the avatar of that scene by prefab name, so avatar prefabs must stay in a `Resources` folder.

`DesktopDemo.unity` uses the same avatar hierarchy without network and headset. The network components are removed, and [`SimulatedRig`](../Assets/For%20Demo/DesktopDemo/Scripts/SimulatedRig.cs) writes plausible head and hand poses instead of a tracked rig.

## Components and data flow

```mermaid
flowchart TB
  subgraph HS["Headset client"]
    RIG["XR Origin<br/>head, wrists"] --> RA["RealtimeAvatar<br/>children 0 to 2"]
    HT["XR Hands<br/>XRHandTrackingEvents"] --> RHD["RpmHandDriver"] --> HR["Own Hand Receiver<br/>52 networked bones"]
    MIC["Microphone"] --> RAV["RealtimeAvatarVoice"]
  end
  subgraph PC["Monitor client"]
    KEY["ExtensionController<br/>Space"] --> TRG["ExtensionEmptyMoveTrigger<br/>moves the rig root"] --> CA["Controller avatar root"]
    LOGS["ExtensionDataLog<br/>ViewAngleDataLog"]
  end
  RA --> N(("Normcore room"))
  HR --> N
  RAV --> N
  CA --> N
  subgraph ALL["Every client"]
    LINK["GetPartnerTransform"] --> FILT["SlowFollowSystem"] --> MIX["HandMixedFollowSystem"]
    LINK --> POS["HeadAddedFollowSystem"] --> MIX
    MIX --> IK["IKTargetFollowVRRig<br/>Animation Rigging"]
    HBU["HandBoneUpdater"] --> FING["Finger bones"]
    MOUTH["NormcoreMouthDriverNew"] --> FACE["Mouth blendshapes"]
    STEP["SceneCanvasController<br/>ExtensionMovementHandler"] --> PAN["Boards, panels, narration"]
  end
  N --> LINK
  N --> HBU
  N --> MOUTH
  N --> STEP
  N --> LOGS
```

Boards and panels exist in the three headset scenes. The loggers exist in the monitor scene. The All-in-One scene keeps the link chain in the middle and replaces the rest: see [its architecture](ALL_IN_ONE.md#architecture-of-the-folder).

## Avatar hierarchy

[`GetPartnerTransform`](../Assets/For%20Demo/Scripts/Modulation/GetPartnerTransform.cs) reads children by index, so the order of the first six children is part of the contract.

| Index | Child | Written by | Networked |
| --- | --- | --- | --- |
| 0 | `Head` | `RealtimeAvatar` on the owner, `RealtimeTransform` elsewhere | yes |
| 1 | `Left Hand` | same | yes |
| 2 | `Right Hand` | same | yes |
| 3 | `Head Partner` | `GetPartnerTransform` | no |
| 4 | `Left Hand Partner` | `GetPartnerTransform` | no |
| 5 | `Right Hand Partner` | `GetPartnerTransform` | no |
| 6 | `Left Hand Partner Slow` | `SlowFollowSystem`, 0.2 s | no |
| 7 | `Right Hand Partner Slow` | `SlowFollowSystem`, 0.2 s | no |
| 8 | `Head Modulated` | `HeadAddedFollowSystem`, ratio 0 | no |
| 9 | `Left Hand Modulated` | `HandMixedFollowSystem`, ratio 0.3 | no |
| 10 | `Right Hand Modulated` | `HandMixedFollowSystem`, ratio 0.3 | no |

After these come the IK rig (an instance of `RPM_Avatar_Rig.prefab`) and an `AvatarLoader` instance.

The three prefabs in `Assets/For Demo/Prefabs/Network/Avatars/Resources` differ:

| Prefab | Children | `GetPartnerTransform` | Modulators | IK rig and camera follow |
| --- | --- | --- | --- | --- |
| `Demo Complete F` | 0 to 10 | yes | yes | the modulated head and hands |
| `Demo Complete L` | 0 to 5 | yes | no | the raw head and hands |
| `Demo Complete O` | 0 to 2 | no | no | the raw head and hands |

`Demo Complete F` also carries alternatives that are disabled: `LocalFollowSystem` (copy the raw pose), `SlowFollowSystem` on the modulated nodes, `HeadMixedFollowSystem` (0.5), and `HandAddedFollowSystem` (0.35). The superimposing hand modulator reads the unfiltered partner hands (children 4 and 5); the blending one reads the filtered hands (children 6 and 7).

`Camera Object` (local offset 0, 0.08, 0.05) sits under `Head Modulated` in `Demo Complete F` and under `Head` in the other two. [`SetCameraParent`](../Assets/For%20Demo/Scripts/Avatar/SetCameraParent.cs) attaches the scene camera to it on the owner's client. A position offset on `Demo Complete F` therefore moves the user's own viewpoint.

The All-in-One scene uses one prefab for every role, built from `Demo Complete F`: with the link off, every modulator passes the own pose through, so Leader and Observer show their raw movement.

## Movement links

Every enabled `GetPartnerTransform` registers its avatar in a static list. Once per frame it picks its source:

1. `useExplicitSource` on: the transform that code has put into `explicitSource`. The All-in-One scene works this way.
2. `sourceTag` empty: the other avatar, if exactly two avatars are registered. With any other number there is no source.
3. `sourceTag` set: the first other registered avatar with that tag. While none is found, it searches every 0.5 s.

Then it copies the local poses of the source's children 0 to 2 into its own children 3 to 5. Consequences:

- With tags, a source needs a `GetPartnerTransform` too, because only registered avatars can be found.
- Links read the raw tracked pose of the source and never its modulated pose. Movement does not propagate through a chain, and a ring has no feedback.
- `linkEnabled = false` makes `HasSource` false, so the modulators return to the user's own pose. Superimposed offsets are cleared when a link ends; `HeadAddedFollowSystem` can let its offset fade instead (`releaseTime`).
- In the role scenes, `sourceTag` and `linkEnabled` are ordinary fields. They are not networked. Change them on every client. In the All-in-One scene the link settings are part of the shared session.

Topologies in the desktop demo ([`TopologyDemoController`](../Assets/For%20Demo/DesktopDemo/Scripts/TopologyDemoController.cs)) and in the All-in-One scene ([`LinkSettings`](../Assets/For%20Demo/AllInOne/Scripts/Links/LinkSettings.cs)), with A, B, C for Leader, Follower, Observer:

| Name | Source of A | Source of B | Source of C |
| --- | --- | --- | --- |
| One link | none | A | none |
| Broadcast | none | A | A |
| Chain | none | A | B |
| Ring | C | A | B |
| Off | none | none | none |

The headset prefabs of the role scenes give one link: two avatars are registered (Leader and Follower), both tags are empty, and only the Follower has modulators. [CUSTOMIZE.md](CUSTOMIZE.md#2-choose-who-moves-whom-on-headsets) shows how to build the others.

## Maths

All positions are local to the root of each avatar, so each user's physical space stays their own. `a` is the linked avatar, `s` its source.

**Low-pass** ([`SlowFollowSystem`](../Assets/For%20Demo/Scripts/Modulation/SlowFollowSystem.cs)), independent of the frame rate:

```text
t = 1 - exp(-dt / tau)
position = Lerp(position, target, t)      rotation = Slerp(rotation, target, t)
```

**Heading alignment** ([`MovementModulator`](../Assets/For%20Demo/Scripts/Modulation/MovementModulator.cs)): `Yaw` is the rotation around the vertical axis from the source's horizontal gaze direction to the modulated head's horizontal gaze direction. While one of them looks straight up or down, the last valid value is kept.

**Hands, blend** ([`HandMixedFollowSystem`](../Assets/For%20Demo/Scripts/Modulation/HandMixedFollowSystem.cs)):

```text
own     = hand_a - head_a
partner = Yaw * (slowHand_s - head_s)
hand*   = head* + Lerp(own, partner, followRatio * axisRatio)      per axis
```

With `mirror` on, the partner vector is reflected at the source's own left-right plane before `Yaw`, and `mirrorPartnerHand` can name the opposite hand.

**Hands, superimpose** ([`HandAddedFollowSystem`](../Assets/For%20Demo/Scripts/Modulation/HandAddedFollowSystem.cs)): adds a share of the change in the source's head-relative hand position in each frame, turned by `Yaw`. The offset accumulates; `maxOffset` limits it.

**Position, superimpose** ([`HeadAddedFollowSystem`](../Assets/For%20Demo/Scripts/Modulation/HeadAddedFollowSystem.cs)): `head*.xz = head_a.xz + addRatio * (head_s(t) - head_s(t0)).xz`, with `t0` the moment the link starts. Source movement faster than `ignoreAboveSpeed` is not added, `maxOffset` limits the offset, and `releaseTime` lets it fade after the link ends.

**Position, blend** ([`HeadMixedFollowSystem`](../Assets/For%20Demo/Scripts/Modulation/HeadMixedFollowSystem.cs)): `head*.xz = Lerp(head_a.xz, head_s.xz, followRatio)`.

Rotations and head height always stay the user's own. Without an active link every modulator outputs the user's own pose.

## Update order

| Phase | Order | Component | Work |
| --- | --- | --- | --- |
| `FixedUpdate` | -90 | `RealtimeAvatar` (Normcore) | Copy rig poses into the avatar root and children 0 to 2 on the owner's client |
| `FixedUpdate` | 0 | `ExtensionDataLog`, `ViewAngleDataLog` | Write one row each |
| `Update` | -100 | `SimulatedRig` (desktop demo only) | Write simulated poses |
| `Update` | -90 | `RealtimeAvatar` | Copy rig poses again |
| `Update` | -70 | `ModulationProfileApplier` | Write profile values into the modulators |
| `Update` | -60 | `GetPartnerTransform` | Pick the source, copy its poses |
| `Update` | -55 | `SlowFollowSystem` | Filter the partner's hands |
| `Update` | -50 | `HeadAddedFollowSystem`, `HeadMixedFollowSystem`, `LocalFollowSystem` | Compute the displayed head |
| `Update` | -45 | `HandMixedFollowSystem`, `HandAddedFollowSystem` | Compute the displayed hands |
| `Update` | 0 | `IKFootSolver`, `NormcoreMouthDriverNew`, session scripts | Feet, mouth, steps |
| Animation | | Animation Rigging | Solve arms, legs, head |
| `LateUpdate` | -90 | `RealtimeAvatar` | Copy rig poses again |
| `LateUpdate` | 0 | `IKTargetFollowVRRig` | Place the body and the IK targets |
| `LateUpdate` | 0 | `RpmHandDriver`, `HandBoneUpdater`, `EyeAnimationHandlerNew` | Finger bones, blinking |

The rig is solved before `IKTargetFollowVRRig` moves the targets, so rendered arms are one frame behind in the role scenes.

The All-in-One scene adds these orders: `SessionClock` -200, `DesktopBody` -95, `LocalRig` and `SimulatedPartner` -92 (they write the raw poses), `PreviewFigure` -88, `SharedSession` -80, `LinkDirector` -75, `LinkApplier` -74, `SessionDirector` -70, then the modulators as above, and `BodyDriver` -40, which places body and IK targets in `Update` before the rig is solved, so arms follow in the same frame. In `LateUpdate` come `FingerSync` (9), `FingerRig` (10), and `LocalFingertips`, `HandRaiseDetector`, `RawHandMarkers` (20).

## Networking

Normcore 2.12.0 carries everything. The role scenes define no custom `RealtimeModel`; the All-in-One scene defines three, described in [ALL_IN_ONE.md](ALL_IN_ONE.md#roles-seats-and-avatar-sync).

| Data in the role scenes | Carrier | Owner |
| --- | --- | --- |
| Avatar root, head, both hands | `RealtimeTransform` on the avatar prefab | The client that spawned the avatar |
| Finger pose | Scene objects `Hand Receiver L`, `F`, `O`: a `RealtimeView` on the root and a `RealtimeTransform` on each of 26 bones per hand | The client whose scene has `TakeOwnershipOnStart` enabled on that receiver |
| Voice | `RealtimeAvatarVoice` on `Head` | The speaker |
| Session step | x position of the controller avatar's root | The monitor |

Not networked in the role scenes: modulated poses, link settings, avatar choice, panel answers, and which text variant a board shows. Every client computes the modulation from the raw poses it receives, so two clients can show slightly different results at the same moment.

The three receivers have the same scene view ids in all three headset scenes. This is why different scenes can exchange them, so keep these ids when you duplicate a scene. The monitor scene contains only an inactive copy of the Follower's receiver, so avatars seen there have no finger poses, and `HandBoneUpdater` logs a warning once per missing hand.

The controller avatar also carries a `RealtimeAvatarVoice`, so the microphone of the monitor PC is transmitted while it is connected.

## Hand tracking

The wrist and the fingers take different routes.

- **Wrist.** The XR rig's controller objects use the XRI actions `Position` and `Rotation`, bound to `<XRController>` and `<XRHandDevice>`. The result reaches `Left Hand VR Target` and `Right Hand VR Target`, then children 1 and 2 of the avatar, and from there the links and the arm IK.
- **Fingers.** `XRHandTrackingEvents` and [`RpmHandDriver`](../Assets/For%20Demo/Scripts/HandTracking/RpmHandDriver.cs) on `LeftFingerMover` and `RightFingerMover` write the joint poses into the user's own `Hand Receiver` skeleton. Normcore shares it. On every client [`HandBoneUpdater`](../Assets/For%20Demo/Scripts/HandTracking/HandBoneUpdater.cs) finds the skeleton by tag (`LeftHandL`, `RightHandF`, and so on) and copies local poses to the avatar bones with the same names, except the hand root.

Finger poses are never modulated. The All-in-One scene reads the wrist of a tracked hand from XR Hands directly, falls back to the controller pose and a finger curl from trigger and grip, and sends the finger joints as one packed model per player.

## Avatars

[`UniversalAvatarLoaderNew`](../Assets/For%20Demo/Scripts/Avatar/UniversalAvatarLoaderNew.cs) dresses one animated IK rig in the meshes of a source prefab when it starts:

1. Choose the humanoid rig (`Masculine_XR` or `Feminine_XR`) from keywords in the prefab name, or from an explicit setting.
2. Copy local bone positions and scales by bone name. Only active nodes of the source count.
3. Create or reuse one `SkinnedMeshRenderer` per source mesh, share its mesh and materials, and bind it to the bones of the target by name.

The source prefab is read and not instantiated. The All-in-One scene does the same at any time with `AvatarDresser`, which loads the avatar on demand. The IK rig uses two-bone constraints for arms and legs and a multi-parent constraint for the head. [`IKTargetFollowVRRig`](../Assets/For%20Demo/Scripts/Avatar/IKTargetFollowVRRig.cs) keeps the body 0.54 m below the head target and turns it toward the gaze. [`IKFootSolver`](../Assets/For%20Demo/Scripts/Avatar/IKFootSolver.cs) plants the feet on colliders of the `Default` layer; `Snap()` puts them under the body at once after a move.

The mouth follows the voice level through the `mouthOpen` and `mouthSmile` blendshapes: `RealtimeAvatarVoice.voiceVolume` on the owner's client, the loudness of the received audio elsewhere. [`EyeAnimationHandlerNew`](../Assets/For%20Demo/Scripts/Avatar/EyeAnimationHandlerNew.cs) looks for `eyeBlinkLeft` and stays idle until a mesh has it. The included models do not.

## Session steps

This section describes the role scenes. The All-in-One scene shares a step number and its start time instead; see [ALL_IN_ONE.md](ALL_IN_ONE.md#session-as-data).

```mermaid
sequenceDiagram
  Keyboard->>MoveTrigger: Space
  MoveTrigger->>MoveTrigger: move rig root to (step, 0, 0)
  MoveTrigger->>MovementHandler: HandlePositionReached(step)
  MovementHandler-->>MoveTrigger: clip finished, or no clip
  MoveTrigger->>Normcore: avatar root position
  Normcore->>Headsets: replicated position
  Headsets->>Headsets: SceneCanvasController shows the panels of the step
  Headsets->>Headsets: ExtensionMovementHandler plays the clip of the step
```

`MoveTrigger` is [`ExtensionEmptyMoveTrigger`](../Assets/For%20Demo/Scripts/Session/ExtensionEmptyMoveTrigger.cs) and `MovementHandler` is the monitor's instance of [`ExtensionMovementHandler`](../Assets/For%20Demo/Scripts/Session/ExtensionMovementHandler.cs).

There are 22 steps at (1, 0, 0) to (22, 0, 0). Before the first key press the controller avatar stands at (0, 0, 1.5). The positions are stored twice: in `ExtensionEmptyMoveTrigger` (monitor scene) and in `ExtensionMovementHandler` (controller avatar prefab). Keep both lists equal. Space does nothing while the clip of the current step plays; steps without a clip can be passed at once. There is no key for going back.

| Step (x) | Shown in the headset scenes |
| --- | --- |
| 8 | `Task 1 Board` |
| 11 | `Task 2 Board`, one of six text variants |
| 13 | One copy of `Rating Panel A` |
| 14 | Two copies of `Rating Panel A` |
| 15 | `Rating Panel B` |
| 18 | `Task 3 Board`, with role texts |
| all others | nothing |

All texts are placeholders. `CanvasTimeReveal` and `CanvasTimeRevealTask3` choose a variant from the local clock when the board opens, so clients agree only if their clocks agree.

## Touch panels

A panel is a world-space canvas with Unity UI sliders. Each option of a slider has a collider with [`LikertTouchOption`](../Assets/For%20Demo/Scripts/Survey/LikertTouchOption.cs), which takes its value from the number in the object name, for example `Fill -3`. A touch sets the slider and shows its handle. The index fingertips of the avatar rig carry small trigger spheres (`LeftHandIndex4`, `RightHandIndex4`).

The confirm button checks that every handle is visible, writes one CSV file, and closes the panel after the file was written. Panels are local to each client.

| Panel | Sliders | Confirm script | Columns |
| --- | --- | --- | --- |
| `Rating Panel A` | 14, values 1 to 5 | [`SurveyConfirmButton`](../Assets/For%20Demo/Scripts/Survey/SurveyConfirmButton.cs) | every slider, mean of sliders 1 to 7, mean of sliders 8 to 14, composite |
| `Rating Panel B` | 6, three from -3 to 3 and three from 1 to 7 | [`SurveyConfirmButtonPart3`](../Assets/For%20Demo/Scripts/Survey/SurveyConfirmButtonPart3.cs) | every slider |

The All-in-One scene uses rays, fingertips, and the mouse through DemoKit targets instead of trigger colliders, see [ALL_IN_ONE.md](ALL_IN_ONE.md#answers-stay-on-the-device).

## Files written

All files go to `Application.persistentDataPath`. File names contain a time stamp and no user identity.

| File | Written by | Content |
| --- | --- | --- |
| `System_Movement_Tracking_Data/SystemTrackingData_<UTC>.csv` | `ExtensionDataLog` on the monitor; in the All-in-One scene `MovementLog` of an operator | 65 columns: frame, time, world position and Euler angles of head and hands for Leader, Observer, Follower, then the modulated head and hand positions of the Follower |
| `System_Movement_Tracking_Data/ViewAngleData_<UTC>.csv` | `ViewAngleDataLog` on the monitor; `MovementLog` of an operator | 9 columns: frame, time, six horizontal view angles, step |
| `<scene>_<panel>_<local time>.csv` | Confirm buttons of the role scenes, on the headsets | One header row and one value row |
| `AllInOne/answers_<local time>_<role>_<panel>.csv` | Questionnaires of the All-in-One scene | One header row and one value row |

Both loggers write one row per `FixedUpdate` (0.02 s, so 50 Hz) while all three avatars are present. `ExtensionDataLog` also needs the three modulated nodes of the Follower. View-angle columns are named viewer first: `FviewL` is the angle between the Follower's gaze and the direction of the Leader. It is positive when the gaze deviates toward the third avatar and negative when it deviates away. The modulated columns are the logging client's own evaluation of the link, based on the poses it received.

## Rendering

Built-in render pipeline, linear colour space, Vulkan on Android, Direct3D 11 on Windows, and multi-view or single-pass instanced stereo. The room's three mirrors are fixed cameras. In the role scenes they render into 1600 x 1000 textures every frame, which adds three scene passes, so they are the first thing to reduce if the frame rate drops on a headset. In the All-in-One scene [`MirrorWalls`](../Assets/For%20Demo/AllInOne/Scripts/Room/MirrorWalls.cs) renders them itself: in a Quest build at most one per frame, only those in view, into 768 x 480 textures, the wall in front of the own seat every second frame and the others every sixth; panels and markers are left out. [`RoomQuality`](../Assets/For%20Demo/AllInOne/Scripts/Room/RoomQuality.cs) sets anti-aliasing, two pixel lights, no shadows, and four bones per vertex at run time, without changing the project settings.

## DemoKit

[`Assets/For Demo/DemoKit`](../Assets/For%20Demo/DemoKit) is a small kit for interfaces in VR, used by the All-in-One scene. Panels and pointers are made in code; nothing of it has to be placed in a scene.

- **Panels** in world space (uGUI and TextMesh Pro) with a fluent builder: text, buttons, picture cards, steppers, switches, pages, status lines, and progress. Existing canvases, such as the boards, can be adopted as panels.
- **Pointers** for controller rays, pinch, fingertips, and the mouse, with hover and press per pointer.
- **Captions, messages, and a view fade.**
- **`DemoDesktopRig`**, a body with a head and two hands that is moved with mouse and keyboard, for work without a headset.
- Elements can be found and pressed from code by id, and texts that do not fit are reported; the automated test uses both.

It needs the Input System, uGUI, and TextMesh Pro, and does not depend on the XR Interaction Toolkit, XR Hands, OpenXR, or an EventSystem. Menu **Demo Kit > Create Sample Scene** shows the widgets. The fonts are Inter, under the SIL Open Font License 1.1.
