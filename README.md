# Rucha Zip

Lightweight Windows archive manager. Bandizip-like workflows, **no ads**.

## Status

| Phase | Status |
|-------|--------|
| 0 Design | done |
| 1 Engine (`7z.exe` host) | done |
| 2 Viewer GUI | done |
| 3 Compress GUI (+ profiles) | done |
| 4 Settings + associations + Windows default-apps link | done |
| `.renc` file crypto | done (open format) |
| EasyCrypt `.ezc` | pending (Phase 9a spike) |
| Shell extension / extras | pending |

Design: [docs/superpowers/specs/2026-05-13-rucha-zip-design.md](docs/superpowers/specs/2026-05-13-rucha-zip-design.md)  
`.renc` format: [docs/crypto/renc-format.md](docs/crypto/renc-format.md)

## Run

```powershell
dotnet build Rucha.sln
dotnet run --project src/Rucha.App/Rucha.App.csproj
dotnet test Rucha.sln
```

Bundled `native/7z` is copied to the app output. Or set `RUCHA_7Z`.

## Features now

- Open / list / extract / compress (ZIP, 7Z) / test
- Drag-drop, password fields, progress + cancel
- Settings: association checkboxes by group, essential/all/none/apply, **Windows 기본 프로그램 설정**
- File encrypt/decrypt to `.renc` (AES-256-GCM)

## Hard rules

- No ads / affiliates / cross-promos
- No Bandizip asset copying
- No password recovery
- No user-facing CLI

## License

MIT for Rucha code. Bundled 7-Zip under `native/7z/` — see `native/7z/License.txt`.
