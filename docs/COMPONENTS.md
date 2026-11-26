# Components

Every first-party script of `Assets/For Demo`, with its inspector fields. "Default" is the value in the code. "Shipped" is the value stored in the prefab or scene when it differs. Shared scripts are in `Assets/For Demo/Scripts`, the desktop demo in `Assets/For Demo/DesktopDemo`, the integrated demo in `Assets/For Demo/AllInOne`.

How the parts work together: [ARCHITECTURE.md](ARCHITECTURE.md) and [ALL_IN_ONE.md](ALL_IN_ONE.md).

- [Modulation](#modulation)
- [Avatar](#avatar)
- [Hand tracking](#hand-tracking)
- [Session](#session)
- [Survey](#survey)
- [Logging](#logging)
- [Desktop demo](#desktop-demo)
- [All-in-One](#all-in-one)
- [DemoKit](#demokit)
- [Prefabs](#prefabs)

## Modulation

The ten scripts of [`Scripts/Modulation`](../Assets/For%20Demo/Scripts/Modulation) are shared by all scenes of `For Demo`.

### [GetPartnerTransform](../Assets/For%20Demo/Scripts/Modulation/GetPartnerTransform.cs)

Finds the avatar that moves this one and mirrors its head and hand poses into this avatar's partner children. Execution order -60. Properties: `Source`, `HasSource`.

| Field | Default | Meaning |
| --- | --- | --- |
| `sourceTag` | empty | Tag of the avatar that moves this one. Empty pairs the only two registered avatars |
| `linkEnabled` | on | Off lets this avatar keep its own movement |
| `useExplicitSource` | off | Ignore the tags and use `explicitSource`. The All-in-One prefabs turn it on |
| `explicitSource` | none | Root whose children 0 to 2 are the source's raw pose; set from code |
| `sharedEntitiesEditor`, `myTransform` | filled at run time | For inspection only |

Used on the roots of `Demo Complete F` and `Demo Complete L`, on the three desktop-demo avatars, and on the All-in-One player and partner.

### [MovementModulator](../Assets/For%20Demo/Scripts/Modulation/MovementModulator.cs)

Abstract base of the four modulators below. Finds the `GetPartnerTransform` among its parents (`LinkActive`) and computes the heading alignment. No fields.

### [HandMixedFollowSystem](../Assets/For%20Demo/Scripts/Modulation/HandMixedFollowSystem.cs)

Blends a hand with the partner's hand, head-relative and heading-aligned. Execution order -45.

| Field | Default | Shipped | Meaning |
| --- | --- | --- | --- |
| `myHead`, `myHand`, `partnerHead`, `partnerHand`, `modulatedHead` | none | assigned | Inputs. `partnerHand` points to the filtered hand |
| `followRatio` | 0.5 | 0.3 | 0 keeps the own hand, 1 copies the partner |
| `axisRatio` | (1, 1, 1) | | Scales the ratio per axis, in the avatar's root space |
| `mirror` | off | | Reflects the partner's movement left to right |
| `mirrorPartnerHand` | none | the opposite partner hand in the All-in-One prefabs | Hand to read while mirroring. Falls back to `partnerHand` |

Used on `Left Hand Modulated` and `Right Hand Modulated` of `Demo Complete F`, the desktop-demo avatars, and the All-in-One prefabs.

### [HandAddedFollowSystem](../Assets/For%20Demo/Scripts/Modulation/HandAddedFollowSystem.cs)

Adds a share of the partner's hand displacement to the own hand. The offset is cleared when the link ends or the component is disabled. Execution order -45.

| Field | Default | Shipped | Meaning |
| --- | --- | --- | --- |
| `myHead`, `myHand`, `partnerHead`, `partnerHand`, `modulatedHead` | none | assigned | Inputs. `partnerHand` points to the unfiltered hand |
| `addRatio` | 0.5 | 0.35 | Share of the displacement |
| `maxOffset` | 0 | All-in-One: 0.5 | Largest offset in metres, 0 means unlimited |

Same objects as above. Disabled as shipped; the All-in-One scene enables it for the hand mode Superimpose.

### [HeadAddedFollowSystem](../Assets/For%20Demo/Scripts/Modulation/HeadAddedFollowSystem.cs)

Adds a share of the partner's horizontal head displacement. Execution order -50.

| Field | Default | Shipped | Meaning |
| --- | --- | --- | --- |
| `myHead`, `partnerHead` | none | assigned | Inputs |
| `addRatio` | 0.5 | 0 | 0 passes the own head through |
| `maxOffset` | 0 | All-in-One: 0.6 | Largest horizontal offset in metres, 0 means unlimited |
| `releaseTime` | 0 | All-in-One: 0.4 | Seconds in which the offset fades after the link ends or the ratio becomes 0. 0 removes it at once |
| `ignoreAboveSpeed` | 0 | All-in-One: 6 | Partner movement faster than this (metres per second) is a recentre or a seat change and is not added. 0 adds everything |

Used on `Head Modulated` of `Demo Complete F`, the desktop-demo avatars, and the All-in-One prefabs. Enabled, with ratio 0.

### [HeadMixedFollowSystem](../Assets/For%20Demo/Scripts/Modulation/HeadMixedFollowSystem.cs)

Blends the horizontal head position with the partner's. Execution order -50. Fields: `myHead`, `partnerHead`, `followRatio` (0.5). On `Head Modulated`, disabled as shipped.

### [LocalFollowSystem](../Assets/For%20Demo/Scripts/Modulation/LocalFollowSystem.cs)

Copies the local pose of `UpStreamTarget`. Execution order -50. On the three modulated nodes of `Demo Complete F`, disabled as shipped.

### [SlowFollowSystem](../Assets/For%20Demo/Scripts/Modulation/SlowFollowSystem.cs)

Low-pass filter for a local pose. Execution order -55.

| Field | Default | Shipped | Meaning |
| --- | --- | --- | --- |
| `UpStreamTarget` | none | assigned | Pose to follow |
| `lerpTime` | 0.5 | 0.2 on the two partner hands | Time constant in seconds, 0 copies directly |

Enabled on `Left Hand Partner Slow` and `Right Hand Partner Slow`. Disabled copies sit on the modulated nodes of `Demo Complete F`.

### [ModulationProfile](../Assets/For%20Demo/Scripts/Modulation/ModulationProfile.cs)

Asset that stores one coupling design. Create it with *Assets > Create > Social Leading > Modulation Profile*. The desktop demo uses `DesktopDemo/DemoProfile.asset`.

| Field | Default | Meaning |
| --- | --- | --- |
| `hands` | Blend | Off, Blend, Superimpose |
| `handRatio` | 0.3 | 0 to 1 |
| `handAxisRatio` | (1, 1, 1) | Per axis, blend only |
| `leftHand`, `rightHand` | on | Which hands are coupled |
| `position` | Off | Off, Superimpose, Blend |
| `positionRatio` | 0.3 | 0 to 1 |
| `maxPositionOffset` | 0 | Metres, superimpose only, 0 means unlimited |
| `partnerSmoothing` | 0.2 | Time constant in seconds |

### [ModulationProfileApplier](../Assets/For%20Demo/Scripts/Modulation/ModulationProfileApplier.cs)

Writes `profile` into every modulator below it, every frame, so edits apply live. Enables the component that matches the selected mode and disables the other one. Execution order -70. It finds the modulators once when it is enabled: hands by object names that start with `Left`, filters by names that contain `Partner Slow`. Used on the desktop-demo avatars; the headset prefabs do not have it, and the All-in-One scene uses `LinkApplier` instead.

## Avatar

### [UniversalAvatarLoaderNew](../Assets/For%20Demo/Scripts/Avatar/UniversalAvatarLoaderNew.cs)

Dresses the IK rig in the meshes and proportions of another avatar prefab. Context menu: *Load and Align*.

| Field | Default | Shipped | Meaning |
| --- | --- | --- | --- |
| `sourcePrefab` | none | L `Male_6-3`, F `Female_7-2`, O `Female_6-2` | Avatar to show |
| `targetAvatar` | none | the rig instance | Receives the meshes |
| `rigSelection` | ByPrefabName | | ByPrefabName, Masculine, Feminine |
| `forceMale` | off | | Rig to use when no keyword matches |
| `maleAvatarRig`, `femaleAvatarRig` | none | `Masculine_XR`, `Feminine_XR` | Humanoid avatars |
| `femaleKeywords`, `maleKeywords` | feminine, female / masculine, male | | Checked in this order, lower case |
| `loadOnStart` | on | | Load in `Start` |
| `updateWhenOffscreen` | on | | Keep skinned meshes updating off screen |

Used in `AvatarLoader.prefab`, which is part of every avatar prefab of the role scenes.

### [IKTargetFollowVRRig](../Assets/For%20Demo/Scripts/Avatar/IKTargetFollowVRRig.cs)

Places the body under the head, turns it toward the gaze, and moves the head and hand IK targets. The file also contains the serializable class `VRMap`.

| Field | Default | Shipped | Meaning |
| --- | --- | --- | --- |
| `turnSmoothness` | 0.1 | | Share of the remaining yaw per frame at the reference rate |
| `referenceFrameRate` | 72 | | Rate at which `turnSmoothness` is specified |
| `head`, `leftHand`, `rightHand` | empty | assigned | `VRMap`: `vrTarget`, `ikTarget`, `trackingPositionOffset` (0, 0, 0), `trackingRotationOffset` (0, 0, 0) |
| `headBodyPositionOffset` | (0, 0, 0) | (0, -0.54, 0) | From the head to the avatar origin, world axes |
| `headBodyYawOffset` | 0 | | Degrees |

Used on `RPM_Avatar_Rig`. In `Demo Complete F` the targets are the modulated nodes, in the other prefabs the raw ones. The All-in-One prefabs use `BodyDriver` instead.

### [IKFootSolver](../Assets/For%20Demo/Scripts/Avatar/IKFootSolver.cs)

Procedural foot placement. The feet never step at the same time. `Snap()` puts the foot on the ground below the body at once, after the avatar was moved to another place.

| Field | Default | Shipped | Meaning |
| --- | --- | --- | --- |
| `terrainLayer` | none | Default | Layers the ray hits |
| `body`, `otherFoot` | none | assigned | Reference transform, other solver |
| `speed` | 4 | | Step speed |
| `stepDistance` | 0.2 | | Distance that triggers a step, metres |
| `stepLength`, `sideStepLength` | 0.2, 0.1 | | Step lengths, metres |
| `stepHeight` | 0.3 | | Arc height, metres |
| `footOffset` | (0, 0, 0) | | Added to the landing point |
| `footRotOffset` | (0, 0, 0) | (-120, 180, 0) | Foot rotation, degrees |
| `footYPosOffset` | 0.1 | | Foot height above the ground, metres |
| `rayStartYOffset`, `rayLength` | 0, 1.5 | | Ground ray |
| `isMovingForward` | set at run time | | Direction of the last step |

Used on `Left Leg IK_target` and `Right Leg IK_target` of `RPM_Avatar_Rig`.

### [NormcoreMouthDriverNew](../Assets/For%20Demo/Scripts/Avatar/NormcoreMouthDriverNew.cs)

Opens the mouth with the voice level.

| Field | Default | Shipped | Meaning |
| --- | --- | --- | --- |
| `sensitivity` | 8 | 1.5 | Level multiplier before clamping to 0..1 |
| `smoothSpeed` | 15 | 20 | Smoothing rate |
| `weightGain` | 1.5 | | Multiplier for every blendshape weight |
| `silenceDb` | -42 | | Received audio at or below this level is silence |
| `mouthOpenName`, `mouthSmileName` | mouthOpen, mouthSmile | | Blendshape names |
| `ignoredMeshNames` | EyeLeft, EyeRight | | Meshes to skip |
| `headMeshName`, `headMaxOpen`, `headMaxSmile` | Wolf3D_Head, 1.5, 0.39 | | Limits of the head mesh |
| `teethMeshName`, `teethMaxOpen` | Wolf3D_Teeth, 0.8 | | Limit of the teeth mesh |
| `otherMaxOpen` | 1 | | Limit of every other mesh |
| `avatarVoice`, `audioOutput`, `rootRealtimeView` | filled at run time | | For inspection only |

Used on `Head` of `Demo Complete L`, `Demo Complete F`, and `Demo Complete O`.

### [EyeAnimationHandlerNew](../Assets/For%20Demo/Scripts/Avatar/EyeAnimationHandlerNew.cs)

Blinks at a fixed interval through two blendshapes. It searches for a mesh with the left blendshape every 0.5 s. The included models have none, so it stays idle with them.

| Field | Default | Meaning |
| --- | --- | --- |
| `blinkSpeed` | 0.1 | Seconds to close, and again to open |
| `blinkInterval` | 3 | Seconds between two blinks |
| `maxBlinkWeight` | 1 | Weight of closed eyes |
| `enableEyeRotation` | off | Reserved, not implemented |
| `debugForceClose` | off | Keep the eyes closed |
| `headMesh` | none | Found automatically |
| `preferredMeshName` | Head | Preferred mesh name |
| `blinkLeftName`, `blinkRightName` | eyeBlinkLeft, eyeBlinkRight | Blendshape names |

Used on `RPM_Avatar_Rig`.

### [SetCameraParent](../Assets/For%20Demo/Scripts/Avatar/SetCameraParent.cs)

Attaches the scene camera to the avatar of the local user and gives it back when the connection drops.

| Field | Default | Meaning |
| --- | --- | --- |
| `mainCamera` | none | `Camera.main` while empty |
| `rootPrefab` | none, assigned in the prefabs | Avatar root with the `RealtimeView` |

Used on `Camera Object` of the three user avatars. Disabled on the controller avatar.

## Hand tracking

### [RpmHandDriver](../Assets/For%20Demo/Scripts/HandTracking/RpmHandDriver.cs)

Subclass of `XRHandSkeletonDriver` (XR Hands). Applies joint poses in `LateUpdate`, once tracking data has arrived. Context menu *Set Bone References* fills the joint list from the bone names below `handBone`.

| Field | Default | Meaning |
| --- | --- | --- |
| `handBone` | none, assigned in the scenes | `LeftHand` or `RightHand` bone of the skeleton to drive |
| inherited | | `XR Hand Tracking Events`, `Root Transform`, `Joint Transform References` |

Used on `LeftFingerMover` and `RightFingerMover` of the XR rig. In each headset scene they drive the user's own `Hand Receiver`.

### [HandBoneUpdater](../Assets/For%20Demo/Scripts/HandTracking/HandBoneUpdater.cs)

Copies the finger pose of a tagged source hand to the bones with the same names.

| Field | Default | Shipped | Meaning |
| --- | --- | --- | --- |
| `sourceRootTag` | empty | `LeftHandL`, `RightHandL`, and so on | Tag of the source hand |
| `searchIntervalSeconds` | 1 | | Time between two searches |

Used on both hand bones of `Demo Complete L`, `Demo Complete F`, and `Demo Complete O`.

### [TakeOwnershipOnStart](../Assets/For%20Demo/Scripts/HandTracking/TakeOwnershipOnStart.cs)

Claims the `RealtimeView` and its children once the client is connected, and again after a reconnect.

| Field | Default | Meaning |
| --- | --- | --- |
| `waitRealtimeTimeout` | 5 | Seconds without a connection before a warning |
| `retryTimeoutAfterConnected` | 5 | Seconds of failed requests before a warning |
| `retryIntervalSeconds` | 0.25 | Time between two requests or checks |

Used on the `Hand Receiver` roots. Enabled only on the receiver of the scene's own user.

## Session

These scripts drive the role scenes. The All-in-One scene has its own session, see [below](#all-in-one).

### [ExtensionController](../Assets/For%20Demo/Scripts/Session/ExtensionController.cs)

Keyboard control of the monitor.

| Field | Default | Meaning |
| --- | --- | --- |
| `movementTriggers` | none | Found by name while empty |
| `nextStepKey` | Space | Advances by one step |
| `controllerObjectName` | XR Origin (XR Rig) Controller | Object that holds the trigger |
| `lookupIntervalSeconds` | 0.5 | Time between two lookups |

Used on `control` in `Monitor`.

### [ExtensionEmptyMoveTrigger](../Assets/For%20Demo/Scripts/Session/ExtensionEmptyMoveTrigger.cs)

Holds the steps on the monitor and moves the rig root.

| Field | Default | Shipped | Meaning |
| --- | --- | --- | --- |
| `targetPositions` | 13 empty entries | (1, 0, 0) to (22, 0, 0) | Rig position of each step |
| `lookupIntervalSeconds` | 0.5 | | Time between two lookups |

Used on the rig root in `Monitor`.

### [ExtensionMovementHandler](../Assets/For%20Demo/Scripts/Session/ExtensionMovementHandler.cs)

Plays the clip of the current step on every client. A client that joins late starts with the step it finds.

| Field | Default | Shipped | Meaning |
| --- | --- | --- | --- |
| `targetPositions` | 22 empty entries | (1, 0, 0) to (22, 0, 0) | Avatar position of each step |
| `movementAudioClips` | 22 empty entries | all empty | Clip of each step |
| `audioSourceName` | Audio Source | | Scene object with the `AudioSource` |
| `positionTolerance` | 0.05 | | Metres |
| `lookupIntervalSeconds` | 0.5 | | Time between two lookups |

Used on the root of `Demo Extension VR Player Transparent Controller`.

### [SceneCanvasController](../Assets/For%20Demo/Scripts/Session/SceneCanvasController.cs)

Shows and hides panels according to the step.

| Field | Default | Shipped | Meaning |
| --- | --- | --- | --- |
| `targetPlayerName` | Demo Extension VR Player Transparent Controller(Clone) | | Run-time name of the controller avatar |
| `distanceThreshold` | 0.05 | | Metres |
| `lookupIntervalSeconds` | 0.5 | | Time between two lookups |
| `checkpoints` | empty | 6 entries: x = 8, 11, 13, 14, 15, 18 | `targetPosition`, `canvasesToShow`, `hideOthers` (on) |

Used on `Scene Canvas Manager` in the three headset scenes.

### [CanvasTimeReveal](../Assets/For%20Demo/Scripts/Session/CanvasTimeReveal.cs)

Shows one of six variants, chosen by the current minute modulo 6. Fields: `hiddenObjects` (six variants), `variantLabels` (six labels, `ABC` to `CBA`, that only appear in the log). Used on `Task 2 Board`.

### [CanvasTimeRevealTask3](../Assets/For%20Demo/Scripts/Session/CanvasTimeRevealTask3.cs)

Shows one of two variants, chosen by the half of the current minute. Field: `hiddenObjects` (two variants). Used on `Task 3 Board`. Disabled in the Observer scene, which shows a fixed variant.

## Survey

### [LikertTouchOption](../Assets/For%20Demo/Scripts/Survey/LikertTouchOption.cs)

One touchable option of a slider.

| Field | Default | Shipped | Meaning |
| --- | --- | --- | --- |
| `scoreValue` | 0 | | Value to write |
| `autoParseValueFromName` | on | | Read the value from the first integer in the object name |
| `requiredTag` | Untagged | empty | Tag of the touching collider, empty accepts any |
| `onlyReactToOtherTriggers` | on | | Ignore colliders that are not triggers |
| `hideHandleOnStart` | on | | Hide the handle until the slider is answered |
| `cooldownSeconds` | 0.5 | | Ignore further touches for this time |

Used on every `Fill` object of the two touch panels (70 and 42).

### [SurveyPanelSubmit](../Assets/For%20Demo/Scripts/Survey/SurveyPanelSubmit.cs)

Abstract base of the confirm buttons: checks that every slider was answered, writes one CSV file, closes the panel. A subclass fills the columns.

| Field | Default | Shipped | Meaning |
| --- | --- | --- | --- |
| `requiredTag` | Untagged | empty | Tag of the touching collider, empty accepts any |
| `cooldownSeconds` | 1 | | Wait after a failed save |
| `onlyReactToOtherTriggers` | on | | Ignore colliders that are not triggers |

### [SurveyConfirmButton](../Assets/For%20Demo/Scripts/Survey/SurveyConfirmButton.cs)

Saves raw values, the means of two groups of sliders, and a composite `(B + (scaleMax - A)) / 2`.

| Field | Default | Meaning |
| --- | --- | --- |
| `subscaleAName`, `subscaleBName`, `compositeName` | SubscaleA, SubscaleB, Composite | Column names |
| `itemsPerSubscale` | 7 | Sliders per group, in hierarchy order |
| `scaleMax` | 6 | Minimum plus maximum of the scale, so 6 for 1 to 5 |

Used on `Confirm` of `Rating Panel A`.

### [SurveyConfirmButtonPart3](../Assets/For%20Demo/Scripts/Survey/SurveyConfirmButtonPart3.cs)

Saves the slider values as they are. No extra fields. Used on `Confirm` of `Rating Panel B`.

## Logging

### [CsvLogWriter](../Assets/For%20Demo/Scripts/Logging/CsvLogWriter.cs)

Plain class, no component. Buffered CSV writer with one time-stamped file, a flush interval, and one log message on failure. Used by both loggers and by the All-in-One `MovementLog`.

### [ExtensionDataLog](../Assets/For%20Demo/Scripts/Logging/ExtensionDataLog.cs)

Movement log of the three avatars, 65 columns.

| Field | Default | Meaning |
| --- | --- | --- |
| `leader`, `follower`, `observer`, and their head and hand transforms | none | Found by tag and name |
| `leaderTag`, `followerTag`, `observerTag` | LeaderTag, FollowerTag, ObserverTag | Avatar roots |
| `headName`, `leftHandName`, `rightHandName` | Head, Left Hand, Right Hand | Tracked children |
| `modulatedHeadName`, `modulatedLeftHandName`, `modulatedRightHandName` | Head Modulated, Left Hand Modulated, Right Hand Modulated | Children of the Follower |
| `lookupIntervalSeconds` | 0.5 | Time between two lookups |
| `folderName` | System_Movement_Tracking_Data | Below `Application.persistentDataPath` |
| `filePrefix` | SystemTrackingData | Start of the file name |
| `flushIntervalSeconds` | 1 | Seconds between two flushes |

Used on `DataLoggerObject` in `Monitor`.

### [ViewAngleDataLog](../Assets/For%20Demo/Scripts/Logging/ViewAngleDataLog.cs)

Signed horizontal view angle for every ordered pair of avatars, plus the step. 9 columns.

| Field | Default | Meaning |
| --- | --- | --- |
| `leader`, `follower`, `observer`, `leaderHead`, `followerHead`, `observerHead` | none | Found by tag and name |
| `leaderTag`, `followerTag`, `observerTag` | LeaderTag, FollowerTag, ObserverTag | Avatar roots |
| `headName` | Head | Tracked head below each root |
| `stageControllerName` | Demo Extension VR Player Transparent Controller(Clone) | Its x position is the step, 0 while it is missing |
| `lookupIntervalSeconds` | 0.5 | Time between two lookups |
| `folderName` | System_Movement_Tracking_Data | Below `Application.persistentDataPath` |
| `filePrefix` | ViewAngleData | Start of the file name |
| `flushIntervalSeconds` | 1 | Seconds between two flushes |

Added to `DataLoggerObject` in `Monitor`.

## Desktop demo

| Script | Purpose | Fields |
| --- | --- | --- |
| [SimulatedRig](../Assets/For%20Demo/DesktopDemo/Scripts/SimulatedRig.cs) | Stands in for a headset and two hands. Order -100 | `head`, `leftHand`, `rightHand`; `motion` Idle (Wave, RaiseHands, Talk, Reach, Step); `speed` 1; `phase` 0; `eyeHeight` 1.6; `headOffset` (0, -0.08, -0.02); `leftWristOffset`, `rightWristOffset` identity. The builder copies the offsets from the XR rig |
| [TopologyDemoController](../Assets/For%20Demo/DesktopDemo/Scripts/TopologyDemoController.cs) | On-screen panel: topology, hand ratio, smoothing, motions. Edits a copy of the profile | `members` (label, rig, link, ghost, tag), `profile`, `topology` 0, `showPanel` on, `showGhosts` on |
| [RawPoseGhost](../Assets/For%20Demo/DesktopDemo/Scripts/RawPoseGhost.cs) | Markers at the tracked hands and lines to the displayed hands | `rawHead`, `rawLeft`, `rawRight`, `renderedHead`, `renderedLeft`, `renderedRight`, `ghostMaterial`; `visible` on |
| [OrbitCamera](../Assets/For%20Demo/DesktopDemo/Scripts/OrbitCamera.cs) | Right-drag orbit, scroll zoom | `target` (0, 1.15, 0), `distance` 3.4, `yaw` -90, `pitch` 8, `maxDistance` 3.6; the builder sets its own distance, yaw, and pitch |
| [DesktopDemoBuilder](../Assets/For%20Demo/DesktopDemo/Editor/DesktopDemoBuilder.cs) | Editor menu *Social Leading > Rebuild Desktop Demo*. Builds the scene from `Demo Complete F` and replaces the network components | none |

## All-in-One

In [`Assets/For Demo/AllInOne/Scripts`](../Assets/For%20Demo/AllInOne/Scripts), namespace `SocialLeading.AllInOne`, assembly `SocialLeadingTriad.AllInOne`. The scene builder adds the components to the scene objects `Local Rig`, `Realtime`, `Session`, `Boards`, `Links`, `Partners`, `Room`, `Panels`, `Operator`, and `App`, and sets their references. How they work together: [ALL_IN_ONE.md](ALL_IN_ONE.md).

### App and network

| Script | Purpose | Fields (default) |
| --- | --- | --- |
| `AllInOneApp` | States Starting, Lobby, Connecting, ChoosingSeat, InRoom: joining, seats, leaving, lost connection, Reconnect | Scene references |
| `LocalChoice` | What the local user chose; kept until the app ends. Also the enums `Experience`, `Director`, `Pace`, `JoinMode` | Static |
| `RoomConnection` | Online room `slt-aio-v2-room-N` or offline solo room; events `Joined`, `Failed`, `Lost`; `HasKey`, `PingMilliseconds` | `realtime`; 9 rooms, 15 s timeout |
| `SessionClock` | Shared clock: room time online, a frame clock offline. Order -200 | `realtime` |
| `RoomNews` | Messages about who comes and goes and what the room does | `session` |
| `CommandLineOptions`, `AutoPilot` | `-slt-` options of the networked tests and the driver that follows them | See [ALL_IN_ONE.md](ALL_IN_ONE.md#networked-tests-from-the-command-line) |

### People and avatars

| Script | Purpose | Fields (default) |
| --- | --- | --- |
| `TriadPlayer` | One person: networked player, simulated partner, or operator. Raw and displayed transforms, state, ghost flag | `head`, `leftHand`, `rightHand`, `headModulated`, `leftModulated`, `rightModulated`, `link`, `applier`, `dresser`, `fingers` |
| `PlayerState`, `PlayerStateModel`, `PlayerStateSync` | Avatar, role, ready, done mark, vote, device, user key, connection, muted; the owner writes, everybody reads | `voice`, `pushToTalk` (operator) |
| `Roster` | Everybody in the room, sorted by client id; `ByRole`, `IsTaken`, `FirstParticipant`, ghosts | Static |
| `TriadRole`, `RoleResolver`, `RoleKeeper` | Roles; the same conflict table on every client; moving the local user when it must give way | |
| `FingerModel`, `FingerSync`, `FingerCodec`, `FingerRig` | 19 joints per hand in 77 bytes, sent 20 times per second, applied to the avatar's fingers | `FingerRig`: `trackedRate` (18), `restRate` (10) |
| `BodyDriver` | Body under the displayed head, IK targets, feet after a move. Order -40 | `headOffset` (0, -0.54, 0), `turnSmoothness` (0.1), `referenceFrameRate` (72) |
| `AvatarCatalog`, `AvatarEntry`, `AvatarCache` | 42 avatars; entries in `Resources`, loaded when worn and unloaded when nobody wears them | `AvatarCatalog.items`: `id`, `resourcePath`, `masculine`, `thumbnail` |
| `AvatarDresser` | Puts any avatar of the catalog on one rig: `Wear(index)`, `Bone(name)`, `Hidden` | `animator`, `rigBuilder`, `armature`, `masculineRig`, `feminineRig` |
| `PreviewFigure`, `MouthDriver` | Mirrored figure in the lobby; mouth from voice level or simulated speech | `MouthDriver`: `sensitivity` (1.5), `smoothSpeed` (20), `weightGain` (1.5) |

### Local rig and desktop

| Script | Purpose | Fields (default) |
| --- | --- | --- |
| `LocalRig` | Headset or desktop, the raw poses that the avatar copies, seats, recentring, the view shift of the position channel. Order -92 | Scene references |
| `HandPoseSource`, `HeldController` | Wrist and finger joints of a tracked hand, or curl from trigger and grip of a controller | `events`, `leftSide`, `trackingSpace` |
| `LocalFingertips` | Index tips of the displayed avatar as poke pointers | `rig`, `left`, `right` |
| `HandRaiseDetector` | A raw hand above the head | `height` (0.15 m), `holdSeconds` (0.6) |
| `ThumbstickWalk` | Left stick walks, right stick turns | `speed` (1.2 m/s), `turnStep` (30 degrees), `deadZone` (0.2) |
| `SeatMap` | Seats, visitor place, seat frames, room limits; eye height 1.6 m | Static |
| `DesktopBody`, `DesktopKeys` | Desktop body with third-person view; keys of a person with a seat | `walkLimit` (3.4 m), wrist rotations |

### Links, session, boards

| Script | Purpose | Fields (default) |
| --- | --- | --- |
| `LinkSettings` | Topology, hands, ratio, per-axis share, which hands, mirror, smoothing, position channel; `SourceOf(role)`; `Study` (the fixed link of a full session) | Struct |
| `LinkDirector` | Tells every body who moves it. Order -75 | `session` |
| `LinkApplier` | Ramps and rewiring of one avatar's modulators. Order -74 | Ramp 0.7 s, hand offset 0.5 m, head offset 0.6 m |
| `RawHandMarkers` | Spheres at the raw hands of moved avatars, this client only | `material`, `radius` (0.02 m) |
| `SessionModel`, `SharedSession` | The room's state, and the only class that writes it; it checks every right. Order -80 | `script` |
| `SessionDirector` | Ready, votes, done marks of the local user; advances an automatic session on the authority's client. Order -70 | `session`, `hands`, `boards` |
| `StepPresenter` | Narration at the right offset, captions, boards | `session`, `boards`, `narration`, `rig` |
| `StudyScript`, `VariantRoles` | Steps and timing rules; which board part a role sees for a draw | `steps`, `quickScale` (0.1), `quickMin` (4), `quickCap` (12) |
| `BoardSet`, `VariantBoard` | Boards of the local user in the seat frame; parts per role and draw | `boards` (id, prefab, position, yaw) |
| `SurveyPanel`, `SurveyOption`, `LocalAnswerStore` | Questionnaire panels and their answer boxes; CSV files on the device | `panelId`, `kind`, `sliders`, `rows`, `confirm`, `notice` |

### Partners, operator, room, panels

| Script | Purpose | Fields (default) |
| --- | --- | --- |
| `PartnerManager`, `SimulatedPartner`, `PartnerMotion`, `BodyPose` | Simulated people on empty seats and their movement per role, step, and time | `PartnerManager.avatars` (Male_6-3, Female_7-2, Female_6-2) |
| `OperatorConsole`, `OperatorPanel`, `OperatorCamera` | The operator's keys, panel, and desktop camera views | Scene references |
| `MovementLog` | Movement and view-angle files of an operator, same columns as the monitor | `session` |
| `MirrorWalls`, `RoomQuality` | Mirror cameras with a budget; quality at run time | `ownInterval` (2), `otherInterval` (6); `playerLevel` (5), `antiAliasing` (4), `pixelLights` (2) |
| `StartPanel`, `SeatPanel`, `RoomMenu`, `SidePanel`, `LinkPanel`, `RoomPanel`, `SessionHud`, `RoleLabels`, `DesktopDock` | The panels; see [ALL_IN_ONE.md](ALL_IN_ONE.md#panels) | `StartPanel.position` (0, 1.45, -0.55) |

### Editor

In `Assets/For Demo/AllInOne/Editor`, assembly `SocialLeadingTriad.AllInOne.Editor`. The menu classes are in the global namespace, so that `-executeMethod` can name them directly.

| Script | Purpose |
| --- | --- |
| `AllInOneContentBuilder` | Menu *1 Rebuild Content*: avatar catalog and entries, `StudyScript.asset` from `StudyScriptText`, board and questionnaire prefabs from the originals |
| `AllInOnePrefabBuilder` | Menu *2 Rebuild Prefabs*: player, operator, partner, and preview figure from `Demo Complete F` |
| `AllInOneSceneBuilder` | Menus *3 Rebuild Scene*, *4 Update Build Settings*, *Rebuild Everything* |
| `BuildAllInOne` | Menus *Build Android APK*, *Build Windows Player*; `-executeMethod BuildAllInOne.Android` or `.Windows` |
| `AllInOneSmokeTest`, `AllInOneSmokeSteps` (7 files) | Menu *Run Smoke Test*; `-executeMethod AllInOneSmokeTest.Run` |
| `AllInOneAssets`, `StudyScriptText` | Paths, asset ids, and helpers; the table of steps |

## DemoKit

Interface and input kit in [`Assets/For Demo/DemoKit`](../Assets/For%20Demo/DemoKit), namespace `DemoKit`, see [ARCHITECTURE.md](ARCHITECTURE.md#demokit).

| Folder | Main classes |
| --- | --- |
| `Runtime/UI` | `DemoUi` (create, find, click), `DemoBuilder`, `DemoPanel`, `DemoPages`, `DemoLabel`, `DemoButton`, `DemoCard`, `DemoScrollGrid`, `DemoStepper`, `DemoSlider`, `DemoSwitch`, `DemoToggleRow`, `DemoStatus`, `DemoProgressBar`, `DemoProgressDots`, `DemoCaptionBar`, `DemoToast`, `DemoTarget`, `DemoHotspot` |
| `Runtime/Input` | `DemoInput`, `DemoPointerRay`, `DemoPointerPoke`, `DemoPointerMouse`, `DemoPress`, `DemoPoseDriver` |
| `Runtime/Rig` | `DemoDesktopRig`, `DemoFade`, `DemoXr` |
| `Runtime/Core` | `DemoTheme` (colours, sizes, fonts), `DemoSprites` (icons), shapes, easing, clock |
| `Runtime/Sample`, `Editor`, `Fonts` | Sample panel; menu **Demo Kit**; Inter (SIL Open Font License 1.1) |

## Prefabs

| Prefab | Content |
| --- | --- |
| `For Demo/Prefabs/Network/Avatars/Resources/Demo Complete L`, `Demo Complete F`, `Demo Complete O` | Networked user avatars of the role scenes |
| `For Demo/Prefabs/Network/Resources/Demo Extension VR Player Transparent Controller` | Invisible networked avatar of the monitor |
| `For Demo/Prefabs/Network/Realtime + VR Player Complete Prefab 3` | `Realtime` and `RealtimeAvatarManager` |
| `For Demo/Prefabs/Avatar/RPM_Avatar_Rig` | IK rig without meshes |
| `For Demo/Prefabs/Avatar/AvatarLoader` | `UniversalAvatarLoaderNew` with both humanoid rigs |
| `For Demo/Prefabs/Rig/XR Origin (XR Rig) 3` | XR rig with head, wrist, and finger trackers |
| `For Demo/Prefabs/Rig/ObjectFingerMover` | Finger drivers, inactive part of the controller avatar |
| `For Demo/Prefabs/Session/Scene Canvas Manager`, `DataLoggerObject` | `SceneCanvasController`; `ExtensionDataLog` (the `Monitor` scene adds `ViewAngleDataLog`) |
| `Shared/Prefabs/Rig/Camera Local Object` | Rendering camera that the avatar picks up |
| `Shared/Prefabs/Rig/XR Interaction Manager OBE` | Interaction manager and input action manager |
| `For Demo/AllInOne/Prefabs/Resources/AllInOne Player`, `AllInOne Operator` | Networked player and operator of the All-in-One scene |
| `For Demo/AllInOne/Prefabs/AllInOne Partner`, `AllInOne Preview Figure`, `Boards/` | Simulated partner, lobby figure, seven boards |
