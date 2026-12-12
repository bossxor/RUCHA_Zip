# Rucha Zip

Lightweight Windows archive manager. Bandizip-like workflows, **no ads**.

## Status

**Phase 0 (design) only.** Implementation starts at Phase 1 later.

Design: [docs/superpowers/specs/2026-05-13-rucha-zip-design.md](docs/superpowers/specs/2026-05-13-rucha-zip-design.md)

## Planned stack

- .NET 8 + WinForms
- 7-Zip `7z.dll` (LGPL), lazy-loaded
- Thin Explorer shell extension

## Hard rules

- No advertising, affiliates, or cross-product install prompts
- No Bandizip binary/asset copying
- No password recovery
