# Rucha Zip

Lightweight Windows archive manager. Bandizip-like workflows, **no ads**.

## Status

- **Phase 0:** design — done  
- **Phase 1:** `Rucha.Core` + `Rucha.Engine` (7z.exe host) smoke — done  
- Phase 2+: GUI / shell / extras / EasyCrypt `.ezc` — not started

Design: [docs/superpowers/specs/2026-05-13-rucha-zip-design.md](docs/superpowers/specs/2026-05-13-rucha-zip-design.md)

Includes Bandizip-like archive UX, accepted extras (portable, batch, profiles, zip-slip, …), and EasyCrypt-like file encryption with **EasyCrypt 2.x `.ezc` decrypt** goal (spike first; new encrypts `.renc` and/or `.ezc`). No ads. No user CLI.

## Build / test

```powershell
dotnet test Rucha.sln
```

Requires `native/7z/7z.exe` (bundled) or `RUCHA_7Z` / installed 7-Zip.

## Planned stack

- .NET 8 + WinForms (Phase 2+)
- 7-Zip engine via `native/7z` (LGPL) — Phase 1 uses `7z.exe`; in-proc `7z.dll` later if needed
- Thin Explorer shell extension
- AES-256 file crypto module (separate from archive passwords)

## Hard rules

- No advertising, affiliates, or cross-product install prompts
- No Bandizip binary/asset copying
- No password recovery
- No user-facing CLI (GUI + Explorer shell only)

## License

MIT for Rucha code. Bundled 7-Zip under `native/7z/` remains under 7-Zip license (see `native/7z/License.txt`).
