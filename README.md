# More Large Consoles

Adds 1x2 and 2x1 Console variants to Stationeers (`StructureConsole1x2`, `StructureConsole2x1`).

## Build & Deploy

```bash
./build.sh
```

Builds `Release` and replaces `MoreLargeConsoles.dll` atomically (`.tmp` + `mv -f`).

## Assets

All files in `Assets/` except [Assets/README.md](Assets/README.md) are gitignored. Run `./build.sh --assets` to convert `Assets/Source/` into `Assets/Build/` (`.glb.gz`/`.glb`, `.dds.gz`/`.dds`/`.png`); files under `Assets/Build/` auto-embed into `MoreLargeConsoles.dll` and load via `EmbeddedAssetPack`.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). AI tools are used for C# coding assistance only; design, review, and in-game testing are human-led. No AI-generated art, models, or audio.

## Licence

[MIT License](LICENSE).
