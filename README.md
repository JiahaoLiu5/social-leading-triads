# Social Leading Triads

A Unity platform for three-person social VR with programmable movement links: choose who moves whom, with hand tracking, personalised avatars, in-VR panels, and an operator client for guided sessions.

![Unity 2022.3.15f1](docs/media/badge-unity.svg)
![Platform: Meta Quest and Windows Editor](docs/media/badge-platform.svg)
![Code licence: MIT](docs/media/badge-licence.svg)

![Desktop demo: three avatars in a mirrored room, with the movement link switching between topologies](docs/media/demo.gif)

*Desktop demo (`DesktopDemo.unity`) with three simulated users in the hexagonal room. The orange markers show where the tracked hands of a linked avatar are; the avatar's hands show the linked result.*

[All-in-One](docs/ALL_IN_ONE.md) | [Architecture](docs/ARCHITECTURE.md) | [Components](docs/COMPONENTS.md) | [VR setup](docs/VR_SETUP.md) | [Customize](docs/CUSTOMIZE.md) | [Third-party notices](THIRD_PARTY_NOTICES.md) | [Changelog](CHANGELOG.md)

## What it does

- **Programmable movement links.** Part of one person's movement appears on another person's avatar, live. Who moves whom is a small graph over the three people: one link, a broadcast, a chain, a ring, or no link at all.
- **Head-relative hand blending.** Hands are compared relative to each head and turned around the vertical axis, so "forward" for one person becomes "forward" for the other. The share can differ per axis, the movement can be mirrored, and a separate channel can carry body position.
- **Full-body avatars with tracked fingers.** 42 avatars load onto one IK rig at run time. Tracked finger joints and the voice travel over the network, and the mouth opens with the voice.
- **Networked, computed locally.** Normcore carries raw poses, fingers, voice, and a small shared state. Every client computes the links itself from the raw poses it receives.
- **Guided sessions as data.** Narration, boards, shared activities, touch questionnaires, and timers are steps in one asset. They advance automatically or by an operator, and people who join late land in the right place.
- **One app for every role.** In the All-in-One scene everybody starts the same build and chooses everything inside VR.

## All-in-One

`Assets/For Demo/Scenes/AllInOne.unity` brings the platform together. Every person, whatever their role, starts the same app and makes all choices on panels inside VR, or with the mouse on a desktop. Solo mode needs no network and no account: two simulated partners take the other seats.

| You choose | Options, default in bold |
| --- | --- |
| Avatar | One of 42, **Avatar 20**. Everybody in the room sees the same choice, late joiners included |
| Role | Leader, Follower, Observer, **a free seat at random**, or operator (no body, steers a session) |
| Experience | **Free play**, or a full session: a guided session with narration, boards, shared activities, touch questionnaires, and timers |
| Steps of a session | **Automatic**, or an operator who joins the room |
| Pace | **Full timing** (about 37 minutes at most), or a quick preview (about 8 minutes) |
| Room | Online room 1 to 9 for up to three people plus operators, empty seats filled by simulated partners on request; or solo with two simulated partners |
| Movement link, in free play | Topology **one link**, broadcast, chain, ring, off; hands off, **blend**, superimpose; share **0.30**; smoothing **0.20 s**; share per axis; **both hands** or one; mirroring **off** or on; position channel **off**, superimpose, blend. Changes apply live for everybody in the room |

| Choose an avatar | Join a room, solo, or as operator |
| --- | --- |
| ![Start panel with avatar cards and a figure that wears the choice](docs/media/all-in-one-avatar.jpg) | ![Join page with online rooms, solo mode, and the operator](docs/media/all-in-one-join.jpg) |

![Free play seen by the Follower, with the movement link panel](docs/media/all-in-one-link.jpg)

*Free play in solo mode, seen by the Follower, who appears in the mirror. The simulated Leader on the right raises both hands; with one link at 0.30, the Follower's idle hands rise part of the way. Picture of an automated test on a desktop.*

**How avatars stay in sync.** Avatar, role, and ready state are properties of each person's networked player. The client that creates the player writes the chosen avatar id into it before it is sent, so the other clients receive the choice together with the new player. Every client, the owner included, dresses each body only from this shared value, never from a local setting, so what you see of yourself in a mirror is what the others see. Somebody who joins later receives the current values with the room. A new choice in the room panel changes the value, and every client dresses that body again. Nobody has to set avatars in the Unity Editor or make a build per person.

Flow, panels, rights, session data, builds, and tests: [docs/ALL_IN_ONE.md](docs/ALL_IN_ONE.md).

## Quick start

Social Leading Triads is made for headsets: three people each wear a Meta Quest, use their tracked hands, and meet in one room. Play it from the Unity Editor over Link, or build the All-in-One app onto the headsets. A desktop mode without a headset is optional, for a first look and for development.

### 1. Get the project

1. Install **Unity 2022.3.15f1** (Unity Hub > Installs > Install Editor > Archive). For builds onto a headset, add **Android Build Support** with OpenJDK and the Android SDK and NDK tools.
2. `git clone https://github.com/JiahaoLiu5/social-leading-triads.git` (about 190 MB of files).
3. In Unity Hub choose **Add project from disk**, select the folder, and open it. Unity downloads the packages on the first open, so stay online. If a Normcore window appears, close it.

### 2. Add a Normcore key for rooms with other people

Online rooms run through [Normcore](https://normcore.io). Solo mode, with two simulated partners, needs no key and no network; then you can skip this step.

1. Create an app at [normcore.io](https://normcore.io) and copy its key.
2. Select `Assets/Normal/Resources/NormcoreAppSettings.asset` and paste the key into *App Key* (the Inspector hides it until you click the eye button). Keep it out of git:

   ```sh
   git update-index --skip-worktree Assets/Normal/Resources/NormcoreAppSettings.asset
   ```

Every build made afterwards contains the key. **Never publish such a build.**

### 3. Play over Link

One headset on a PC, without a build.

1. Install the Meta Horizon Link app (formerly Meta Quest Link) on the PC, connect the headset with a Link cable or Air Link, and in the app's settings, under *OpenXR Runtime*, set Meta Horizon Link as active.
2. Open `Assets/For Demo/Scenes/AllInOne.unity`.
3. With Link running and the headset on, press **Play**. If the headset does not show the scene within 8 s, the scene continues on the desktop until you stop it; then press **Play** again. If the headset stays dark, open *Project Settings > XR Plug-in Management* once and press **Play** again.

### 4. Or build it onto the headsets

A standalone app, one on the headset of each person in the room.

1. Turn on developer mode and hand tracking on each headset. Connect it to the PC with USB and allow USB debugging inside the headset.
2. **File > Build Settings > Android > Switch Platform**. OpenXR with Meta Quest Support and hand tracking is already set up.
3. Run **Social Leading > All-in-One > Build Android APK**, then install the same build on each headset:

   ```sh
   adb install -r Builds/Android/TriadAllInOne.apk
   ```

   Run it in the project folder, with one headset connected at a time. `adb` comes with Unity's Android module: *Edit > Preferences > External Tools* shows the Android SDK folder, and `adb` is in its `platform-tools` subfolder.
4. In the headset, open the library, choose *Unknown sources*, and start **Triads All-in-One**. Allow the microphone and hand tracking if the headset asks.

### 5. In the headset

1. Point at a panel and press the trigger or pinch, or touch it with the index finger of a tracked hand. Choose an avatar, a role, and free play or a full session.
2. Alone: press **Start solo**. Two simulated partners take the other seats.
3. Together: everybody picks the same room number. An operator can join from the same app and step a session for the room.
4. In the room, the **Menu** button on the bar, the menu or **Y** button of the left controller, or the menu gesture of the left hand (palm toward your face, then pinch) opens the menu. In free play the menu also holds the movement link.

Settings, permissions, Quest 3, and troubleshooting: [docs/VR_SETUP.md](docs/VR_SETUP.md).

### Optional: on a desktop, without a headset

For a first look, or to work on the project without a headset. No headset, network, or account is needed.

1. Open `Assets/For Demo/Scenes/AllInOne.unity` and press **Play** with no headset connected. The Console may show OpenXR messages; after a few seconds the scene continues on the desktop.
2. Go through the start panel with the mouse: on the page **Role** choose Follower, on the last page press **Start solo**.
3. Press **Tab** for the menu and set the simulated Leader to **Raise**. Press **V** to see yourself from behind: your idle hands rise part of the way with the Leader's. **F1** to **F5** switch the topology and **L** opens the link panel; the key list on the screen shows the rest (**H** hides it).

`Assets/For Demo/Scenes/DesktopDemo.unity` is a smaller demo of the links alone: three simulated users and a topology panel (keys 1 to 5). **Social Leading > All-in-One > Build Windows Player** makes a Windows program of the All-in-One scene, for a headset over Link or for mouse and keyboard.

## How it works

All vectors are local to each avatar's own root, which stands at its seat. `a` is the linked avatar, `s` its source, `*` the displayed pose, `r` the share, and `Yaw` the turn around the vertical axis from the source's heading to the linked avatar's heading.

```text
own     = hand_a - head_a
partner = Yaw * (LowPass(hand_s) - head_s)              optionally mirrored left to right first

hands, blend           hand* = head* + Lerp(own, partner, r * axisRatio)          per axis
hands, superimpose     hand* = head* + own + sum over frames of r * Yaw * change of (hand_s - head_s)
position, superimpose  head*.xz = head_a.xz + r * (head_s(t) - head_s(t0)).xz       t0: start of the link
position, blend        head*.xz = Lerp(head_a.xz, head_s.xz, r)

LowPass: x += (target - x) * (1 - exp(-dt / tau))
```

Defaults: `r` 0.3, `axisRatio` (1, 1, 1), `tau` 0.2 s, position channel off. Rotations and head height always stay the user's own. A link reads the source's raw tracked pose and never its displayed pose, so chains and rings cannot feed back into themselves.

| Topology | Leader moved by | Follower moved by | Observer moved by |
| --- | --- | --- | --- |
| One link | nobody | Leader | nobody |
| Broadcast | nobody | Leader | Leader |
| Chain | nobody | Leader | Follower |
| Ring | Observer | Leader | Follower |

Only raw poses, finger joints, voice, and a few values travel over the network: avatar, role, and ready state of each person, and the shared session with its link settings. Every client computes the links locally. In the All-in-One scene a share moves to a new value over 0.7 s, and a change of wiring (another source, mode, hand, or mirroring) first ramps the share down to 0, so hands do not jump. Update order, networking, and the maths per component: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Scenes

### For Demo

All in `Assets/For Demo/Scenes`.

| Scene | What it shows |
| --- | --- |
| `AllInOne` | Everything above in one app for all roles, with panels inside VR, solo mode, and an operator client |
| `User_Leader`, `User_Follower`, `User_Observer` | One headset scene per role. They join the room `Test Room` at start; links and avatars are set in the prefabs |
| `Monitor` | PC client of the three role scenes: Space steps through 22 positions; writes a movement and a view-angle log |
| `DesktopDemo` | Three simulated users and a topology panel, without network or headset |

### For Study

Systems like this one are built to serve research. The original scenes of research made with it are kept for the record in `Assets/For Study`, unchanged.

## Build on it

Links, avatars, panels, and steps are separate parts, so the project can serve as a base for other group VR work.

- **Movement topologies.** Any pattern over the three seats works in which each person is moved by at most one other. The table lives in one method, and the link can change while people move.
- **Roles in a group.** Give a moderator, teacher, or performer a link to some members and not to others, inside one conversation.
- **Adaptive links.** Set the link from your own script, for example from who is speaking or who looks at whom. The ramps keep every change smooth.
- **Your own group activity.** Replace narration, boards, questionnaires, and timing in the session asset. Networking, hand tracking, avatars, operator view, and logging stay.

## Make it yours

Recipes are in [docs/CUSTOMIZE.md](docs/CUSTOMIZE.md) and [docs/ALL_IN_ONE.md](docs/ALL_IN_ONE.md). `AllInOne` is the folder `Assets/For Demo/AllInOne`.

| To change | Where | Options and defaults |
| --- | --- | --- |
| Who moves whom | `LinkSettings.SourceOf` in `AllInOne/Scripts/Links`; role scenes: `GetPartnerTransform` > *Source Tag* | The table above |
| Link of a full session | `LinkSettings.Study` | One link, hands blend 0.3, smoothing 0.2 s, position off |
| Ramps and limits | `LinkApplier` | Ramp 0.7 s, hand offset 0.5 m, head offset 0.6 m |
| Hand and position coupling, role scenes | [`ModulationProfile`](Assets/For%20Demo/Scripts/Modulation/ModulationProfile.cs) asset and `ModulationProfileApplier` | Hands off, **blend**, superimpose; position **off**, superimpose, blend |
| Avatars | `AllInOne/Content/Thumbnails`, then **Social Leading > All-in-One > 1 Rebuild Content** | 42 Ready Player Me avatars; the catalog index is the network id |
| Steps, narration, timing | `AllInOne/Content/StudyScript.asset`, built from `AllInOne/Editor/StudyScriptText.cs` | 22 steps; full timing or quick preview |
| Boards and questionnaires | `AllInOne/Prefabs/Boards`, `BoardSet` on the object `Boards` | Seven boards, placed in each seat's frame |
| Simulated partners | `PartnerMotion`, `PartnerManager` | Movement per role, step, and time; three default avatars |
| Rooms | `RoomConnection` | Rooms 1 to 9, timeout 15 s |
| Mirrors | `MirrorWalls` | All, own wall, off; in a Quest build one mirror per frame |
| Steps of the role scenes | `ExtensionMovementHandler`, `SceneCanvasController` | 22 positions; clip slots empty; boards at steps 8, 11, 13, 14, 15, 18 |
| Log rate | *Project Settings > Time > Fixed Timestep* | 0.02 s (50 Hz) |

## Project layout

```text
Assets/For Demo/
  Scenes/                    AllInOne, DesktopDemo, User_Leader, User_Follower, User_Observer, Monitor
  AllInOne/                  integrated demo: scripts, content, prefabs, scene builder, builds, tests
  DemoKit/                   panels, pointers, captions, and a desktop body, made in code
  DesktopDemo/               scripts, profile, and builder of the desktop demo
  Scripts/                   Avatar, HandTracking, Logging, Modulation, Session, Survey
  Prefabs/                   avatar rig, networked avatars, monitor avatar, XR rig, session objects
  Avatars/ReadyPlayerMe/     39 of the 42 avatar prefabs
  UI/Boards/                 neutral boards and rating panels of the role scenes
Assets/For Study/            original research scenes, kept for the record
Assets/Shared/               avatar models, materials, and rigs; hexagonal room and mirrors; rig prefabs; sprites
Assets/ThirdParty/           TextMesh Pro essentials, XRI starter assets
Assets/Normal/               Normcore settings (the app key is empty)
Assets/XR/, XRI/, Plugins/   OpenXR, XRI, and Android settings
docs/                        all-in-one, architecture, components, VR setup, recipes
```

## Requirements

| Item | Version |
| --- | --- |
| Unity | 2022.3.15f1, built-in render pipeline, Android Build Support for Quest builds |
| Normcore (`com.normalvr.normcore`) | 2.12.0, from the Normal scoped registry in `Packages/manifest.json` |
| XR Interaction Toolkit / XR Hands / OpenXR Plugin / XR Plug-in Management | 2.5.4 / 1.3.0 / 1.9.1 / 4.5.0 |
| Animation Rigging / Unity glTFast / Input System | 1.2.1 / 6.0.1 / 1.7.0 |
| TextMesh Pro / Unity UI / Profiling Core / Test Framework / Visual Studio Editor | 3.0.6 / 1.0.0 / 1.0.3 / 1.1.33 / 2.0.22 |
| Headset | Meta Quest with hand tracking enabled in the system settings; the code also reads Touch controllers |
| Service | A Normcore account and app key, for online rooms only |

## Privacy

Solo mode sends nothing. In an online room, Normcore's servers carry head and hand poses, finger joints, avatar number, role, ready state, device type, and the voice of everybody whose microphone is open. Read Normcore's terms and tell everybody who joins. Questionnaire answers are written as CSV files on the device that answered and are never sent; the menu shows the folder and deletes them. An operator can record everybody's movement to the operator's own device; this is off by default, and everybody in the room is told while it runs. The role scenes write movement and view-angle logs on the monitor PC and panel answers on the headsets. Treat all these files as personal data.

## Known limits

- **Testing.** All checks were made on one Windows PC. The automated test of the All-in-One scene (more than 950 checks, offline, with simulated partners) passes in the Unity Editor. Networked runs used two to four Windows players at a time on the same PC, in rooms of the real Normcore service: shared steps and start times, late joiners, taken seats, avatar changes, a lost and restored connection, and an operator. The Windows player was built and started; the APK (136 MB) was built but not installed. **Nothing of the All-in-One was run on a headset for this release**: tracking, hand tracking, pinch and poke, the menu gesture, readability, comfort, frame rate, and memory on a Quest are unverified. **Voice between people was not heard**: the tests kept the microphones closed.
- The role scenes and `Monitor` were not run again on headsets or in a networked session after the folders were moved. `DesktopDemo` was played.
- Taking a seat puts the user's eyes at 1.6 m, the height the avatars are made for.
- The position channel moves the viewpoint of the person who is moved. Start with a low share.
- Simulated partners move but do not talk. The gestures chosen for them in free play apply only on the client where they were chosen.
- Every build contains all `Resources` folders: the 42 avatars (loaded only when worn) and the prefabs of the original scenes in `Assets/For Study/Resources`, which bring in about 54 MB.
- The mirrors are fixed cameras. In a Quest build they take turns to save time.
- In the role scenes, links and avatars are stored in prefabs and are not networked, only the Follower prefab carries the modulators, and rendered arms are one frame behind.
- The included avatar models have no blink blendshapes.
- OpenXR 1.9.1 does not list Quest 3 as a target device. See [docs/VR_SETUP.md](docs/VR_SETUP.md#quest-3).

## Credits

System design and lead development: Jiahao Liu. Code contributions: Zewuzi Meng (session controller, hexagon room), Stella Dong (hand-skeleton driver), and other members of the Virtual Embodiment Lab, Cornell University, directed by Andrea Stevenson Won. More projects: <https://jiahaoliu5.github.io/projects/>.

## Licence and third-party assets

The source code in this repository is under the [MIT licence](LICENSE). The licence does not cover assets: avatars, room model parts, narration, fonts, Unity samples, and packages keep their own terms. The Ready Player Me avatars are for non-commercial use only. Read [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) before you redistribute anything.

## Cite

Use the **Cite this repository** button on GitHub ([CITATION.cff](CITATION.cff)), or:

```bibtex
@software{liu_social_leading_triads_2026,
  author = {Liu, Jiahao},
  title = {Social Leading Triads},
  version = {1.1.0},
  year = {2026},
  url = {https://github.com/JiahaoLiu5/social-leading-triads}
}
```
