# Contributing

Issues and pull requests are welcome.

## Before you start

- Use Unity 2022.3.15f1. Opening the project in another version rewrites many files.
- Check that `Assets/For Demo/Scenes/AllInOne.unity` and `Assets/For Demo/Scenes/DesktopDemo.unity` play without errors. Solo mode and the desktop demo need no headset and no account.
- For a larger change, open an issue first and describe what you want to change and why.

## Where things go

- **Work in `Assets/For Demo`.** `Assets/For Study` holds the original scenes of research made with the platform and stays as it is. Changes in `Assets/Shared` reach both.
- The demo assemblies (`SocialLeadingTriad.Demo`, `SocialLeadingTriad.AllInOne`, `DemoKit`) are not referenced automatically. New scripts belong in their folders, or in an assembly definition that references them.
- The All-in-One scene, its prefabs, and its content are made by builders (**Social Leading > All-in-One**). A change that a rebuild would undo also belongs in the builder.

## Rules that keep scenes working

- Do not rename or move a `.cs` file that a scene or prefab uses, and do not rename its class. Move files inside Unity so that the `.meta` file moves with them.
- Do not rename a serialized field. If a rename is needed, keep the old name with `[FormerlySerializedAs("oldName")]`.
- Keep the order of the first six children of each networked avatar. `GetPartnerTransform` reads them by index. See [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md#avatar-hierarchy).
- Keep the scene view ids of the `Hand Receiver` objects of the role scenes and of the `Session` object of the All-in-One scene.
- Keep the execution orders listed in [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md#update-order). Say so in the pull request if you change one.
- A change of a networked model, of the avatar catalog, or of the session script must reach every client. Raise `RoomConnection.Protocol` when old builds must not meet new ones.
- Commit every new asset together with its `.meta` file.

## Code style

- One class per file, named like the file. Four spaces, braces on their own line in longer blocks.
- Put a short `<summary>` on every class and a `[Tooltip]` on every field that is not obvious.
- Check for missing references. Avatars appear and disappear at run time.
- Do not search the scene on every frame. Look objects up at an interval and keep the result.
- Comments, tooltips, panel texts, and log messages in plain English.
- Write files in UTF-8 with LF line endings. `.gitattributes` takes care of the line endings.

## What not to commit

- Keys, tokens, e-mail addresses, or machine paths. `Assets/Normal/Resources/NormcoreAppSettings.asset` stays in the repository with an empty key. After you paste your own key, run:

  ```sh
  git update-index --skip-worktree Assets/Normal/Resources/NormcoreAppSettings.asset
  ```

- Builds. A build made with your key contains it. `Builds/` is ignored by git.
- Recorded movement, voice, or answer files.
- Third-party assets without a licence that allows redistribution. Add an entry to [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) for every asset you add.

## Before you open a pull request

1. The project compiles without errors for Windows and Android.
2. The scenes you touched open without missing scripts or references.
3. The automated test of the All-in-One scene passes: **Social Leading > All-in-One > Run Smoke Test**, or the command in [docs/ALL_IN_ONE.md](docs/ALL_IN_ONE.md#automated-tests). It uses neither your key nor the network nor your microphone. If you changed the shipped content on purpose, adapt the test.
4. If you changed networking, run two or more Windows players in one room, see [docs/ALL_IN_ONE.md](docs/ALL_IN_ONE.md#networked-tests-from-the-command-line).
5. Say which Unity version you used and what you tested (desktop, Editor with a headset, headset build, networked session). If you could not test on a headset, say so.
6. [CHANGELOG.md](CHANGELOG.md) has an entry.

Contributions are accepted under the MIT licence in [LICENSE](LICENSE).
