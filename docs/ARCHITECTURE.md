# Architecture

How the system is put together, what runs where, and in which order. Field lists are in [COMPONENTS.md](COMPONENTS.md).

## Clients and scenes

| Scene | Client | Networked avatar it spawns | Rig start (x, z) in metres |
|---|---|---|---|
| `User_Leader` | Headset | `Complete L`, tag `LeaderTag` | (0, -2) |
| `User_Follower` | Headset | `Complete F`, tag `FollowerTag` | (-1.732, 1) |
| `User_Observer` | Headset | `Complete O`, tag `ObserverTag` | (1.732, 1) |
| `Monitor` | Windows PC | `Extension VR Player Transparent Controller` | moves with the step |

The three headset rigs stand on a circle of 2 m radius, 120 degrees apart, and face the room centre. All four scenes contain the prefab `Realtime + VR Player Complete Prefab 3`, which holds the Normcore `Realtime` and `RealtimeAvatarManager` components. It joins the room named `Test Room` when the scene starts. `RealtimeAvatarManager` instantiates the avatar of that scene by prefab name, so avatar prefabs must stay in a `Resources` folder.

`Assets/SocialLeadingTriad/Demo/DesktopDemo.unity` uses the same avatar hierarchy without network and headset. The network components are removed, and [`SimulatedRig`](../Assets/SocialLeadingTriad/Demo/Scripts/SimulatedRig.cs) writes plausible head and hand poses instead of a tracked rig.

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

Boards and panels exist in the three headset scenes. The loggers exist in the monitor scene.

## Avatar hierarchy

[`GetPartnerTransform`](../Assets/SocialLeadingTriad/Scripts/Modulation/GetPartnerTransform.cs) reads children by index, so the order of the first six children is part of the contract.

| Index | Child | Written by | Networked |
|---|---|---|---|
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

The three shipped prefabs differ:

| Prefab | Children | `GetPartnerTransform` | Modulators | IK rig and camera follow |
|---|---|---|---|---|
| `Complete F` | 0 to 10 | yes | yes | the modulated head and hands |
| `Complete L` | 0 to 5 | yes | no | the raw head and hands |
| `Complete O` | 0 to 2 | no | no | the raw head and hands |

`Complete F` also carries alternatives that are disabled: `LocalFollowSystem` (copy the raw pose), `SlowFollowSystem` on the modulated nodes, `HeadMixedFollowSystem` (0.5), and `HandAddedFollowSystem` (0.35). The superimposing hand modulator reads the unfiltered partner hands (children 4 and 5); the blending one reads the filtered hands (children 6 and 7).

`Camera Object` (local offset 0, 0.08, 0.05) sits under `Head Modulated` in `Complete F` and under `Head` in the other two. [`SetCameraParent`](../Assets/SocialLeadingTriad/Scripts/Avatar/SetCameraParent.cs) attaches the scene camera to it on the owner's client. A position offset on `Complete F` therefore moves the user's own viewpoint.

## Movement links

Every enabled `GetPartnerTransform` registers its avatar in a static list. Once per frame it picks its source:

1. `sourceTag` empty: the other avatar, if exactly two avatars are registered. With any other number there is no source.
2. `sourceTag` set: the first other registered avatar with that tag. While none is found, it searches every 0.5 s.

Then it copies the local poses of the source's children 0 to 2 into its own children 3 to 5. Consequences:

- A source needs a `GetPartnerTransform` too, because only registered avatars can be found.
- Links read the raw tracked pose of the source and never its modulated pose. Movement does not propagate through a chain, and a ring has no feedback.
- `linkEnabled = false` makes `HasSource` false, so the modulators return to the user's own pose. The partner copies keep updating.
- `sourceTag` and `linkEnabled` are ordinary fields. They are not networked. Change them on every client.

Topologies in the desktop demo ([`TopologyDemoController`](../Assets/SocialLeadingTriad/Demo/Scripts/TopologyDemoController.cs)):

| Name | Source of A | Source of B | Source of C |
|---|---|---|---|
| One link | none | A | none |
| Broadcast | none | A | A |
| Chain | none | A | B |
| Ring | C | A | B |
| Off | none | none | none |

The shipped headset prefabs give one link: two avatars are registered (Leader and Follower), both tags are empty, and only the Follower has modulators. [CUSTOMIZE.md](CUSTOMIZE.md#2-choose-who-moves-whom-on-headsets) shows how to build the others.

## Maths

All positions are local to the root of each avatar, so each user's physical space stays their own. `a` is the linked avatar, `s` its source.

**Low-pass** ([`SlowFollowSystem`](../Assets/SocialLeadingTriad/Scripts/Modulation/SlowFollowSystem.cs)), independent of the frame rate:

```text
t = 1 - exp(-dt / tau)
position = Lerp(position, target, t)      rotation = Slerp(rotation, target, t)
```

**Heading alignment** ([`MovementModulator`](../Assets/SocialLeadingTriad/Scripts/Modulation/MovementModulator.cs)): `Yaw` is the rotation around the vertical axis from the source's horizontal gaze direction to the modulated head's horizontal gaze direction. While one of them looks straight up or down, the last valid value is kept.

**Hands, blend** ([`HandMixedFollowSystem`](../Assets/SocialLeadingTriad/Scripts/Modulation/HandMixedFollowSystem.cs)):

```text
own     = hand_a - head_a
partner = Yaw * (slowHand_s - head_s)
hand*   = head* + Lerp(own, partner, followRatio * axisRatio)      per axis
```

With `mirror` on, the partner vector is reflected at the source's own left-right plane before `Yaw`, and `mirrorPartnerHand` can name the opposite hand.

**Hands, superimpose** ([`HandAddedFollowSystem`](../Assets/SocialLeadingTriad/Scripts/Modulation/HandAddedFollowSystem.cs)): adds a share of the change in the source's head-relative hand position in each frame. The offset accumulates; `maxOffset` limits it.

**Position, superimpose** ([`HeadAddedFollowSystem`](../Assets/SocialLeadingTriad/Scripts/Modulation/HeadAddedFollowSystem.cs)): `head*.xz = head_a.xz + addRatio * (head_s(t) - head_s(t0)).xz`, with `t0` the moment the link starts.

**Position, blend** ([`HeadMixedFollowSystem`](../Assets/SocialLeadingTriad/Scripts/Modulation/HeadMixedFollowSystem.cs)): `head*.xz = Lerp(head_a.xz, head_s.xz, followRatio)`.

Rotations and head height always stay the user's own. Without an active link every modulator outputs the user's own pose.

## Update order

| Phase | Order | Component | Work |
|---|---|---|---|
| `FixedUpdate` | -90 | `RealtimeAvatar` (Normcore) | Copy rig poses into the avatar root and children 0 to 2 on the owner's client |
| `FixedUpdate` | 0 | `ExtensionDataLog`, `ViewAngleDataLog` | Write one row each |
| `Update` | -100 | `SimulatedRig` (demo only) | Write simulated poses |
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

The rig is solved before `IKTargetFollowVRRig` moves the targets, so rendered arms are one frame behind.

## Networking

Normcore 2.12.0 carries everything. The project defines no custom `RealtimeModel`.

| Data | Carrier | Owner |
|---|---|---|
| Avatar root, head, both hands | `RealtimeTransform` on the avatar prefab | The client that spawned the avatar |
| Finger pose | Scene objects `Hand Receiver L`, `F`, `O`: a `RealtimeView` on the root and a `RealtimeTransform` on each of 26 bones per hand | The client whose scene has `TakeOwnershipOnStart` enabled on that receiver |
| Voice | `RealtimeAvatarVoice` on `Head` | The speaker |
| Session step | x position of the controller avatar's root | The monitor |

Not networked: modulated poses, link settings, avatar choice, panel answers, and which text variant a board shows. Every client computes the modulation from the raw poses it receives, so two clients can show slightly different results at the same moment.

The three receivers have the same scene view ids in all three headset scenes. This is why different scenes can exchange them, so keep these ids when you duplicate a scene. The monitor scene contains only an inactive copy of the Follower's receiver, so avatars seen there have no finger poses, and `HandBoneUpdater` logs a warning once per missing hand.

The controller avatar also carries a `RealtimeAvatarVoice`, so the microphone of the monitor PC is transmitted while it is connected.

## Hand tracking

The wrist and the fingers take different routes.

- **Wrist.** The XR rig's controller objects use the XRI actions `Position` and `Rotation`, bound to `<XRController>` and `<XRHandDevice>`. The result reaches `Left Hand VR Target` and `Right Hand VR Target`, then children 1 and 2 of the avatar, and from there the links and the arm IK.
- **Fingers.** `XRHandTrackingEvents` and [`RpmHandDriver`](../Assets/SocialLeadingTriad/Scripts/HandTracking/RpmHandDriver.cs) on `LeftFingerMover` and `RightFingerMover` write the joint poses into the user's own `Hand Receiver` skeleton. Normcore shares it. On every client [`HandBoneUpdater`](../Assets/SocialLeadingTriad/Scripts/HandTracking/HandBoneUpdater.cs) finds the skeleton by tag (`LeftHandL`, `RightHandF`, and so on) and copies local poses to the avatar bones with the same names, except the hand root.

Finger poses are never modulated.

## Avatars

[`UniversalAvatarLoaderNew`](../Assets/SocialLeadingTriad/Scripts/Avatar/UniversalAvatarLoaderNew.cs) dresses one animated IK rig in the meshes of a source prefab when it starts:

1. Choose the humanoid rig (`Masculine_XR` or `Feminine_XR`) from keywords in the prefab name, or from an explicit setting.
2. Copy local bone positions and scales by bone name. Only active nodes of the source count.
3. Create or reuse one `SkinnedMeshRenderer` per source mesh, share its mesh and materials, and bind it to the bones of the target by name.

The source prefab is read and not instantiated. The IK rig uses two-bone constraints for arms and legs and a multi-parent constraint for the head. [`IKTargetFollowVRRig`](../Assets/SocialLeadingTriad/Scripts/Avatar/IKTargetFollowVRRig.cs) keeps the body 0.54 m below the head target and turns it toward the gaze. [`IKFootSolver`](../Assets/SocialLeadingTriad/Scripts/Avatar/IKFootSolver.cs) plants the feet on colliders of the `Default` layer.

The mouth follows the voice level through the `mouthOpen` and `mouthSmile` blendshapes: `RealtimeAvatarVoice.voiceVolume` on the owner's client, the loudness of the received audio elsewhere. [`EyeAnimationHandlerNew`](../Assets/SocialLeadingTriad/Scripts/Avatar/EyeAnimationHandlerNew.cs) looks for `eyeBlinkLeft` and stays idle until a mesh has it. The included models do not.

## Session steps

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

`MoveTrigger` is [`ExtensionEmptyMoveTrigger`](../Assets/SocialLeadingTriad/Scripts/Session/ExtensionEmptyMoveTrigger.cs) and `MovementHandler` is the monitor's instance of [`ExtensionMovementHandler`](../Assets/SocialLeadingTriad/Scripts/Session/ExtensionMovementHandler.cs).

There are 22 steps at (1, 0, 0) to (22, 0, 0). Before the first key press the controller avatar stands at (0, 0, 1.5). The positions are stored twice: in `ExtensionEmptyMoveTrigger` (monitor scene) and in `ExtensionMovementHandler` (controller avatar prefab). Keep both lists equal. Space does nothing while the clip of the current step plays; steps without a clip can be passed at once. There is no key for going back.

| Step (x) | Shown in the headset scenes |
|---|---|
| 8 | `Task 1 Board` |
| 11 | `Task 2 Board`, one of six text variants |
| 13 | One copy of `Rating Panel A` |
| 14 | Two copies of `Rating Panel A` |
| 15 | `Rating Panel B` |
| 18 | `Task 3 Board`, with role texts |
| all others | nothing |

All texts are placeholders. `CanvasTimeReveal` and `CanvasTimeRevealTask3` choose a variant from the local clock when the board opens, so clients agree only if their clocks agree.

## Touch panels

A panel is a world-space canvas with Unity UI sliders. Each option of a slider has a collider with [`LikertTouchOption`](../Assets/SocialLeadingTriad/Scripts/Survey/LikertTouchOption.cs), which takes its value from the number in the object name, for example `Fill -3`. A touch sets the slider and shows its handle. The index fingertips of the avatar rig carry small trigger spheres (`LeftHandIndex4`, `RightHandIndex4`).

The confirm button checks that every handle is visible, writes one CSV file, and closes the panel after the file was written. Panels are local to each client.

| Panel | Sliders | Confirm script | Columns |
|---|---|---|---|
| `Rating Panel A` | 14, values 1 to 5 | [`SurveyConfirmButton`](../Assets/SocialLeadingTriad/Scripts/Survey/SurveyConfirmButton.cs) | every slider, mean of sliders 1 to 7, mean of sliders 8 to 14, composite |
| `Rating Panel B` | 6, three from -3 to 3 and three from 1 to 7 | [`SurveyConfirmButtonPart3`](../Assets/SocialLeadingTriad/Scripts/Survey/SurveyConfirmButtonPart3.cs) | every slider |

## Files written

All files go to `Application.persistentDataPath`. File names contain a time stamp and no user identity.

| File | Written by | Content |
|---|---|---|
| `System_Movement_Tracking_Data/SystemTrackingData_<UTC>.csv` | `ExtensionDataLog`, monitor | 65 columns: frame, time, world position and Euler angles of head and hands for Leader, Observer, Follower, then the modulated head and hand positions of the Follower |
| `System_Movement_Tracking_Data/ViewAngleData_<UTC>.csv` | `ViewAngleDataLog`, monitor | 9 columns: frame, time, six horizontal view angles, step |
| `<scene>_<panel>_<local time>.csv` | confirm buttons, headsets | one header row and one value row |

Both loggers write one row per `FixedUpdate` (0.02 s, so 50 Hz) while all three avatars are present. `ExtensionDataLog` also needs the three modulated nodes of the Follower. View-angle columns are named viewer first: `FviewL` is the angle between the Follower's gaze and the direction of the Leader. It is positive when the gaze deviates toward the third avatar and negative when it deviates away. The modulated columns are the monitor's own evaluation of the link, based on the poses it received.

## Rendering

Built-in render pipeline, linear colour space, Vulkan on Android, Direct3D 11 on Windows, and multi-view or single-pass instanced stereo. The room's three mirrors are fixed cameras that render into 1600 x 1000 textures every frame. They add three scene passes, so they are the first thing to reduce if the frame rate drops on a headset.
