# Rucha Zip

Lightweight Windows archive manager. Bandizip-like workflows, **no ads**.

## Status

**Phase 0 (design) only.** Implementation starts at Phase 1 later.

Design: [docs/superpowers/specs/2026-05-13-rucha-zip-design.md](docs/superpowers/specs/2026-05-13-rucha-zip-design.md)

Includes Bandizip-like archive UX, accepted extras (portable, batch, profiles, zip-slip, …), and EasyCrypt-like file encryption with **EasyCrypt 2.x `.ezc` decrypt** goal (spike first; new encrypts `.renc` and/or `.ezc`). No ads. No user CLI.

## Planned stack

- .NET 8 + WinForms
- 7-Zip `7z.dll` (LGPL), lazy-loaded
- Thin Explorer shell extension
- AES-256 file crypto module (separate from archive passwords)

## Hard rules

- No advertising, affiliates, or cross-product install prompts
- No Bandizip binary/asset copying
- No password recovery
- No user-facing CLI (GUI + Explorer shell only)
