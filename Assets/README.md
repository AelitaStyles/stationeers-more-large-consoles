# Assets

Everything in this directory except this file is gitignored.

- `Assets/Source/`: Vanilla reference dumps and `.blend`/`.fbx` sources (`Console1x2`, `Console2x1`, `Glass1x2`, `Glass2x1`).
- `Assets/Build/`: Runtime assets built by `./build.sh --assets` (`.glb.gz`/`.glb`, `.dds.gz`/`.dds`/`.png`), embedded as `MoreLargeConsoles.Assets.<RelativePath>` and loaded via `EmbeddedAssetPack`.
