# Changelog

This project uses [Semantic Versioning](https://semver.org/).

## [1.1.0] - 2026-11-25

### Added

- **All-in-One**: one app for every role. Avatar, role, free play or full session, automatic or operator steps, pace, and room are chosen inside VR or on a desktop. Avatars are synchronised through the networked player, so everybody sees the same choice, late joiners included. Free play changes the movement link live for everybody: topology, hand mode, share, smoothing, per-axis shares, one or both hands, mirroring, and the position channel. Solo mode with simulated partners, an operator client, a guided session stored as data, answers kept on the device, builds for Quest and Windows, an automated test, and a command-line driver for networked tests. See [docs/ALL_IN_ONE.md](docs/ALL_IN_ONE.md).
- **DemoKit**: panels, pointers, captions, messages, view fade, and a desktop body, made in code.
- **For Study**: the original scenes of research made with the platform, kept for the record.

### Changed

- Folders: `Assets/For Demo`, `Assets/For Study`, `Assets/Shared`. The demo has its own assemblies (`SocialLeadingTriad.Demo`, `SocialLeadingTriad.AllInOne`, and their editor assemblies). All demo scenes are in `Assets/For Demo/Scenes`. The networked prefabs of the role scenes are named `Demo Complete L`, `Demo Complete F`, `Demo Complete O`, and `Demo Extension VR Player Transparent Controller`.
- Modulation: `GetPartnerTransform` can take its source from code (`useExplicitSource`, `explicitSource`). `HeadAddedFollowSystem` has `releaseTime` and `ignoreAboveSpeed`. Superimposed offsets are cleared when a link ends or its ratio is 0. `ModulationProfileApplier` finds its modulators once. `IKFootSolver.Snap()` plants the feet after a move. The defaults keep the role scenes as they were.
- Build list: `AllInOne` is the scene that is built.

### Verified

On one Windows PC: the automated test of the All-in-One scene passes in the Unity Editor, and networked runs with two to four Windows players at a time in rooms of the Normcore service behaved as described. The Windows player was built and started, and the APK was built. Nothing was run on a headset for this release, and voice between people was not heard.

## [1.0.0] - 2026-11-24

First public release.

- Movement links between three networked avatars. One `sourceTag` per avatar defines the topology: one link, broadcast, chain, ring, or your own.
- `ModulationProfile` assets and `ModulationProfileApplier`, so a link design can be saved, shared, and changed while the scene runs.
- Desktop demo with three simulated users and a topology panel. It needs no headset, account, or network.
- Camera-based hand tracking with networked fingers, 42 avatar prefabs on one IK rig, and a voice-driven mouth.
- Session shell: 22 steps from the PC monitor, boards, touch rating panels with CSV export, a 50 Hz movement log, and a view-angle log.

The editor project, the references in scenes and prefabs, and the desktop demo were checked. The headset scenes were not re-run on devices for this release.
