# Customize

Short recipes. Paths are relative to `Assets/SocialLeadingTriad/`. Avatar prefabs are in `Prefabs/Network/Avatars/Resources/`. Field lists are in [COMPONENTS.md](COMPONENTS.md).

Rebuild and reinstall all clients after a change to a prefab. Prefab values are not networked.

1. [Change the coupling](#1-change-the-coupling)
2. [Choose who moves whom on headsets](#2-choose-who-moves-whom-on-headsets)
3. [Switch a link while the session runs](#3-switch-a-link-while-the-session-runs)
4. [Turn on the position channel](#4-turn-on-the-position-channel)
5. [Swap or add an avatar](#5-swap-or-add-an-avatar)
6. [Add a step or a board](#6-add-a-step-or-a-board)
7. [Add narration](#7-add-narration)
8. [Edit or add a touch panel](#8-edit-or-add-a-touch-panel)
9. [Log extra data](#9-log-extra-data)
10. [Use another network transport](#10-use-another-network-transport)

## 1. Change the coupling

**Quick.** In `Complete F`, select `Left Hand Modulated` and `Right Hand Modulated` and set `followRatio` on `HandMixedFollowSystem` (shipped 0.3). Set `lerpTime` on the two `Partner Slow` objects (shipped 0.2 s).

**With a profile.**

1. *Assets > Create > Social Leading > Modulation Profile*.
2. Add `ModulationProfileApplier` to the root of `Complete F` and assign the profile.
3. Edit the profile. Changes apply live, also in Play mode.

The applier switches between blend and superimpose, sets both hands and the position channel, and overwrites the values on the components.

**Mirror the movement.** Tick `mirror` on both `HandMixedFollowSystem` components. Set `mirrorPartnerHand` of the left hand to `Right Hand Partner Slow` and of the right hand to `Left Hand Partner Slow`. The profile has no mirror field, so this setting stays on the components.

## 2. Choose who moves whom on headsets

As shipped, `Complete L` and `Complete F` form one link with empty tags, and `Complete O` is not registered. For another topology, every avatar that is moved needs the modulators of `Complete F`, and every avatar that moves somebody needs a `GetPartnerTransform` with the first six children in order.

Example for the Observer:

1. Duplicate `Complete F` in the same `Resources` folder and name the copy `Complete O Linked`.
2. On the copy's root set the tag to `ObserverTag` and `sourceTag` to the avatar that should move it.
3. On the hand bones `LeftHand` and `RightHand` of the rig set `sourceRootTag` to `LeftHandO` and `RightHandO`.
4. On `AvatarLoader` set `sourcePrefab`.
5. In `User_Observer` set *Local Avatar Prefab* of `RealtimeAvatarManager` to the copy.

Do the same for the Leader (`LeaderTag`, `LeftHandL`, `RightHandL`) if the Leader should be moved too. Then set the tags:

| Topology | Leader `sourceTag` | Follower `sourceTag` | Observer `sourceTag` |
|---|---|---|---|
| One link | not moved | `LeaderTag` | not moved |
| Broadcast | not moved | `LeaderTag` | `LeaderTag` |
| Chain | not moved | `LeaderTag` | `FollowerTag` |
| Ring | `ObserverTag` | `LeaderTag` | `FollowerTag` |

As soon as three avatars are registered, an empty tag no longer pairs anybody, so set `sourceTag` on `Complete F` as well. For an avatar that is not moved, keep `Complete L` or `Complete O`, or turn `linkEnabled` off.

Keep the order of the first six children. `GetPartnerTransform` reads them by index.

`ExtensionDataLog` writes modulated columns for the Follower only. See recipe 9 for the others.

## 3. Switch a link while the session runs

`linkEnabled` and `sourceTag` are plain fields that each client reads from its own copy of the avatar. A component on the avatar prefab runs on every client and can read the step, so all clients switch together:

```csharp
using UnityEngine;

/// <summary>Turns the link on from a given step.</summary>
public class LinkFromStep : MonoBehaviour
{
    public GetPartnerTransform link;
    public int firstStep = 8;
    public string stageName = "Extension VR Player Transparent Controller(Clone)";

    private Transform stage;
    private float nextSearch;

    private void Update()
    {
        if (stage == null)
        {
            link.linkEnabled = false;
            if (Time.unscaledTime < nextSearch) return;
            nextSearch = Time.unscaledTime + 0.5f;
            GameObject found = GameObject.Find(stageName);
            if (found == null) return;
            stage = found.transform;
        }
        link.linkEnabled = Mathf.RoundToInt(stage.position.x) >= firstStep;
    }
}
```

Add it to the avatar root and assign `link`. The offset disappears in one frame when a link ends; the modulators have no fade.

## 4. Turn on the position channel

On `Head Modulated` of `Complete F` raise `addRatio` of `HeadAddedFollowSystem` (shipped 0) and set `maxOffset`. Or set *Position* to Superimpose in a profile. To blend positions instead, use *Blend*, which enables `HeadMixedFollowSystem`.

The camera hangs from `Head Modulated`, so this moves the user's viewpoint without the user moving. Start with a low ratio and a limit of a few centimetres, and stop if a user feels unwell.

## 5. Swap or add an avatar

**Swap.** Select `AvatarLoader` inside `Complete L`, `Complete F`, or `Complete O` and set `sourcePrefab` to a prefab from `Avatars/ReadyPlayerMe/Ultimate/`. Names follow `<model>-<material set>`, for example `Female_7-2`.

**Add your own model.**

1. Import a rigged GLB or FBX below `Avatars/`. Bone names must match the rig: `Hips`, `Spine`, `LeftArm`, `LeftHandIndex1`, and so on. See [`RpmHandDriver`](../Assets/SocialLeadingTriad/Scripts/HandTracking/RpmHandDriver.cs) for all hand bones.
2. Make a prefab of it.
3. Put `Female` or `Male` into the prefab name, or set `rigSelection`. Set `femaleKeywords` and `maleKeywords` for other naming schemes.
4. Assign it as `sourcePrefab`.

Requirements for the face: blendshapes `mouthOpen` and `mouthSmile` for the voice, `eyeBlinkLeft` and `eyeBlinkRight` for blinking. Other names can be entered on `NormcoreMouthDriverNew` and `EyeAnimationHandlerNew`. Mesh names that differ from `Wolf3D_Head` and `Wolf3D_Teeth` go into `headMeshName` and `teethMeshName`. FBX blendshapes usually have weights from 0 to 100, so multiply `weightGain` and `maxBlinkWeight` by 100.

**New material set.** Duplicate a prefab in `Ultimate/` and assign other materials from `Avatars/ReadyPlayerMe/Final/`.

## 6. Add a step or a board

**Board for an existing step.** In each headset scene select `Scene Canvas Manager`, add an entry to `checkpoints`, set `targetPosition` to (step, 0, 0), and drag the panels into `canvasesToShow`. Panels that are listed are hidden at the start of the scene.

**More steps.** Append (23, 0, 0) and so on to `targetPositions` of

- `ExtensionEmptyMoveTrigger` on the rig root in `Monitor`, and
- `ExtensionMovementHandler` on the root of `Extension VR Player Transparent Controller`, with one more entry in `movementAudioClips`.

Keep both position lists equal.

**Own actions per step.** Read the x position of the controller avatar as in recipe 3. Positions can be any points that are further apart than twice `positionTolerance` (0.05 m).

**Text.** Edit the prefabs in `UI/Boards/`. All texts are placeholders. `Task 2 Board` and `Task 3 Board` choose a variant from the local clock. For a fixed variant, disable `CanvasTimeReveal` or `CanvasTimeRevealTask3` in the scene and activate the variant, as the Observer scene does for `Task 3 Board`.

## 7. Add narration

1. Import one clip per step.
2. On the root of `Extension VR Player Transparent Controller` put the clips into `movementAudioClips` in step order. Leave an entry empty for a silent step.

Clips play through the object named `Audio Source` in each scene. Space is blocked on the monitor until the clip of the step has ended.

## 8. Edit or add a touch panel

**Change items.** Edit the texts in `Rating Panel A` or `Rating Panel B`. CSV columns are named after the slider objects, so rename the sliders to get readable columns.

**Change the scale.** Duplicate or delete `Fill` objects of a slider and put the value into the name, for example `Fill 6`. Adjust the range of the slider. On `SurveyConfirmButton` set `itemsPerSubscale` and `scaleMax` (minimum plus maximum).

**Own scoring.** Subclass [`SurveyPanelSubmit`](../Assets/SocialLeadingTriad/Scripts/Survey/SurveyPanelSubmit.cs):

```csharp
using System.Collections.Generic;
using System.Globalization;
using UnityEngine.UI;

/// <summary>Saves the sum of all sliders.</summary>
public class SumConfirmButton : SurveyPanelSubmit
{
    protected override void AddColumns(Slider[] sliders, List<string> header, List<string> values)
    {
        float sum = 0f;
        foreach (Slider slider in sliders) sum += slider.value;
        header.Add("Sum");
        values.Add(sum.ToString(CultureInfo.InvariantCulture));
    }
}
```

Put it on the `Confirm` object. The object must be a direct child of the panel and needs a trigger collider and a rigidbody like the existing one.

**Accept only the local user's finger.** The panels accept any trigger collider, because `requiredTag` is empty in the prefabs. Tag the fingertips `LeftHandIndex4` and `RightHandIndex4` in the avatar prefab (`Complete L` already uses `LeftIndexL` and `RightIndexL`; tags for the other roles exist) and set `requiredTag` on the options and the confirm button of that scene. A panel takes one tag, so give both fingertips the same tag if both hands should work.

## 9. Log extra data

[`CsvLogWriter`](../Assets/SocialLeadingTriad/Scripts/Logging/CsvLogWriter.cs) opens a time-stamped file, buffers rows, and flushes at an interval:

```csharp
using System.Globalization;
using System.Text;
using UnityEngine;

/// <summary>Logs the displayed left hand of one avatar.</summary>
public class HandLog : MonoBehaviour
{
    public string avatarTag = "ObserverTag";
    public string childName = "Left Hand Modulated";

    private readonly StringBuilder row = new StringBuilder(64);
    private CsvLogWriter log;
    private Transform target;
    private float nextSearch;

    private void Start() => log = new CsvLogWriter("Custom_Logs", "HandLog", "Time,X,Y,Z", 1f);

    private void FixedUpdate()
    {
        if (target == null && !Find()) return;
        Vector3 p = target.position;
        row.Clear();
        row.Append(Time.time.ToString("F2", CultureInfo.InvariantCulture));
        row.Append(',').Append(p.x.ToString("F4", CultureInfo.InvariantCulture));
        row.Append(',').Append(p.y.ToString("F4", CultureInfo.InvariantCulture));
        row.Append(',').Append(p.z.ToString("F4", CultureInfo.InvariantCulture));
        log.WriteRow(row);
    }

    private bool Find()
    {
        if (Time.unscaledTime < nextSearch) return false;
        nextSearch = Time.unscaledTime + 0.5f;
        GameObject avatar = GameObject.FindWithTag(avatarTag);
        target = avatar != null ? avatar.transform.Find(childName) : null;
        return target != null;
    }

    private void OnDestroy() => log?.Dispose();
}
```

Put it on `DataLoggerObject` in `Monitor`. The fixed timestep (*Project Settings > Time*, 0.02 s) sets the rate of all loggers.

Logs on the monitor show what the monitor received and computed. To record what a user saw, run the logger in that user's scene.

## 10. Use another network transport

The scripts in `Scripts/Modulation/` do not reference Normcore. They need a transport that

1. spawns one avatar per user on every client, with the prefab's tag and hierarchy,
2. writes the local poses of children 0, 1, and 2 on every client before execution order -60, and
3. moves the avatar root to the user's rig root.

Replace these Normcore parts:

| Part | Task |
|---|---|
| `RealtimeAvatarManager`, `RealtimeAvatar`, `RealtimeView`, `RealtimeTransform` in the prefabs and scenes | Spawning and pose sync |
| [`SetCameraParent`](../Assets/SocialLeadingTriad/Scripts/Avatar/SetCameraParent.cs) | Asks whether the avatar is local |
| [`TakeOwnershipOnStart`](../Assets/SocialLeadingTriad/Scripts/HandTracking/TakeOwnershipOnStart.cs) and the `Hand Receiver` objects | Finger sync |
| [`NormcoreMouthDriverNew`](../Assets/SocialLeadingTriad/Scripts/Avatar/NormcoreMouthDriverNew.cs) | Voice level |
| Controller avatar root position | Session step. A networked integer is the better choice in a new transport; `SceneCanvasController` and `ExtensionMovementHandler` then compare the integer |

[`DesktopDemoBuilder`](../Assets/SocialLeadingTriad/Demo/Editor/DesktopDemoBuilder.cs) shows which components have to go: it strips them from `Complete F` and replaces the tracked input with `SimulatedRig`.
