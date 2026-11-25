# VR setup

How to build the headset clients and run them with the PC monitor.

Status of this release: the project was opened and compiled in the Unity editor, references were checked, and the desktop demo was played. The steps below describe the settings stored in the project. They were not re-run on headsets or in a networked session after the clean-up.

## What you need

- Unity 2022.3.15f1 with *Android Build Support* (including OpenJDK and Android SDK and NDK tools).
- Three Meta Quest headsets with developer mode and hand tracking enabled.
- A Windows PC for the monitor. It needs no headset.
- A Normcore account and an app key from [normcore.io](https://normcore.io).
- Internet access on all devices.

## 1. Add the Normcore app key

1. Select `Assets/Normal/Resources/NormcoreAppSettings.asset`.
2. Paste the key into *Normcore App Key*. Leave the matcher URL as it is.
3. Tell git to ignore your local change, so that the key is never committed:

   ```sh
   git update-index --skip-worktree Assets/Normal/Resources/NormcoreAppSettings.asset
   ```

A client that knows the app key and the room name can join the room and hear the users. Treat the key like a password.

## 2. Choose a room name

Open `Assets/SocialLeadingTriad/Prefabs/Network/Realtime + VR Player Complete Prefab 3.prefab` and change *Room To Join On Start* on the `Realtime` component (default `Test Room`). All four scenes use this prefab. Use a different room name for every session that runs at the same time.

## 3. Switch to Android

*File > Build Settings > Android > Switch Platform*.

These settings are already stored in the project:

| Setting | Value |
|---|---|
| XR Plug-in Management, Android and Windows | OpenXR loader, initialised on start |
| OpenXR features, Android | Meta Quest Support, Hand Tracking Subsystem, Meta Hand Tracking Aim |
| OpenXR interaction profile, Android | Oculus Touch Controller Profile |
| OpenXR features and profiles, Windows | Hand Tracking Subsystem, Meta Hand Tracking Aim, Hand Interaction, Palm Pose, Oculus Touch |
| OpenXR render mode | Single Pass Instanced / Multi-view |
| OpenXR depth submission | None |
| Graphics API | Vulkan on Android, Direct3D 11 on Windows |
| Colour space | Linear |
| Scripting backend, architecture | IL2CPP, ARM64 |
| Minimum API level | 29 |
| Target API level | Automatic (highest installed) |
| Internet access | Required |
| Active input handling | Both |
| Application id | `com.jiahaoliu.socialleadingtriads` |
| Custom main manifest, custom main Gradle template | On (`Assets/Plugins/Android/`) |

Keep *Active Input Handling* at *Both*: the monitor, the desktop demo, and the event system of the Leader scene use the old input manager, and the XR rig uses the Input System. Unity may show a warning about this on Android. Choose to continue.

## 4. Build one APK per headset

| Headset | The only scene to tick in *Scenes In Build* |
|---|---|
| Leader | `Assets/SocialLeadingTriad/Scenes/User_Leader.unity` |
| Follower | `Assets/SocialLeadingTriad/Scenes/User_Follower.unity` |
| Observer | `Assets/SocialLeadingTriad/Scenes/User_Observer.unity` |

1. Open *File > Build Settings*.
2. In *Scenes In Build* tick the scene of the role and untick all others. The list stored in the project contains the desktop demo (ticked) and the four session scenes (not ticked).
3. Build, and give the APK the name of the role.
4. Install it, for example with `adb install -r leader.apk`.

All three builds share one application id, so installing a second role on the same headset replaces the first one. Change the id in *Player Settings > Other Settings* if you want several roles on one headset.

Build all roles from the same commit. Avatars, links, and steps are stored in prefabs and must match on all clients.

## 5. Run the monitor

Open `Assets/SocialLeadingTriad/Scenes/Monitor.unity` and press Play, or build it for Windows with only this scene ticked. The scene spawns the invisible controller avatar and writes the logs. `Camera Local Object` looks at the room from above. The camera of the XR rig is enabled as well, so disable it if it covers the view. Click the Game view before you press Space.

If no headset is connected to the PC, untick *Project Settings > XR Plug-in Management > Windows tab > Initialize XR on Startup* for the monitor.

The monitor also transmits the PC microphone. If you do not want this, mute the microphone in Windows, or set `RealtimeAvatarVoice.mute` on the controller avatar from a script at run time. It is a property and not an inspector field.

## 6. Start a session

1. Start the monitor.
2. Start the three headsets. Allow the microphone, and allow hand tracking if the headset asks.
3. Recenter each headset while its user stands at their spot. The rigs use the *Device* tracking origin with an eye height of 1.6 m, so every user starts at the same height. See [Eye height](#eye-height).
4. Check that the monitor shows three avatars and the message `[ExtensionDataLog] All avatars found, recording.`
5. Press Space for step 1, and again for every further step, up to step 22.

A headset that joins late starts with the current step.

## Permissions

| Permission | Where it comes from |
|---|---|
| Microphone | Unity adds it because Normcore uses the microphone. Normcore asks at run time |
| Hand tracking (`com.oculus.permission.HAND_TRACKING`) | XR Hands adds it to the manifest when *Meta Quest Support* and *Hand Tracking Subsystem* are on. The feature is marked as not required |
| Internet | *Player Settings > Internet Access > Require* |

Files stay on the device that wrote them:

| Device | Folder |
|---|---|
| Headset | `Android/data/com.jiahaoliu.socialleadingtriads/files` |
| Windows | `%USERPROFILE%\AppData\LocalLow\Jiahao Liu\Social Leading Triads` |

The folder names follow *Company Name*, *Product Name*, and the application id in the player settings.

## Quest 3

The manifest that OpenXR 1.9.1 writes lists Quest, Quest 2, and Quest Pro as supported devices. Its list has no entry for Quest 3. If you need a native Quest 3 entry, use a newer OpenXR package, or add the device to `com.oculus.supportedDevices` in a build step. Neither was tested in this release.

## Eye height

To use real body height, select the `XR Origin` object in each headset scene and set *Tracking Origin Mode* to *Floor*. The avatar hangs from the head: `headBodyPositionOffset` on `IKTargetFollowVRRig` (0, -0.54, 0) is made for the stored eye height, so check the feet after the change.

## Performance notes

- Three mirror cameras render the room into 1600 x 1000 textures every frame. Lower the size of `HexMirror1` to `HexMirror3`, or disable `HexCam1` to `HexCam3` in `HexagonEnv`, if the frame rate drops.
- Skinned meshes update off screen so that they appear correctly in the mirrors. `updateWhenOffscreen` on the avatar loader turns this off.
- Each headset shares 52 finger-bone transforms in addition to the head and hands of its avatar.

## Troubleshooting

| Symptom | Likely cause | What to do |
|---|---|---|
| No avatars, Normcore reports a missing or invalid key | App key is empty | Step 1 |
| Clients do not see each other | Different room names, keys, or builds | Use one commit, one key, one room name |
| `Failed to instantiate RealtimeAvatar prefab` | Avatar prefab is not in a `Resources` folder, or its name differs between clients | Keep avatar prefabs in `Prefabs/Network/Avatars/Resources` |
| The Follower's hands are not moved | A third avatar registers a link while the source tag is empty, or the Leader is missing | Set *Source Tag* to `LeaderTag` on `Complete F` |
| Fingers do not move on your own avatar | Hand tracking is off, or the user holds controllers | Enable hand tracking in the headset settings and put the controllers down |
| Fingers of another avatar do not move, warning `No source hand with tag` | The `Hand Receiver` of that user is missing or inactive in this scene | Expected on the monitor. In headset scenes, restore the receiver with its original scene view id |
| Warning `Ownership request keeps failing` | The scene view of the receiver has not joined the room; the reason is at the end of the message | Check the connection, and that the receiver still has its original scene view id |
| Space does nothing | Game view has no focus, the clip of the step is still playing, or the last step was reached | Click the Game view; see the Console |
| A step shows no board | Only steps 8, 11, 13, 14, 15, and 18 have boards, or the controller avatar has another name | Check `targetPlayerName` on `Scene Canvas Manager` |
| Narration is silent | Clip slots are empty as shipped | [CUSTOMIZE.md](CUSTOMIZE.md#7-add-narration) |
| Panel does not react to the finger | The collider of the fingertip is not a trigger, or `requiredTag` does not match | Check `LeftHandIndex4` and `RightHandIndex4`, and the tag fields |
| Panel reacts to somebody else's hand | `requiredTag` is empty | [CUSTOMIZE.md](CUSTOMIZE.md#8-edit-or-add-a-touch-panel) |
| Panel does not close after Confirm | An item is unanswered, or the file could not be written | See the log: `adb logcat -s Unity` |
| Board variants do not match between users | Clocks differ | Synchronise the clocks, or assign fixed variants |
| Avatars do not blink | The included models have no blink blendshapes | Use models with `eyeBlinkLeft` and `eyeBlinkRight` |
| Pink or black avatar materials in a build | A glTF shader variant is missing from the build | Add the glTFast shader of the material to *Project Settings > Graphics > Always Included Shaders* |
| Gradle error about the template or manifest | The stored templates do not match your Android tools | Untick *Custom Main Gradle Template* or *Custom Main Manifest* and build again |
| The monitor does not show the view from above | Two cameras are enabled in the scene | Disable the `Camera` component of `Main Camera` in the XR rig |
