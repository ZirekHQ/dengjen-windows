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
