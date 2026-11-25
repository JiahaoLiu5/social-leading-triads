# Components

Every first-party script, with its inspector fields. "Default" is the value in the code. "Shipped" is the value stored in the prefab or scene when it differs. Scripts are in `Assets/SocialLeadingTriad/Scripts/` and `Assets/SocialLeadingTriad/Demo/`.

How the parts work together: [ARCHITECTURE.md](ARCHITECTURE.md).

## Modulation

### [GetPartnerTransform](../Assets/SocialLeadingTriad/Scripts/Modulation/GetPartnerTransform.cs)

Finds the avatar that moves this one and mirrors its head and hand poses into this avatar's partner children. Execution order -60. Properties: `Source`, `HasSource`.

| Field | Default | Meaning |
|---|---|---|
| `sourceTag` | empty | Tag of the avatar that moves this one. Empty pairs the only two registered avatars |
| `linkEnabled` | on | Off lets this avatar keep its own movement |
| `sharedEntitiesEditor`, `myTransform` | filled at run time | For inspection only |

Used on the roots of `Complete F` and `Complete L`, and on the three demo avatars.

### [MovementModulator](../Assets/SocialLeadingTriad/Scripts/Modulation/MovementModulator.cs)

Abstract base of the four modulators below. Finds the `GetPartnerTransform` among its parents (`LinkActive`) and computes the heading alignment. No fields.

### [HandMixedFollowSystem](../Assets/SocialLeadingTriad/Scripts/Modulation/HandMixedFollowSystem.cs)

Blends a hand with the partner's hand, head-relative and heading-aligned. Execution order -45.

| Field | Default | Shipped | Meaning |
|---|---|---|---|
| `myHead`, `myHand`, `partnerHead`, `partnerHand`, `modulatedHead` | none | assigned | Inputs. `partnerHand` points to the filtered hand |
| `followRatio` | 0.5 | 0.3 | 0 keeps the own hand, 1 copies the partner |
| `axisRatio` | (1, 1, 1) | | Scales the ratio per axis, in the avatar's root space |
| `mirror` | off | | Reflects the partner's movement left to right |
| `mirrorPartnerHand` | none | | Hand to read while mirroring. Falls back to `partnerHand` |

Used on `Left Hand Modulated` and `Right Hand Modulated` of `Complete F` and the demo avatars. Enabled.

### [HandAddedFollowSystem](../Assets/SocialLeadingTriad/Scripts/Modulation/HandAddedFollowSystem.cs)

Adds a share of the partner's hand displacement to the own hand. Execution order -45.

| Field | Default | Shipped | Meaning |
|---|---|---|---|
| `myHead`, `myHand`, `partnerHead`, `partnerHand`, `modulatedHead` | none | assigned | Inputs. `partnerHand` points to the unfiltered hand |
| `addRatio` | 0.5 | 0.35 | Share of the displacement |
| `maxOffset` | 0 | | Largest offset in metres, 0 means unlimited |

Same objects as above. Disabled as shipped.

### [HeadAddedFollowSystem](../Assets/SocialLeadingTriad/Scripts/Modulation/HeadAddedFollowSystem.cs)

Adds a share of the partner's horizontal head displacement. Execution order -50.

| Field | Default | Shipped | Meaning |
|---|---|---|---|
| `myHead`, `partnerHead` | none | assigned | Inputs |
| `addRatio` | 0.5 | 0 | 0 passes the own head through |
| `maxOffset` | 0 | | Largest horizontal offset in metres, 0 means unlimited |

Used on `Head Modulated` of `Complete F` and the demo avatars. Enabled, with ratio 0.

### [HeadMixedFollowSystem](../Assets/SocialLeadingTriad/Scripts/Modulation/HeadMixedFollowSystem.cs)

Blends the horizontal head position with the partner's. Execution order -50. Fields: `myHead`, `partnerHead`, `followRatio` (0.5). On `Head Modulated`, disabled as shipped.

### [LocalFollowSystem](../Assets/SocialLeadingTriad/Scripts/Modulation/LocalFollowSystem.cs)

Copies the local pose of `UpStreamTarget`. Execution order -50. On the three modulated nodes of `Complete F`, disabled as shipped.

### [SlowFollowSystem](../Assets/SocialLeadingTriad/Scripts/Modulation/SlowFollowSystem.cs)

Low-pass filter for a local pose. Execution order -55.

| Field | Default | Shipped | Meaning |
|---|---|---|---|
| `UpStreamTarget` | none | assigned | Pose to follow |
| `lerpTime` | 0.5 | 0.2 on the two partner hands | Time constant in seconds, 0 copies directly |

Enabled on `Left Hand Partner Slow` and `Right Hand Partner Slow`. Disabled copies sit on the modulated nodes.

### [ModulationProfile](../Assets/SocialLeadingTriad/Scripts/Modulation/ModulationProfile.cs)

Asset that stores one coupling design. Create it with *Assets > Create > Social Leading > Modulation Profile*. The demo uses `Demo/DemoProfile.asset`.

| Field | Default | Meaning |
|---|---|---|
| `hands` | Blend | Off, Blend, Superimpose |
| `handRatio` | 0.3 | 0 to 1 |
| `handAxisRatio` | (1, 1, 1) | Per axis, blend only |
| `leftHand`, `rightHand` | on | Which hands are coupled |
| `position` | Off | Off, Superimpose, Blend |
| `positionRatio` | 0.3 | 0 to 1 |
| `maxPositionOffset` | 0 | Metres, superimpose only, 0 means unlimited |
| `partnerSmoothing` | 0.2 | Time constant in seconds |

### [ModulationProfileApplier](../Assets/SocialLeadingTriad/Scripts/Modulation/ModulationProfileApplier.cs)

Writes `profile` into every modulator below it, every frame, so edits apply live. Enables the component that matches the selected mode and disables the other one. Execution order -70. It finds hands by object names that start with `Left` and filters by names that contain `Partner Slow`. Used on the demo avatars; the headset prefabs do not have it.

## Avatar

### [UniversalAvatarLoaderNew](../Assets/SocialLeadingTriad/Scripts/Avatar/UniversalAvatarLoaderNew.cs)

Dresses the IK rig in the meshes and proportions of another avatar prefab. Context menu: *Load and Align*.

| Field | Default | Shipped | Meaning |
|---|---|---|---|
| `sourcePrefab` | none | L `Male_6-3`, F `Female_7-2`, O `Female_6-2` | Avatar to show |
| `targetAvatar` | none | the rig instance | Receives the meshes |
| `rigSelection` | ByPrefabName | | ByPrefabName, Masculine, Feminine |
| `forceMale` | off | | Rig to use when no keyword matches |
| `maleAvatarRig`, `femaleAvatarRig` | none | `Masculine_XR`, `Feminine_XR` | Humanoid avatars |
| `femaleKeywords`, `maleKeywords` | feminine, female / masculine, male | | Checked in this order, lower case |
| `loadOnStart` | on | | Load in `Start` |
| `updateWhenOffscreen` | on | | Keep skinned meshes updating off screen |

Used in `AvatarLoader.prefab`, which is part of every avatar prefab.

### [IKTargetFollowVRRig](../Assets/SocialLeadingTriad/Scripts/Avatar/IKTargetFollowVRRig.cs)

Places the body under the head, turns it toward the gaze, and moves the head and hand IK targets. The file also contains the serializable class `VRMap`.

| Field | Default | Shipped | Meaning |
|---|---|---|---|
| `turnSmoothness` | 0.1 | | Share of the remaining yaw per frame at the reference rate |
| `referenceFrameRate` | 72 | | Rate at which `turnSmoothness` is specified |
| `head`, `leftHand`, `rightHand` | empty | assigned | `VRMap`: `vrTarget`, `ikTarget`, `trackingPositionOffset` (0, 0, 0), `trackingRotationOffset` (0, 0, 0) |
| `headBodyPositionOffset` | (0, 0, 0) | (0, -0.54, 0) | From the head to the avatar origin, world axes |
| `headBodyYawOffset` | 0 | | Degrees |

Used on `RPM_Avatar_Rig`. In `Complete F` the targets are the modulated nodes, in the other prefabs the raw ones.

### [IKFootSolver](../Assets/SocialLeadingTriad/Scripts/Avatar/IKFootSolver.cs)

Procedural foot placement. The feet never step at the same time.

| Field | Default | Shipped | Meaning |
|---|---|---|---|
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

### [NormcoreMouthDriverNew](../Assets/SocialLeadingTriad/Scripts/Avatar/NormcoreMouthDriverNew.cs)

Opens the mouth with the voice level.

| Field | Default | Shipped | Meaning |
|---|---|---|---|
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

Used on `Head` of `Complete L`, `Complete F`, and `Complete O`.

### [EyeAnimationHandlerNew](../Assets/SocialLeadingTriad/Scripts/Avatar/EyeAnimationHandlerNew.cs)

Blinks at a fixed interval through two blendshapes. It searches for a mesh with the left blendshape every 0.5 s. The included models have none, so it stays idle with them.

| Field | Default | Meaning |
|---|---|---|
| `blinkSpeed` | 0.1 | Seconds to close, and again to open |
| `blinkInterval` | 3 | Seconds between two blinks |
| `maxBlinkWeight` | 1 | Weight of closed eyes |
| `enableEyeRotation` | off | Reserved, not implemented |
| `debugForceClose` | off | Keep the eyes closed |
| `headMesh` | none | Found automatically |
| `preferredMeshName` | Head | Preferred mesh name |
| `blinkLeftName`, `blinkRightName` | eyeBlinkLeft, eyeBlinkRight | Blendshape names |

Used on `RPM_Avatar_Rig`.

### [SetCameraParent](../Assets/SocialLeadingTriad/Scripts/Avatar/SetCameraParent.cs)

Attaches the scene camera to the avatar of the local user and gives it back when the connection drops.

| Field | Default | Meaning |
|---|---|---|
| `mainCamera` | none | `Camera.main` while empty |
| `rootPrefab` | none, assigned in the prefabs | Avatar root with the `RealtimeView` |

Used on `Camera Object` of the three user avatars. Disabled on the controller avatar.

## Hand tracking

### [RpmHandDriver](../Assets/SocialLeadingTriad/Scripts/HandTracking/RpmHandDriver.cs)

Subclass of `XRHandSkeletonDriver` (XR Hands). Applies joint poses in `LateUpdate`, once tracking data has arrived. Context menu *Set Bone References* fills the joint list from the bone names below `handBone`.

| Field | Default | Meaning |
|---|---|---|
| `handBone` | none, assigned in the scenes | `LeftHand` or `RightHand` bone of the skeleton to drive |
| inherited | | `XR Hand Tracking Events`, `Root Transform`, `Joint Transform References` |

Used on `LeftFingerMover` and `RightFingerMover` of the XR rig. In each headset scene they drive the user's own `Hand Receiver`.

### [HandBoneUpdater](../Assets/SocialLeadingTriad/Scripts/HandTracking/HandBoneUpdater.cs)

Copies the finger pose of a tagged source hand to the bones with the same names.

| Field | Default | Shipped | Meaning |
|---|---|---|---|
| `sourceRootTag` | empty | `LeftHandL`, `RightHandL`, and so on | Tag of the source hand |
| `searchIntervalSeconds` | 1 | | Time between two searches |

Used on both hand bones of `Complete L`, `Complete F`, and `Complete O`.

### [TakeOwnershipOnStart](../Assets/SocialLeadingTriad/Scripts/HandTracking/TakeOwnershipOnStart.cs)

Claims the `RealtimeView` and its children once the client is connected, and again after a reconnect.

| Field | Default | Meaning |
|---|---|---|
| `waitRealtimeTimeout` | 5 | Seconds without a connection before a warning |
| `retryTimeoutAfterConnected` | 5 | Seconds of failed requests before a warning |
| `retryIntervalSeconds` | 0.25 | Time between two requests or checks |

Used on the `Hand Receiver` roots. Enabled only on the receiver of the scene's own user.

## Session

### [ExtensionController](../Assets/SocialLeadingTriad/Scripts/Session/ExtensionController.cs)

Keyboard control of the monitor.

| Field | Default | Meaning |
|---|---|---|
| `movementTriggers` | none | Found by name while empty |
| `nextStepKey` | Space | Advances by one step |
| `controllerObjectName` | XR Origin (XR Rig) Controller | Object that holds the trigger |
| `lookupIntervalSeconds` | 0.5 | Time between two lookups |

Used on `control` in `Monitor`.

### [ExtensionEmptyMoveTrigger](../Assets/SocialLeadingTriad/Scripts/Session/ExtensionEmptyMoveTrigger.cs)

Holds the steps on the monitor and moves the rig root.

| Field | Default | Shipped | Meaning |
|---|---|---|---|
| `targetPositions` | 13 empty entries | (1, 0, 0) to (22, 0, 0) | Rig position of each step |
| `lookupIntervalSeconds` | 0.5 | | Time between two lookups |

Used on the rig root in `Monitor`.

### [ExtensionMovementHandler](../Assets/SocialLeadingTriad/Scripts/Session/ExtensionMovementHandler.cs)

Plays the clip of the current step on every client. A client that joins late starts with the step it finds.

| Field | Default | Shipped | Meaning |
|---|---|---|---|
| `targetPositions` | 22 empty entries | (1, 0, 0) to (22, 0, 0) | Avatar position of each step |
| `movementAudioClips` | 22 empty entries | all empty | Clip of each step |
| `audioSourceName` | Audio Source | | Scene object with the `AudioSource` |
| `positionTolerance` | 0.05 | | Metres |
| `lookupIntervalSeconds` | 0.5 | | Time between two lookups |

Used on the root of `Extension VR Player Transparent Controller`.

### [SceneCanvasController](../Assets/SocialLeadingTriad/Scripts/Session/SceneCanvasController.cs)

Shows and hides panels according to the step.

| Field | Default | Shipped | Meaning |
|---|---|---|---|
| `targetPlayerName` | Extension VR Player Transparent Controller(Clone) | | Run-time name of the controller avatar |
| `distanceThreshold` | 0.05 | | Metres |
| `lookupIntervalSeconds` | 0.5 | | Time between two lookups |
| `checkpoints` | empty | 6 entries: x = 8, 11, 13, 14, 15, 18 | `targetPosition`, `canvasesToShow`, `hideOthers` (on) |

Used on `Scene Canvas Manager` in the three headset scenes.

### [CanvasTimeReveal](../Assets/SocialLeadingTriad/Scripts/Session/CanvasTimeReveal.cs)

Shows one of six variants, chosen by the current minute modulo 6. Fields: `hiddenObjects` (six variants), `variantLabels` (six labels, `ABC` to `CBA`, that only appear in the log). Used on `Task 2 Board`.

### [CanvasTimeRevealTask3](../Assets/SocialLeadingTriad/Scripts/Session/CanvasTimeRevealTask3.cs)

Shows one of two variants, chosen by the half of the current minute. Field: `hiddenObjects` (two variants). Used on `Task 3 Board`. Disabled in the Observer scene, which shows a fixed variant.

## Survey

### [LikertTouchOption](../Assets/SocialLeadingTriad/Scripts/Survey/LikertTouchOption.cs)

One touchable option of a slider.

| Field | Default | Shipped | Meaning |
|---|---|---|---|
| `scoreValue` | 0 | | Value to write |
| `autoParseValueFromName` | on | | Read the value from the first integer in the object name |
| `requiredTag` | Untagged | empty | Tag of the touching collider, empty accepts any |
| `onlyReactToOtherTriggers` | on | | Ignore colliders that are not triggers |
| `hideHandleOnStart` | on | | Hide the handle until the slider is answered |
| `cooldownSeconds` | 0.5 | | Ignore further touches for this time |

Used on every `Fill` object of the two touch panels (70 and 42).

### [SurveyPanelSubmit](../Assets/SocialLeadingTriad/Scripts/Survey/SurveyPanelSubmit.cs)

Abstract base of the confirm buttons: checks that every slider was answered, writes one CSV file, closes the panel. A subclass fills the columns.

| Field | Default | Shipped | Meaning |
|---|---|---|---|
| `requiredTag` | Untagged | empty | Tag of the touching collider, empty accepts any |
| `cooldownSeconds` | 1 | | Wait after a failed save |
| `onlyReactToOtherTriggers` | on | | Ignore colliders that are not triggers |

### [SurveyConfirmButton](../Assets/SocialLeadingTriad/Scripts/Survey/SurveyConfirmButton.cs)

Saves raw values, the means of two groups of sliders, and a composite `(B + (scaleMax - A)) / 2`.

| Field | Default | Meaning |
|---|---|---|
| `subscaleAName`, `subscaleBName`, `compositeName` | SubscaleA, SubscaleB, Composite | Column names |
| `itemsPerSubscale` | 7 | Sliders per group, in hierarchy order |
| `scaleMax` | 6 | Minimum plus maximum of the scale, so 6 for 1 to 5 |

Used on `Confirm` of `Rating Panel A`.

### [SurveyConfirmButtonPart3](../Assets/SocialLeadingTriad/Scripts/Survey/SurveyConfirmButtonPart3.cs)

Saves the slider values as they are. No extra fields. Used on `Confirm` of `Rating Panel B`.

## Logging

### [CsvLogWriter](../Assets/SocialLeadingTriad/Scripts/Logging/CsvLogWriter.cs)

Plain class, no component. Buffered CSV writer with one time-stamped file, a flush interval, and one log message on failure. Used by both loggers.

### [ExtensionDataLog](../Assets/SocialLeadingTriad/Scripts/Logging/ExtensionDataLog.cs)

Movement log of the three avatars, 65 columns.

| Field | Default | Meaning |
|---|---|---|
| `leader`, `follower`, `observer`, and their head and hand transforms | none | Found by tag and name |
| `leaderTag`, `followerTag`, `observerTag` | LeaderTag, FollowerTag, ObserverTag | Avatar roots |
| `headName`, `leftHandName`, `rightHandName` | Head, Left Hand, Right Hand | Tracked children |
| `modulatedHeadName`, `modulatedLeftHandName`, `modulatedRightHandName` | Head Modulated, Left Hand Modulated, Right Hand Modulated | Children of the Follower |
| `lookupIntervalSeconds` | 0.5 | Time between two lookups |
| `folderName` | System_Movement_Tracking_Data | Below `Application.persistentDataPath` |
| `filePrefix` | SystemTrackingData | Start of the file name |
| `flushIntervalSeconds` | 1 | Seconds between two flushes |

Used on `DataLoggerObject` in `Monitor`.

### [ViewAngleDataLog](../Assets/SocialLeadingTriad/Scripts/Logging/ViewAngleDataLog.cs)

Signed horizontal view angle for every ordered pair of avatars, plus the step. 9 columns.

| Field | Default | Meaning |
|---|---|---|
| `leader`, `follower`, `observer`, `leaderHead`, `followerHead`, `observerHead` | none | Found by tag and name |
| `leaderTag`, `followerTag`, `observerTag` | LeaderTag, FollowerTag, ObserverTag | Avatar roots |
| `headName` | Head | Tracked head below each root |
| `stageControllerName` | Extension VR Player Transparent Controller(Clone) | Its x position is the step, 0 while it is missing |
| `lookupIntervalSeconds` | 0.5 | Time between two lookups |
| `folderName` | System_Movement_Tracking_Data | Below `Application.persistentDataPath` |
| `filePrefix` | ViewAngleData | Start of the file name |
| `flushIntervalSeconds` | 1 | Seconds between two flushes |

Added to `DataLoggerObject` in `Monitor`.

## Demo

| Script | Purpose | Fields |
|---|---|---|
| [SimulatedRig](../Assets/SocialLeadingTriad/Demo/Scripts/SimulatedRig.cs) | Stands in for a headset and two hands. Order -100 | `head`, `leftHand`, `rightHand`; `motion` Idle (Wave, RaiseHands, Talk, Reach, Step); `speed` 1; `phase` 0; `eyeHeight` 1.6; `headOffset` (0, -0.08, -0.02); `leftWristOffset`, `rightWristOffset` identity. The builder copies the offsets from the XR rig |
| [TopologyDemoController](../Assets/SocialLeadingTriad/Demo/Scripts/TopologyDemoController.cs) | On-screen panel: topology, hand ratio, smoothing, motions. Edits a copy of the profile | `members` (label, rig, link, ghost, tag), `profile`, `topology` 0, `showPanel` on, `showGhosts` on |
| [RawPoseGhost](../Assets/SocialLeadingTriad/Demo/Scripts/RawPoseGhost.cs) | Markers at the tracked hands and lines to the displayed hands | `rawHead`, `rawLeft`, `rawRight`, `renderedHead`, `renderedLeft`, `renderedRight`, `ghostMaterial`; `visible` on |
| [OrbitCamera](../Assets/SocialLeadingTriad/Demo/Scripts/OrbitCamera.cs) | Right-drag orbit, scroll zoom | `target` (0, 1.15, 0), `distance` 3.4, `yaw` -90, `pitch` 8, `maxDistance` 3.6; the builder sets its own distance, yaw, and pitch |
| [DesktopDemoBuilder](../Assets/SocialLeadingTriad/Demo/Editor/DesktopDemoBuilder.cs) | Editor menu *Social Leading > Rebuild Desktop Demo*. Builds the scene from `Complete F` and replaces the network components | none |

## Prefabs

| Prefab (below `Assets/SocialLeadingTriad/Prefabs/`) | Content |
|---|---|
| `Network/Avatars/Resources/Complete L`, `Complete F`, `Complete O` | Networked user avatars |
| `Network/Resources/Extension VR Player Transparent Controller` | Invisible networked avatar of the monitor |
| `Network/Realtime + VR Player Complete Prefab 3` | `Realtime` and `RealtimeAvatarManager` |
| `Avatar/RPM_Avatar_Rig` | IK rig without meshes |
| `Avatar/AvatarLoader` | `UniversalAvatarLoaderNew` with both humanoid rigs |
| `Rig/XR Origin (XR Rig) 3` | XR rig with head, wrist, and finger trackers |
| `Rig/Camera Local Object` | Rendering camera that the avatar picks up |
| `Rig/ObjectFingerMover` | Finger drivers, inactive part of the controller avatar |
| `Rig/XR Interaction Manager OBE` | Interaction manager and input action manager |
| `Session/Scene Canvas Manager` | `SceneCanvasController` |
| `Session/DataLoggerObject` | `ExtensionDataLog` |
