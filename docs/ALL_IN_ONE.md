# All-in-One

`Assets/For Demo/Scenes/AllInOne.unity` is the integrated demo: one app for every person in the room, whatever their role. Avatar, role, experience, room, and the movement link are chosen inside VR. This page explains how it is used, how it works, and how to extend it. The maths of the links and the role scenes are described in [ARCHITECTURE.md](ARCHITECTURE.md).

Contents: [User flow](#user-flow), [Panels](#panels), [Roles, seats, and avatar sync](#roles-seats-and-avatar-sync), [Joining and leaving](#joining-and-leaving), [Simulated partners](#simulated-partners), [Free play: the movement link](#free-play-the-movement-link), [Session as data](#session-as-data), [Automatic and operator control](#automatic-and-operator-control), [Answers stay on the device](#answers-stay-on-the-device), [Builds](#builds), [Networked tests from the command line](#networked-tests-from-the-command-line), [Automated tests](#automated-tests), [What was tested](#what-was-tested), [Controls](#controls), [Architecture of the folder](#architecture-of-the-folder).

## User flow

1. **Start.** The app looks for a headset. A Quest build waits until the headset renders; a Windows player or the Editor waits up to 8 s when an XR display exists, else 1.5 s, and then continues on the desktop (`-desktop` skips the wait). The user stands on the Leader's seat in front of the start panel. A figure beside the panel wears the chosen avatar and repeats the user's movement mirrored, like a reflection.
2. **Avatar.** 42 cards on four pages. The figure changes a quarter of a second after a choice.
3. **Role.** Leader, Follower, Observer, or **Assign at random** (default), which gives one of the free seats.
4. **Experience.** **Free play** (default) or the full session, with **Steps** (Automatic or Operator), **Pace** (full timing or quick preview), and a switch to fill empty seats of an online room with simulated partners.
5. **Join.** An online room from 1 to 9, in a seat or as operator. Or **Start solo** and **Practise as operator**, which need no network. Without a Normcore key the online buttons are locked, and the panel says why.
6. **In the room.** A bar below the view shows step, hint, countdown, and what the user can do. Free play opens the link panel at once. The menu opens with the bar's **Menu** button, the menu or Y button, the menu gesture of the left hand, the left palm turned to the face, or Tab.
7. **Leave room** in the menu returns to the start panel. The app never has to be restarted. Choices are kept until the app ends.

![The menu in free play, with role names above the simulated partners](media/all-in-one-menu.jpg)

*The menu in free play, seen by the Leader in solo mode: room state, link and room panels, microphone, captions, role names, mirrors, a gesture for each simulated partner, saved answers. Picture of an automated test on a desktop.*

## Panels

| Panel | Contents |
| --- | --- |
| `StartPanel` | The four pages Avatar, Role, Experience, Join, with Back, Next, and Reconnect after a lost connection |
| `SeatPanel` | The seats of a room where others already are: Taken, Free, Your choice; Enter; Join as operator when the room is full; Leave |
| `SessionHud` | The bar: title, step, hint, countdown, Ready, two vote buttons, Fill seats, Switch to automatic, Menu. At the end, the closing panel with the vote result, Again, Free play, Leave |
| `SidePanel` | The menu: room and ping, operator state, Movement link, Room and avatar, operator panel (alone in solo mode), Pause, microphone, captions, role names, mirrors, gestures of simulated partners, saved answers, Recentre, Leave room |
| `LinkPanel` | The movement link on two pages, see [Free play](#free-play-the-movement-link) |
| `RoomPanel` | Own avatar and seat, and what the room does: experience, steps, pace, fill seats, Ready or Start session |
| `OperatorPanel` | Steps, people, draw, and session settings, see [operator](#the-operator) |

All panels are made in code with the [DemoKit](ARCHITECTURE.md#demokit). Menu, link, and room panel share one place, one at a time: in a headset 1.1 m away and 48 degrees to the left, so that they do not hide a partner; on a desktop at the left edge of the picture. Captions show the sentence of the narration that is playing. Short messages tell what others do: who comes and goes, what the room does now, and when movement is recorded.

## Roles, seats, and avatar sync

The three seats stand on a circle of 2 m around the room centre, 120 degrees apart, facing the centre: Leader at (0, 0, -2), Follower turned by 120 degrees, Observer by -120 degrees. The root of each avatar is its seat, so every person's movement is measured in their own seat frame. Boards hang in the same seat frame for every role, 1.4 m in front of the seat. An operator has no body and stands behind the Leader's seat.

**Avatar sync.** Avatar, role, and ready state are properties of the networked player, not settings of a scene. When a client creates its player, it writes the chosen avatar id and role into the player's fresh model, so both travel with the new player. Every client, the owner included, dresses each body only from the model: [`PlayerStateSync`](../Assets/For%20Demo/AllInOne/Scripts/Players/PlayerStateSync.cs) hands the values to [`TriadPlayer`](../Assets/For%20Demo/AllInOne/Scripts/Players/TriadPlayer.cs), and [`AvatarDresser`](../Assets/For%20Demo/AllInOne/Scripts/Avatars/AvatarDresser.cs) puts the meshes and bone proportions of that avatar on the shared IK rig. Somebody who joins later receives the current models with the room and dresses everybody the same way. A choice in the room panel only writes the model, and every client, the owner too, dresses the body from that change. The avatar id is the index in [`AvatarCatalog`](../Assets/For%20Demo/AllInOne/Scripts/Avatars/AvatarCatalog.cs), so all clients need the same build. Avatars are loaded when somebody wears them and unloaded when nobody does ([`AvatarCache`](../Assets/For%20Demo/AllInOne/Scripts/Avatars/AvatarCache.cs)); a new body stays hidden until it has arrived at its seat.

What travels over the network:

| Data | Carrier | Written by |
| --- | --- | --- |
| Raw head and hands | `RealtimeAvatar` and `RealtimeTransform` on `AllInOne Player` | The owner |
| Avatar, role, ready, done mark, hand vote, device, user key, connection count, muted | `PlayerStateModel`, through `PlayerStateSync` | The owner |
| Finger joints | `FingerModel`: 19 joints per hand packed into 77 bytes, 20 times per second | The owner |
| Voice | `RealtimeAvatarVoice` on the head, online only, 3D sound from 1 to 12 m | The speaker |
| Experience, steps, pace, step, step run, start time, pause, draw, fill seats, all link settings, recording | `SessionModel` of the scene object `Session`, through [`SharedSession`](../Assets/For%20Demo/AllInOne/Scripts/Session/SharedSession.cs) | Whoever has the right, see [below](#automatic-and-operator-control) |

Displayed poses, simulated partners, panels, and answers are not networked. All times are room times of Normcore ([`SessionClock`](../Assets/For%20Demo/AllInOne/Scripts/App/SessionClock.cs)); an offline room adds up frame times instead. The session object ends with the last person, so a new group finds a fresh session.

## Joining and leaving

- **Rooms.** Online rooms are named `slt-aio-v2-room-1` to `-9`. The number 2 is a protocol number, so builds with different models never meet. A connection that takes longer than 15 s is given up with a message.
- **The first person decides.** Whoever comes into an empty room sets experience, steps, pace, and the fill switch from the start panel; an operator who comes first opens a full session with operator steps. Everybody who comes later adopts what the room does and is told so ("This room runs ...").
- **A free seat.** Alone in a room, the user takes the chosen seat or a random one at once. If others are there, the user stands opposite the Leader's seat without a body, and the seat panel shows the room live. Nobody sees the visitor before Enter. A full room offers Join as operator.
- **Taken roles.** If two people take the same seat in the same moment, every client computes the same table from the same roster ([`RoleResolver`](../Assets/For%20Demo/AllInOne/Scripts/Players/RoleResolver.cs)): the lower client id keeps the seat, the other person moves to a free one that nobody else asked for, within about a second, and is told. Without a free seat that person returns to the start panel. In free play and in the waiting room the room panel changes the seat; taken seats are locked.
- **Leaving.** **Leave room** asks first. Panels, boards, narration, and simulated partners are cleared, and the user is back in the lobby.
- **Lost connection.** The start panel offers **Reconnect**: the same room, the same seat if it is still free, and an operator comes back as operator. The old player of the lost connection stays until the server removes it (about 6 s in the tests). Each app start has a random key without personal data; an older connection with the same key is hidden and holds no seat.

## Simulated partners

In solo mode two simulated partners take the empty seats. In an online room they fill empty seats when **Fill empty seats** is on; a person who takes the seat replaces the partner.

- They are local objects on every client, not networked players. Their movement is a function of role, step, and shared time ([`PartnerMotion`](../Assets/For%20Demo/AllInOne/Scripts/Partners/PartnerMotion.cs)), so every client shows the same movement.
- Their avatars follow from what the people in the room wear: Avatar 37 for the Leader, 20 for the Follower, 16 for the Observer, or another one while a person wears it.
- They take part in the links like people: they can move somebody, and they can be moved.
- In a session they act in each step: wave, walk to the centre, take turns with talking gestures and a moving mouth, answer at the boards, and raise a hand at the vote. They are done with a step after a fixed delay. In free play the menu gives each one a gesture: Idle, Wave, Raise, Talk, Reach, or Step. This choice applies only on the client where it was made.
- They make no sound.

## Free play: the movement link

The link panel opens when free play starts. Every change applies at once for everybody in the room. Anybody with a seat, and any operator, may change it.

| Setting | Values, default in bold | Note |
| --- | --- | --- |
| Link | **On**, off | |
| Topology | **One link**, Broadcast, Chain, Ring, Off | Table in the [README](../README.md#how-it-works); F1 to F5 on a desktop |
| Hands | Off, **Blend**, Superimpose | |
| Hand ratio | 0 to 1 in steps of 0.05, **0.30** | Share of the source's hand |
| Smoothing | 0 to 1 s, **0.20 s** | Low-pass on the source's hands; Blend only |
| Position | **Off**, Superimpose, Blend | Moves the body and the viewpoint of the person who is moved |
| Position ratio | 0 to 1, **0.30** | |
| Linked hands | **Both**, Left, Right | Second page |
| Sideways, up and down, forward share | 0 to 1 in steps of 0.1, **1.0** each | Scales the hand ratio per axis of the seat frame; Blend only |
| Mirror left and right | **Off** | Reflects the movement and reads the opposite hand; Blend only |
| Show the tracked hands | **Off** | Orange spheres at the raw hands of every moved avatar, only on this client and not in the mirrors |
| Reset | | Back to the defaults |

**How a change reaches the bodies.** [`LinkDirector`](../Assets/For%20Demo/AllInOne/Scripts/Links/LinkDirector.cs) runs on every client. For every body it looks up who moves it, from the topology and the roles in the room (people before simulated partners), and hands settings and source to that body's [`LinkApplier`](../Assets/For%20Demo/AllInOne/Scripts/Links/LinkApplier.cs). The applier drives the modulators of [`Scripts/Modulation`](../Assets/For%20Demo/Scripts/Modulation):

- Ratios move to a new value in 0.7 s with smooth ends.
- A change of wiring (another source, hand mode, position mode, choice of hands, or mirroring) first ramps the ratio to 0, then rewires, then ramps up. A body that appears starts at 0.
- When the source leaves the room, its last pose stays until the link has faded.
- Superimposed offsets are limited to 0.5 m for hands and 0.6 m for the head. A head offset fades in 0.4 s after its link ends, and source movement faster than 6 m/s (a seat change or a recentre) is not added.
- Exactly one hand modulator per hand and one head modulator are enabled at any time.

The fingertips that press panels are those of the displayed avatar, so a person whose hands are moved touches with the finger they see. The hand-raise detector reads the raw tracked hands, so a link cannot raise somebody's hand for them. A full session uses a fixed link (one link, hands blend 0.30, smoothing 0.2 s, position off) and locks the panel.

## Session as data

The full session is the asset `Content/StudyScript.asset` (type [`StudyScript`](../Assets/For%20Demo/AllInOne/Scripts/Session/StudyScript.cs)), and `Content` is `Assets/For Demo/AllInOne/Content`. It is a guided session with narration, boards, shared activities, touch questionnaires, and timers. Step 0 is the waiting room, steps 1 to 22 are narrated, and step 23 is the closing panel with the result of the hand vote, Again, Free play, and Leave.

Only the step number, its start time, the pause, and the draw are shared. Narration, captions, boards, countdowns, and the hint on the bar follow from them on each client, so a person who joins in the middle hears the narration from the right second and sees the right boards. Every start of a step, also of the same step again, counts up a step run. A person's done mark names the run it belongs to, so a repeated step starts fresh.

| Field of a step | Use |
| --- | --- |
| `title`, `userHint`, `readyHint` | Text of the bar; `readyHint` replaces the hint when the step has a Ready button |
| `clip`, `captions` | Narration and its sentences with start times |
| `boards` | Boards shown during the step (flags of `BoardId`) |
| `window`, `windowIncludesClip` | Response time after the narration, or counted from its start |
| `rule` | `Time`, `AllDone`, or `TimeOrAllDone` |
| `minHold` | Shortest time after the narration before everybody can finish early |
| `done` | What finishes the step for one person: Ready, confirmed questionnaires, or a raised hand |
| `earlyFinishTarget` | Step that follows an early finish; 0 is the next one |
| `countdownLabel`, `countdownGroup` | Countdown on the bar; consecutive steps of one group share it |
| `partnerDoneDelay` | Seconds into the response time after which a simulated partner is done |
| `mirrorsForced` | Shows at least the mirror in front of each person |

A step lasts its clip plus its response time. The quick preview keeps the narration and shortens each response time to `min(12, max(min(window, 4), 0.1 * window))` seconds (fields `quickScale`, `quickMin`, `quickCap`). Without early finishes the session takes 2209 s at full timing and 462 s as a quick preview. A board can show different parts to different roles; one shared number from 0 to 11, drawn when the session starts or set by the operator, decides which, so the three views always fit together.

**Add or change a step.**

1. Edit the table in [`Editor/StudyScriptText.cs`](../Assets/For%20Demo/AllInOne/Editor/StudyScriptText.cs): the clip by asset GUID, the narration as `"0.0 First sentence. | 2.6 Second sentence."`, hint, boards, and timing rules. A sentence longer than 100 characters becomes several captions that share its time.
2. Run **Social Leading > All-in-One > 1 Rebuild Content**. It writes `StudyScript.asset` again, and also the board prefabs and the avatar catalog. Small changes can also be made in the Inspector of the asset, but the next rebuild replaces them.
3. A new board needs a prefab, a new flag in `BoardId`, and an entry with position and yaw in the seat frame in `BoardSet` on the scene object `Boards` (and in `FillBoards` of `AllInOneSceneBuilder`, which rebuilds the scene).
4. Simulated partners move per step number ([`PartnerMotion.Session`](../Assets/For%20Demo/AllInOne/Scripts/Partners/PartnerMotion.cs)); an inserted step shifts the later ones. `earlyFinishTarget` values are step numbers too.
5. The test compares the shipped table (22 steps, response times, total times). Adapt `Content()` in `Editor/AllInOneSmokeSteps.Assets.cs`.

## Automatic and operator control

[`SharedSession`](../Assets/For%20Demo/AllInOne/Scripts/Session/SharedSession.cs) is the only class that writes the session model, and it checks every right on the writing client. In solo mode the one person has all rights.

| Action | Who may |
| --- | --- |
| Change the experience | An operator always; anybody with a seat before, after, or outside a session |
| Switch steps between Automatic and Operator | An operator; anybody with a seat while no operator is in the room |
| Change the pace | Anybody with a seat or an operator, in the waiting room only |
| Pause and go on | An operator; anybody with a seat when steps are automatic |
| Next, Back, Repeat, jump to a step, skip the narration, set the draw | An operator |
| Restart | An operator; anybody with a seat after the end |
| Change the link, fill seats | Anybody with a seat or an operator, in free play (fill seats also in the waiting room) |

**Automatic.** The person with a seat and the lowest client id is the authority. Its client starts the session when everybody present has pressed Ready (simulated partners count as ready), and ends each step when its time is up, or when everybody is done after the narration and the shortest time. When the authority leaves, the next person continues from the same step and start time, after waiting a second in case the first one was only late. An automatic session with only an operator in the room is advanced by the operator's client.

### The operator

An operator joins without a body and sees everybody. The operator panel lists the 22 steps with narration and response time, and has **Start** and **Next** (refused while the narration plays; it blinks when the response time is over), Back, Repeat, Pause, Skip narration, Restart, Free play or Full session, Link, the people in the seats (avatar, device, ready, done, vote), the draw (Random or 0 to 11), Steps, Pace, Narration on this device, Talk (opens the operator's microphone), and **Record movement on this device**. On a desktop the panel sits at the left edge of the picture and the camera shows the room from an orbit, from above, or from behind each seat. In a headset the panel stands on a tilted desk behind the Leader's seat, and **Move panel** carries it above the left hand.

If the steps belong to an operator and none is in the room, everybody waits, and the bar offers **Switch to automatic**; the response time of the current step then starts again. A person alone in solo mode with operator steps finds the operator panel in the menu, and **Practise as operator** joins solo as operator with three simulated people.

## Answers stay on the device

Questionnaires are answered by touch, ray, or mouse. Nothing is saved before **Confirm**, and Confirm is refused until every line is answered. Each confirmed panel writes one CSV file with a header row and a value row, the same columns as the panels of the original scenes, to `Application.persistentDataPath/AllInOne`, named `answers_<local time>_<role>_<panel>.csv`. The files contain the answers and the role, no names, rooms, or device ids, and nothing is sent anywhere. The menu shows how many files there are and where, and deletes them. In the quick preview the panels say that they need not be finished.

**Movement recording.** An operator can record everybody's movement to the operator's own device, at the physics rate (50 Hz): `System_Movement_Tracking_Data/SystemTrackingData_<UTC>.csv` (65 columns) and `ViewAngleData_<UTC>.csv` (9 columns), the same files as the `Monitor` scene writes. Recording is off after every join, everybody in the room is told while it runs, and files with simulated people start with `Simulated_`. It writes only while all three seats are occupied, by people or simulated partners.

## Builds

| Menu command | Result | Size |
| --- | --- | --- |
| **Social Leading > All-in-One > Build Android APK** | `Builds/Android/TriadAllInOne.apk`, IL2CPP, ARM64 | 136 MB |
| **Social Leading > All-in-One > Build Windows Player** | `Builds/Windows/TriadAllInOne/TriadAllInOne.exe`, in a window | 462 MB |

Both contain only `AllInOne.unity`. Product name "Triads All-in-One" and package name `com.jiahaoliu.socialleadingtriads.allinone` are set for the build alone, so the demo installs next to builds of other scenes; afterwards the project settings are restored byte for byte. Switch to the target platform before you build, or use the command line (no `-quit`; the exit code is 0 or 1):

```text
Unity -batchmode -projectPath <folder> -buildTarget Android -executeMethod BuildAllInOne.Android [-aioOut <folder>]
Unity -batchmode -projectPath <folder> -buildTarget Win64 -executeMethod BuildAllInOne.Windows [-aioOut <folder>]
```

The APK asks for the internet, the microphone, and hand tracking. **A build contains the Normcore key of the project**, because `NormcoreAppSettings.asset` lies in a `Resources` folder. The build log says so; never publish a build made with your key. `Builds` is ignored by git.

## Networked tests from the command line

A Windows player reads options that drive it like a user and write what it sees to a text file, so that several clients can be compared after a run. Without them it behaves normally. With them the microphone stays closed.

| Option | Effect |
| --- | --- |
| `-desktop` | Never use a headset |
| `-slt-room N`, `-slt-solo` | Join online room N, or solo, at start |
| `-slt-role R`, `-slt-avatar N` | `leader`, `follower`, `observer`, `random`, or `operator`; avatar index |
| `-slt-experience full`, `-slt-director operator`, `-slt-pace study` | Choices of the start panel (defaults: free play, automatic, quick preview) |
| `-slt-autoready`, `-slt-fill`, `-slt-seed N` | Take a seat, press Ready, and (operator) advance after each narration; fill seats; (operator) set the draw |
| `-slt-click "25:bar/ready,40:menu/leave"` | Press panel elements by id at given seconds |
| `-slt-enter-at T`, `-slt-rejoin-at S`, `-slt-drop-at S` | With `-slt-autoready`, take a seat no earlier than room time T; leave and join again; drop the connection and use Reconnect |
| `-slt-report FILE`, `-slt-picture FILE`, `-slt-picture-at S`, `-slt-quit-after S`, `-slt-mute` | Write states, steps, and a roster every 2 s; save one picture; quit; mute the sound |

Several players on one machine can share a room, for example each with `-batchmode -desktop -slt-room 9 -slt-autoready -slt-report a.txt -slt-quit-after 90` and its own report file.

## Automated tests

```text
Unity -batchmode -projectPath <folder> -executeMethod AllInOneSmokeTest.Run [-aioShots <folder>] [-aioParts start+links]
```

With graphics and without `-quit`; a few minutes. The menu command **Social Leading > All-in-One > Run Smoke Test** does the same in the Editor. The test plays the scene offline at a fixed 60 frames per second, presses panels by id, skips waiting times, and checks what happens. Result (`result.json`), log, and pictures go to the folder (default `Temp/AllInOneSmoke`); the exit code is 0 or 1. It uses neither the Normcore key of the project nor the network nor the microphone.

| Parts | Subject |
| --- | --- |
| `assets` | Content and timing table, prefabs and their network views, the scene, role conflicts, ghosts, draws, finger packing, seats |
| `start`, `reach`, `dress` | Pages and layout of the start panel, reach of every control, all 42 avatars and their unloading |
| `seat`, `solo` | Seat panel with made-up people; every role and a random one in solo mode |
| `links`, `position` | The link formula for every topology and hand mode, per axis, one hand, mirror, no jump at any switch; the position channel |
| `room` | Changes inside a room: avatar, seat, experience, steps, pace, fill, menu, gestures |
| `session`, `rules`, `survey` | All 22 steps with boards for every draw and role, early finish and repeat, questionnaires by click, ray, and poke, CSV files |
| `alone`, `operator`, `log` | Operator steps without an operator, the operator panel and keys, movement recording |
| `leave`, `return`, `people` | Leaving and coming back, lost connections, people who come and go, change of authority in a step |
| `hurry`, `slow`, `cost`, `key`, `reload` | Hasty input, ten frames per second, draw calls and memory, a project without a key, loading the scene again |

## What was tested

| Checked | How |
| --- | --- |
| The automated test passes, more than 950 checks | Unity Editor on Windows, batch mode, offline |
| Networked behaviour | Two to four Windows players at a time on one PC, real Normcore service, microphones closed: same steps, start times, and draw on all clients; late joiners in the middle of a step; a full room; a killed client removed after about 6 s; avatar changes seen by all within one 2 s sample; leaving, rejoining, and Reconnect; two people on one seat in the same moment; an operator who joins first or later; filled seats moved by the link |
| Headset path without a headset | The OpenXR mock runtime: placement in lobby and seats, eye height, recentring, panel positions, the position channel, the operator desk |
| Windows player | Built and started, with and without `-desktop` |
| APK | Built; not installed |

**Not tested: everything on a real headset**, including tracking, hand tracking, pinch and poke with real fingers, the menu gesture and the palm, readability, comfort, frame rate, memory, and the mirrors on a Quest. **Voice between people was not heard**: all runs kept the microphones closed, and the operator's Talk switch is untested.

## Controls

**In VR**

| Input | Action |
| --- | --- |
| Trigger, or pinch of a tracked hand | Press the panel element under the ray |
| Index finger of a tracked hand | Touch panels and questionnaires directly |
| Menu or Y button, menu gesture of the left hand, left palm toward the face for 0.7 s | Open or close the menu (the palm only outside a session) |
| Left thumb stick | Walk in the room |
| Right thumb stick | Turn by 30 degrees |
| One hand above the head for 0.6 s | Vote with the left or the right hand, when the bar asks for it |
| **Recentre** in the menu | Back to the own seat; the system recentre works too |

**On a desktop, in a seat**

| Input | Action |
| --- | --- |
| Left mouse button | Press a panel element |
| Right mouse button | Look around |
| W, A, S, D, arrows, Shift | Walk, faster with Shift; left and right arrow turn |
| Q, E | Turn |
| C | Crouch, or stand up |
| 1 to 7 | Idle, wave, raise left, raise right, raise both, point, talk |
| Enter | Ready, or Confirm of an open questionnaire |
| Tab | Menu |
| L | Link panel |
| F1 to F5 | Topology in free play |
| V | View from behind, or back |
| Esc | Leave the room (asks first) |
| H | Show or hide the key list |

**On a desktop, as operator**

| Input | Action |
| --- | --- |
| Space | Start, then next step |
| Backspace | Previous step |
| R | Repeat the step |
| P | Pause, or go on |
| C | Camera: orbit, from above, behind the Leader, Follower, Observer |
| Right mouse button | Turn the orbit view |

## Architecture of the folder

```mermaid
flowchart LR
    RIG["LocalRig<br/>headset or desktop body"] --> APP["AllInOneApp<br/>lobby, seat, room"]
    APP --> PAN["StartPanel, SeatPanel<br/>RoomMenu, SessionHud"]
    APP --> NET["RoomConnection<br/>online room or solo"]
    NET --> PLAYER["AllInOne Player<br/>PlayerStateSync, FingerSync"]
    PLAYER --> ROSTER["Roster"]
    PART["PartnerManager<br/>SimulatedPartner"] --> ROSTER
    SCRIPT["StudyScript<br/>steps as data"] --> SESSION["SharedSession<br/>SessionModel"]
    OP["OperatorConsole<br/>OperatorPanel"] --> SESSION
    DIR["SessionDirector<br/>authority"] --> SESSION
    SESSION --> PRES["StepPresenter<br/>narration, captions, boards"]
    ROSTER --> LINK["LinkDirector"]
    SESSION --> LINK
    LINK --> APPLY["LinkApplier<br/>ramps and wiring"]
    APPLY --> MOD["Modulators<br/>Scripts/Modulation"]
    MOD --> BODY["BodyDriver<br/>AvatarDresser"]
```

| Folder in `Assets/For Demo/AllInOne` | Contents | Assembly |
| --- | --- | --- |
| `Scripts/App` | Application states, room messages, clock, choices, command line and test driver | `SocialLeadingTriad.AllInOne`, namespace `SocialLeading.AllInOne` |
| `Scripts/Players`, `Scripts/Avatars` | Networked player and its models, roster, roles, fingers, body; catalog, loading, dressing, mouth, preview figure | same |
| `Scripts/Rig`, `Scripts/Desktop` | Local XR rig, hand poses, fingertips, hand raise, thumb sticks, seats; desktop body and keys | same |
| `Scripts/Links`, `Scripts/Session`, `Scripts/Boards` | Link settings, director, applier, markers; shared session, director, presenter, step data, draws; boards, questionnaires, answer files | same |
| `Scripts/Partners`, `Scripts/Operator`, `Scripts/UI`, `Scripts/Room`, `Scripts/Net` | Simulated partners; operator console, camera, recording; panels; mirrors and quality; connection | same |
| `Content` | Avatar catalog, 42 thumbnails, 42 avatar entries in `Resources`, session script, materials | |
| `Prefabs` | `AllInOne Player`, `AllInOne Operator` (in `Resources`), partner, preview figure, seven boards | |
| `Editor` | Content, prefab, and scene builders, builds, the automated test | `SocialLeadingTriad.AllInOne.Editor` |

Every class is listed in [COMPONENTS.md](COMPONENTS.md#all-in-one). The builders make everything from the cleaned prefabs of `Assets/For Demo/Prefabs`, the room of `Assets/Shared`, and the narration and boards of `Assets/For Study`: **Social Leading > All-in-One > Rebuild Everything** runs content, prefabs, scene, and build list in this order. The player prefab is built from the cleaned `Demo Complete F`: parts it does not need are removed and the components of the demo are added, so the modulators of [`Scripts/Modulation`](../Assets/For%20Demo/Scripts/Modulation) are the same as in the role scenes.
