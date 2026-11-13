#!/usr/bin/env bash
# Builds the dengjen native libraries the app needs from the commit pinned in
# dengjen.lock and copies them into natives/. Needs git, rustup and a C
# toolchain; works on Linux (for the unit tests) and on Windows under Git Bash.
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
commit="$(sed -n 's/^commit=//p' "$root/dengjen.lock")"
src="${DENGJEN_SRC:-$root/.dengjen}"

if [[ ! -d "$src/.git" ]]; then
  git init -q "$src"
  git -C "$src" remote add origin https://github.com/ZirekHQ/dengjen.git
fi
git -C "$src" fetch -q --depth 1 origin "$commit"
git -C "$src" checkout -q --detach "$commit"

(cd "$src" && cargo build --release --locked -p libdengjen-app)

mkdir -p "$root/natives"
for lib in libdengjen_app.dll liblibdengjen_app.so liblibdengjen_app.dylib; do
  if [[ -f "$src/target/release/$lib" ]]; then
    cp "$src/target/release/$lib" "$root/natives/"
    echo "natives/$lib"
  fi
done
