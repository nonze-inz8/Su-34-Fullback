# Su-34 Fullback (Nuclear Option 0.35 / Unity 6)

> **⚠️ AI Disclaimer:** Generative AI was used to assist with parts of the code, textures, and 0.35/Unity 6 porting for this mod.

Playable **Su-34 Fullback** strike fighter mod for **Nuclear Option 0.35 (Unity 6)** — runs natively **without** requiring NO-Bridge.

## What's New in v2.0.0
- Native **Nuclear Option 0.35 / Unity 6** compatibility (no legacy compatibility bridge needed).
- Removed legacy `HardpointSet.weaponMount` reference.
- Migrated `Rigidbody.velocity` calls to Unity 6 `Rigidbody.linearVelocity`.
- Full open-source codebase included for NOMNOM verification.

## Installation
1. Install **BepInEx 5.4.23.5 (Unity 6)** into your `Nuclear Option` folder.
2. Drop `Su34Fullback.dll` into `Nuclear Option/BepInEx/plugins/`.

## Building from Source
Run `build.ps1` with PowerShell (auto-detects your Nuclear Option `Managed` folder and `BepInEx/core`).

## License
MIT License — see [LICENSE](LICENSE).
