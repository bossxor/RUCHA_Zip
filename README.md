# Rucha Zip

Lightweight Windows archive manager. Bandizip-like workflows, **no ads**.

## Windows에서 설치

[GitHub Releases](https://github.com/bossxor/RUCHA_Zip/releases)에서 제공되는 파일을 확인하세요.
연결 프로그램을 설정하려면 MSI 설치본을 권장합니다. 제공되는 설치 파일이 없으면 아래 개발자 빌드를 사용하세요.
저장소의 Scoop·winget 매니페스트는 배포 템플릿이며 실제 릴리스 검사값이 채워지기 전에는 설치에 사용하지 마세요.

## 개발자 빌드

```powershell
dotnet build Rucha.sln
dotnet run --project src/Rucha.App/Rucha.App.csproj
dotnet test Rucha.sln
```

Portable zip:

```powershell
powershell -File scripts/publish-zip.ps1
```

Installer (MSI — Program Files, Start Menu, Default Apps registration):

```powershell
# once: dotnet tool install -g wix --version 5.0.2
powershell -File scripts/publish-msi.ps1
# output: artifacts/RuchaZip-Setup-x64.msi
```

연결 프로그램·Windows 기본 앱은 **설치본(MSI)** 권장. 포터블은 설정 안 HKCU 연결만 가능.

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
- Packaging: MSI (`packaging/wix`, `scripts/publish-msi.ps1`); Scoop·winget 매니페스트 템플릿
- 최근 파일, 정보, 덮어쓰기 묻기, 텍스트 미리보기, CP949 ZIP, 휴대용 모드

## Docs

- [Design](docs/superpowers/specs/2026-05-13-rucha-zip-design.md)
- [`.renc` format](docs/crypto/renc-format.md)
- [`.ezc` notes](docs/crypto/ezc-spike-notes.md)
- [UnEGG / ALZ·EGG](docs/crypto/unegg-license-note.md)

## License

MIT for Rucha. Bundled 7-Zip under `native/7z/` — see `License.txt` there.
