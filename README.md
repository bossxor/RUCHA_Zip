# Rucha Zip

Lightweight Windows archive manager. Bandizip-like workflows, **no ads**.

## Run

```powershell
dotnet build Rucha.sln
dotnet run --project src/Rucha.App/Rucha.App.csproj
dotnet test Rucha.sln
```

## Shipped

- Open / list / extract / compress (ZIP, 7Z) / test / add / delete
- SFX (`.exe`), split volumes (25/100/700MB), compress profiles
- Batch extract queue
- Settings: associations grid, Windows default-apps link, dark mode, overwrite/rename prefs, temp clean, manual update check
- Thin Explorer verbs (HKCU)
- `.renc` AES-256-GCM encrypt/decrypt
- Image preview, SHA-256 peek, exe warn, zip-slip guard, format capability hints
- Hotkeys: Ctrl+O/E/N/T, Del, F5

## Not done yet

- EasyCrypt `.ezc` decrypt (needs known-password sample — probe dumps header)
- Full COM shell DLL
- alz/egg dedicated backend if 7z fails
- winget/scoop package

## Docs

- [Design](docs/superpowers/specs/2026-05-13-rucha-zip-design.md)
- [`.renc` format](docs/crypto/renc-format.md)
- [`.ezc` spike](docs/crypto/ezc-spike-notes.md)

## License

MIT for Rucha. Bundled 7-Zip under `native/7z/` — see `License.txt` there.
