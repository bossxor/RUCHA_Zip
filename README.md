# Rucha Zip

Lightweight Windows archive manager. Bandizip-like workflows, **no ads**.

## Run

```powershell
dotnet build Rucha.sln
dotnet run --project src/Rucha.App/Rucha.App.csproj
dotnet test Rucha.sln
```

Portable zip:

```powershell
pwsh scripts/publish-zip.ps1
```

## Shipped

- Open / list / extract / compress (ZIP, 7Z) / test / add / delete
- SFX (`.exe`), split volumes, compress profiles
- Batch extract queue; extract presets; 여기에 풀기 / 알아서 풀기 (`--extract-here` / `--extract-smart`)
- Settings: associations + **연결 복구**, Windows default-apps link, dark mode, overwrite/rename, temp clean, update check
- Explorer verbs (HKCU max — no in-proc COM DLL)
- `.renc` AES-256-GCM encrypt/decrypt
- EasyCrypt 2.x `.ezc` decrypt (CryptoAPI AES-256 / SHA-512; write stays `.renc`)
- Image preview, SHA-256 peek, exe warn, zip-slip guard
- ALZ/EGG: list/extract via ESTsoft UnEGG (`native/unegg/`, non-commercial; see license)
- Hotkeys: Ctrl+O/E/N/T, Del, F5
- Packaging skeletons: `packaging/scoop`, `packaging/winget` (fill hash after release)

## Docs

- [Design](docs/superpowers/specs/2026-05-13-rucha-zip-design.md)
- [`.renc` format](docs/crypto/renc-format.md)
- [`.ezc` notes](docs/crypto/ezc-spike-notes.md)
- [UnEGG / ALZ·EGG](docs/crypto/unegg-license-note.md)

## License

MIT for Rucha. Bundled 7-Zip under `native/7z/` — see `License.txt` there.
