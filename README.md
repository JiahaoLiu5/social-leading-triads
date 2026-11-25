# Social Leading Triads

A Unity platform for three-person social VR with programmable movement links: choose who moves whom, with hand tracking, personalised avatars, in-VR touch panels, and a PC monitor for the session operator.

![Unity 2022.3.15f1](docs/media/badge-unity.svg)
![Platform: Meta Quest and Windows Editor](docs/media/badge-platform.svg)
![Code licence: MIT](docs/media/badge-licence.svg)

![Desktop demo: three avatars in a mirrored room, with the movement link switching between topologies](docs/media/demo.gif)

*Desktop demo. Three simulated users in the hexagonal room. The orange markers show where the tracked hands of a linked avatar are; the avatar's hands show the linked result.*

## What it does

- **Programmable movement links.** Each avatar can be moved in part by another one. One field per avatar, `sourceTag`, says by whom, so the three avatars can form one link, a broadcast, a chain, or a ring.
- **Head-relative hand blending.** Hands are compared relative to each head and rotated around the vertical axis, so "forward" for one user becomes "forward" for another. A low-pass filter smooths the incoming movement. A separate position channel exists and is off by default.
- **Full-body avatars with tracked fingers.** 42 avatar prefabs (14 models, 3 material variants each) load onto one IK rig at run time. Camera-based hand tracking drives finger bones that are shared over the network, and the mouth opens with the voice.
- **A room and a session shell.** A hexagonal room with three mirrored walls. A PC monitor steps through a 22-step sequence with the Space key; boards, touch panels, and narration clips can belong to any step.
- **Data out of the box.** Touch Likert panels with CSV export, a 50 Hz movement log, a view-angle log, and voice through Normcore.

More projects by the author: [jiahaoliu5.github.io/projects](https://jiahaoliu5.github.io/projects/).

## Try it in five minutes

No headset, account, or app key is needed. The first import runs unattended and can take longer than the rest.

1. Install **Unity 2022.3.15f1** (Unity Hub > Installs > Install Editor > Archive).
2. Clone the repository:

   ```sh
   git clone https://github.com/JiahaoLiu5/social-leading-triads.git
   ```

3. In Unity Hub choose *Add project from disk*, select the folder, and open it. Unity downloads the packages on the first open, so stay online. If a Normcore window appears, close it.
4. Open `Assets/SocialLeadingTriad/Demo/DesktopDemo.unity`.
5. Press **Play**.

You should see avatars A, B, and C facing each other. A raises one hand after the other. B stands idle, yet B's hands rise about 30 percent of the way with a short delay. C stays idle.

Then try this in the panel on the left:

| Do this | You should see |
|---|---|
| Key **2**, *Broadcast* | A moves both B and C |
| Key **3**, *Chain*, and set *B motion* to Wave | B follows A, and C follows B's own waving, not the mix shown on B |
| Key **4**, *Ring* | Every avatar is moved by one other avatar |
| *Hand ratio* to 1.00 | The hands of a linked avatar copy the positions of its source's hands completely |
| Key **5**, *Off* | All hands return to their own movement |

Right-drag orbits, scroll zooms, Tab hides the panel. The panel edits a copy of the profile, so play-mode changes are not saved. The menu *Social Leading > Rebuild Desktop Demo* regenerates the scene.

## Run it in VR

You need three headsets, a Windows PC for the monitor, and a Normcore account with an app key.

1. Create an app at [normcore.io](https://normcore.io), copy its key, and paste it into `Assets/Normal/Resources/NormcoreAppSettings.asset`. Keep the key out of git:

   ```sh
   git update-index --skip-worktree Assets/Normal/Resources/NormcoreAppSettings.asset
   ```

2. Switch the platform to Android and build one APK per headset, each with only its own scene ticked in *Scenes In Build*: `User_Leader`, `User_Follower`, or `User_Observer` from `Assets/SocialLeadingTriad/Scenes/`.
3. Open `Assets/SocialLeadingTriad/Scenes/Monitor.unity` in the editor and press Play.
4. Start the headsets and allow the microphone and hand tracking. The three users start 2 m from the room centre and face it.
5. Click the Game view on the PC and press **Space** to go to the next step.

As shipped, the Leader's hands move the Follower's hands with ratio 0.3 and the Observer is not linked. Build settings, permissions, and troubleshooting: [docs/VR_SETUP.md](docs/VR_SETUP.md).

## How it works

```mermaid
flowchart LR
  XR["Each headset<br/>XR rig, hand tracking, microphone"] --> NET(("Normcore room<br/>raw poses, fingers, voice"))
  MON["PC monitor<br/>Space = next step"] --> NET
  subgraph CL["On every client, for each linked avatar"]
    GP["GetPartnerTransform<br/>copies the source's raw pose"] --> SL["SlowFollowSystem<br/>low-pass on partner hands"]
    GP --> HD["HeadAddedFollowSystem<br/>optional position offset"]
    SL --> HM["HandMixedFollowSystem<br/>aligns heading, blends"]
    HD --> HM
    HM --> IK["IK rig and avatar meshes"]
  end
  NET --> GP
  NET --> IK
  NET --> UI["SceneCanvasController<br/>boards and panels per step"]
  NET --> LOG["CSV loggers on the monitor"]
```

All vectors are local to each avatar's own root. `a` is the linked avatar, `s` its source, `*` the displayed pose.

```text
own     = hand_a - head_a
partner = Yaw(heading_s -> heading_a) * (LowPass(hand_s) - head_s)
hand*   = head* + Lerp(own, partner, ratio * axisRatio)        per axis
head*   = head_a                                               position channel off

LowPass: x += (target - x) * (1 - exp(-dt / tau))
```

Defaults: `ratio` 0.3, `axisRatio` (1, 1, 1), `tau` 0.2 s. Rotations and head height always stay the user's own. Only raw poses travel over the network; every client computes the links locally. A link reads the source's tracked pose and never its displayed pose, so chains and rings cannot feed back into themselves. More: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Build on it

Links, avatars, panels, and steps are separate parts, so the project can serve as a base for other group VR work.

- **Movement topologies.** Any directed graph over the avatars works: one field per avatar. Switch it while the scene runs.
- **Roles in a group.** Give a moderator, teacher, or performer a link to some members and not to others, inside one conversation.
- **Adaptive links.** Set `sourceTag`, `linkEnabled`, or a `ModulationProfile` from your own script, for example from who is speaking or who looks at whom.
- **Your own group activity.** Replace boards, panels, narration, and steps. Networking, hand tracking, avatars, operator view, and logging stay.

## Make it yours

| Change | Where | Options and defaults |
|---|---|---|
| Who moves whom | [`GetPartnerTransform`](Assets/SocialLeadingTriad/Scripts/Modulation/GetPartnerTransform.cs) > *Source Tag* | **Empty** = pair the only two registered avatars; `LeaderTag`, `FollowerTag`, `ObserverTag` = follow that avatar |
| Link on or off | `GetPartnerTransform` > *Link Enabled* | **On** |
| Hand coupling | [`ModulationProfile`](Assets/SocialLeadingTriad/Scripts/Modulation/ModulationProfile.cs) asset, *Hands* | Off, **Blend**, Superimpose; ratio 0 to 1 (**0.3**); ratio per axis (**1, 1, 1**); each hand on or off (**on**) |
| Position coupling | `ModulationProfile`, *Position* | **Off**, Superimpose, Blend; ratio (**0.3**); offset limit in metres (**0** = none) |
| Smoothing | `ModulationProfile`, *Partner Smoothing* | Time constant in seconds (**0.2**) |
| Apply a profile | [`ModulationProfileApplier`](Assets/SocialLeadingTriad/Scripts/Modulation/ModulationProfileApplier.cs) on the avatar root | Present in the desktop demo; add it to the headset prefabs. Without it, edit the modulators directly |
| Mirror the movement | [`HandMixedFollowSystem`](Assets/SocialLeadingTriad/Scripts/Modulation/HandMixedFollowSystem.cs) > *Mirror* | **Off** |
| Avatar of a user | `AvatarLoader` inside `Complete L`, `Complete F`, `Complete O` > *Source Prefab* | Any of the 42 prefabs, or your own |
| Steps and narration | [`ExtensionMovementHandler`](Assets/SocialLeadingTriad/Scripts/Session/ExtensionMovementHandler.cs) on the controller avatar | 22 positions; all clip slots **empty** |
| Boards and panels per step | [`SceneCanvasController`](Assets/SocialLeadingTriad/Scripts/Session/SceneCanvasController.cs) in each headset scene | Steps **8, 11, 13, 14, 15, 18** |
| Texts | Prefabs in `Assets/SocialLeadingTriad/UI/Boards/` | Neutral templates to replace |
| Log rate | *Project Settings > Time > Fixed Timestep* | **0.02 s** (50 Hz) |

Recipes: [docs/CUSTOMIZE.md](docs/CUSTOMIZE.md). Every script and field: [docs/COMPONENTS.md](docs/COMPONENTS.md).

## Project layout

```text
Assets/
  SocialLeadingTriad/
    Avatars/ReadyPlayerMe/   14 GLB models, recoloured materials, 42 prefabs (Ultimate/)
    Avatars/Rigs/            humanoid rigs for the IK avatar
    Demo/                    DesktopDemo scene, profile, scripts, scene builder
    Environment/             hexagonal room, mirrors, lamp, textures
    Prefabs/                 Avatar, Network, Rig, Session
    Scenes/                  User_Leader, User_Follower,
                             User_Observer, Monitor
    Scripts/                 Avatar, HandTracking, Logging, Modulation, Session, Survey
    UI/                      boards, touch panels, sprite
  Normal/                    Normcore settings (the app key is empty)
  ThirdParty/                TextMesh Pro essentials, XRI starter assets
  XR/, XRI/, Plugins/        OpenXR, XRI, and Android settings
docs/                        architecture, components, VR setup, recipes
```

## Requirements

| Item | Version |
|---|---|
| Unity | 2022.3.15f1, built-in render pipeline, Android Build Support for Quest builds |
| Normcore (`com.normalvr.normcore`) | 2.12.0, from the Normal scoped registry in `Packages/manifest.json` |
| XR Interaction Toolkit | 2.5.4 |
| XR Hands | 1.3.0 |
| OpenXR Plugin | 1.9.1 |
| XR Plug-in Management | 4.5.0 |
| Animation Rigging | 1.2.1 |
| Unity glTFast | 6.0.1 |
| Input System | 1.7.0 |
| TextMesh Pro, Unity UI | 3.0.6, 1.0.0 |
| Profiling Core API, Test Framework, Visual Studio Editor | 1.0.3, 1.1.33, 2.0.22 |
| Headset | Quest with hand tracking enabled in the system settings |

## Known limits

- For this release the project was opened and compiled in the Unity editor, scene and prefab references were checked, and the desktop demo was played. The VR scenes were not re-run on headsets or in a networked session after the clean-up.
- On headsets only the Follower prefab (`Complete F`) carries the modulators. Broadcast, chain, and ring need one extra prefab step, described in [docs/CUSTOMIZE.md](docs/CUSTOMIZE.md#2-choose-who-moves-whom-on-headsets).
- Link settings and avatar choices are stored in the prefabs. They are not networked, so all clients need the same build.
- The blink script needs `eyeBlinkLeft` and `eyeBlinkRight` blendshapes. The included models only have `mouthOpen` and `mouthSmile`, so they do not blink.
- The mirrors are three fixed cameras. Their image does not change with the viewer's position.
- The monitor signals a step through the x position of its avatar, not through a networked value.
- Rendered arms are one frame behind, because the IK targets move after the rig is evaluated.
- OpenXR 1.9.1 does not list Quest 3 as a target device. See [docs/VR_SETUP.md](docs/VR_SETUP.md#quest-3).

## Credits

System design and lead development: Jiahao Liu. Code contributions: Zewuzi Meng (session controller, hexagon room), Stella Dong (hand-skeleton driver), and other members of the Virtual Embodiment Lab, Cornell University, directed by Andrea Stevenson Won.

## Licence and third-party assets

The source code in this repository is under the [MIT licence](LICENSE). The licence does not cover assets: avatars, room model parts, fonts, Unity samples, and packages keep their own terms. The Ready Player Me avatars are for non-commercial use only. Read [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) before you redistribute anything.

## Cite

Use [CITATION.cff](CITATION.cff), or *Cite this repository* on GitHub:

> Liu, J. (2026). *Social Leading Triads* (version 1.0.0) [Computer software]. https://github.com/JiahaoLiu5/social-leading-triads
