# dengjen-windows

The Dengjen app for Windows: a WinUI 3 read-aloud app over the dengjen native libraries, plus an installer that also registers the Dengjen SAPI5 voice. Every screen must work with Narrator and NVDA.

# Layout
- `src/Dengjen.Core`: the read-aloud session and the P/Invoke wrappers (`NativeApp.cs`). `NativeApp.AbiVersion` must match `APP_ABI_VERSION` in `libdengjen_app.h`.
- `src/Dengjen.App`: the WinUI 3 window. It builds on Windows only and is not in `dengjen-windows.sln`, so `dotnet test` stays cross-platform.
- `tests/Dengjen.Core.Tests`: unit tests; they run on Linux and Windows.
- `installer/dengjen.iss` and `installer/tests/installer.ps1`: the installer and its install, speak and uninstall test.
- `dengjen.lock` pins the `ZirekHQ/dengjen` commit the natives are built from; `sapi.lock` pins the SAPI5 voice setup release (`version` and `sha256` change together). Edit the lock files, not the scripts.

# Verification
- `scripts/build-natives.sh` first (needs git, rustup and a C toolchain; under Git Bash on Windows).
- `dotnet format --verify-no-changes`
- `dotnet test`
- Windows only: `dotnet build src/Dengjen.App/Dengjen.App.csproj -c Release`
- Windows only: `dotnet format src/Dengjen.App/Dengjen.App.csproj --verify-no-changes --no-restore`
- Never edit a test to make it pass.

# Docs
- Update `README.md` in the same change as the code, and claim only what the code does.

# Git
- Contributors must sign the Dengjen CLA (linked from `README.md`).
- PRs are squash-merged. Use a Conventional Commit title ending in `(#issue)` or `NO_ISSUE`.
- Name branches `<type>/<issue>_<snake_case_description>` (`<issue>` is the bare number, e.g. `12`), or `<type>/NO_ISSUE_<snake_case_description>` when no issue exists.
- Keep pre-existing issues out of the change; file an issue instead.

# Org rules
These hold in every ZirekHQ repository. The reasons are in the [decision records](https://github.com/ZirekHQ/.github/blob/main/docs/decisions/README.md); the full list is [`ZirekHQ/.github/AGENTS.md`](https://github.com/ZirekHQ/.github/blob/main/AGENTS.md). If a rule here and a rule above disagree, open an issue in `ZirekHQ/.github` instead of choosing one.
- Nothing derived from eSpeak NG outside espeak-ng-oxide and the current Kurmanji data in eDeng's `edeng-kmr`: no code, data files, rules or recorded output.
- espeak-ng-oxide is a bridge for languages eDeng lacks: only dengjen's `espeak` feature reaches it, App Store builds leave it out, and it retires one language at a time.
- Text-to-phoneme rules, lexicons and normalization belong in eDeng. dengjen picks a language's phonemizer only in `dengjen-phonemizer`.
- eDeng is MPL-2.0 (`edeng-kmr` GPL until the clean pack). App Store builds use only permissive or MPL-2.0 dependencies.
- Every language data file names its real source and licence.
- A language moves to eDeng only with voices trained on its sound set.
- Each feature has one owning repository; check the [ownership table](https://github.com/ZirekHQ/.github/blob/main/docs/architecture.md#who-owns-what) before adding one.
