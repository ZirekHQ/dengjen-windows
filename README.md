# Dengjen for Windows

The Dengjen app for Windows: paste or open Kurmanji text and hear it read aloud, follow the sentence being spoken, and save it as audio. The installer will also register the Dengjen SAPI5 voice, so Narrator, NVDA, JAWS and other SAPI apps can speak Kurmanji. Speech runs on the computer; the network is used only to download a voice.

This repo is being built in steps (ZirekHQ/dengjen-windows#2):

1. `Dengjen.Core` (this step): the read-aloud session (play, pause, resume, next, previous, read from the caret) and P/Invoke wrappers over `libdengjen_app` for sentence ranges and reading `.txt`, `.md` and `.html` files.
2. A WinUI 3 window over it, with the voice picker, speed and pitch, clipboard and file open, and save as audio through `libdengjen`.
3. One installer with the app and the SAPI5 voice.

## Building and testing

Prerequisites: .NET 8 SDK, git and [rustup](https://rustup.rs) (the Rust toolchain is installed from the version dengjen pins).

```bash
scripts/build-natives.sh   # builds libdengjen_app from the dengjen commit in dengjen.lock into natives/
dotnet test
dotnet format --verify-no-changes
```

The unit tests run on Linux too, so they work in any CI or container. On Windows run the script from Git Bash.

## Layout

- `src/Dengjen.Core/ReadAloudSession.cs`: steps through the sentences, calls an `ISentenceSpeaker` for each one and raises `SentenceStarted` for highlighting. The window supplies the speaker that synthesizes and plays audio.
- `src/Dengjen.Core/Sentences.cs`: `TextTools.Sentences`, `SentenceAt` and `ReadFile` over the native library.
- `src/Dengjen.Core/NativeApp.cs`: the P/Invoke declarations; `NativeApp.AbiVersion` must match `APP_ABI_VERSION` in `libdengjen_app.h`.

## Contributing

Every screen must work with Narrator and NVDA. Contributions are accepted under the [Dengjen CLA](https://github.com/ZirekHQ/dengjen/blob/main/CLA.md).

## Licence

GPL-3.0-or-later, the same as the engine.
