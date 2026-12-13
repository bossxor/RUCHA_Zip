# Rucha Zip Design

Date: 2026-05-13  
Status: Phases 0–10 landed (2026-12); COM in-proc shell deferred (HKCU verbs)  
Working directory: `f:\AI\tool\rucha_zip`

## Summary

Windows desktop archive manager inspired by Bandizip’s daily workflows and lightness. Goal is feature parity for real use (viewer, extract, compress, settings, thin shell integration), with **zero ads** and a cold-start/idle footprint that aims to match or beat Bandizip on the same PC. Bandizip binaries, icons, skins, and copy are not reused.

## Goals

- Open → list/preview → extract/compress/modify in a native Windows GUI
- Explorer context-menu shortcuts that call the same engine
- Carry over Bandizip practical behaviors (smart extract, overwrite policies, code page, split, SFX, etc.)
- Stay as light as possible: no WebView, no promo network calls, lazy-load engine
- Optional **file encryption** (EasyCrypt-like UX): encrypt/decrypt files from shell/GUI with AES-256, ad-free
- Accepted extras below (1–16, 18–19); **no user CLI**

## Non-goals

- Password recovery / cracking
- Copying Bandizip DLL, icons, skins, or trademarked UI text
- Product registration / paid locks
- **Any advertising**: banners, popups, sponsors, affiliate links, Coupang/store pushes, HoneyView/BandiView install prompts, promo on start/exit/update, “recommendation” telemetry
- Full AMSI malware UI in v1 (deferred)
- Advanced broken-archive repair tooling in v1 (CRC test is in scope)
- **User-facing CLI** (no `rucha`/`bz`-style console product; GUI + shell only)

## Product one-liner

Local archive tool: **open → browse → extract/compress/modify**, with Explorer invoking the same jobs.

Working name: **Rucha Zip**

## Feature map (from Bandizip 7.44 reference)

Reference only: installed Bandizip UI strings (`Korean.lang`), `bz` CLI, settings groupings. Not a clone of assets.

### Must have

| Area | Behavior |
|------|----------|
| Viewer | Open, recent files, close, tree+list, columns (name/comp/orig/kind/date/CRC…), code page switch |
| Extract | Here / smart / named folder / dialog, selection-only, overwrite/skip/rename, delete archive after success, pause/stop |
| Compress | zip, zipx (where feasible), 7z, tar, tgz, gz, xz, iso (where feasible), exe (SFX), level, password, split, per-name archive, test after, delete sources |
| Modify | Add/delete/rename when format allows; clear errors when not |
| Test | Integrity test |
| Settings | General / **associations (Bandizip-style checkbox grid)** / shell / extract / compress / view / security (temp) / misc / language; **Windows 기본 프로그램 설정** deep-link |
| Shell | Double-click policy, extract/compress shortcuts, submenu, DnD add-to-zip; encrypt/decrypt shortcuts |
| UX | Duplicate-file dialog, password prompt, progress+pause, optional tray minimize, low priority |
| File crypto | EasyCrypt-like: multi-file AES-256 encrypt/decrypt, progress, optional email-attach after encrypt (no ads) |

### Accepted extras (user pick 2026-05-13)

| # | Feature | Notes |
|---|---------|--------|
| 1 | Portable mode default | Settings/recents beside exe when portable marker present |
| 2 | Batch queue | Multiple archives queued; one progress UI |
| 3 | Smart rename on conflict | Rules e.g. `(2)` or `_yyyyMMdd` |
| 4 | Dark mode | Follow system theme; no decorative chrome |
| 5 | Full keyboard map | Bandizip-like shortcuts + user remap |
| 6 | Extract destination presets | Pin frequent paths; “extract to new folder” |
| 7 | Compress profiles | One-click e.g. “mail 25MB split zip”, “max 7z” |
| 8 | alz / egg read | Korean legacy; separate backend if 7z insufficient |
| 9 | Simple in-app preview | Image/doc peek without installing viewers |
| 10 | Hash display | Selected file SHA-256 (and friends) |
| 11 | Extract and open | Open Explorer/default app after extract |
| 12 | Minimal shell presets | Compact right-click / Send To style presets |
| 13 | Association repair | One-click restore file associations |
| 14 | Executable warn | Confirm before extract/run `.exe/.js/...` |
| 15 | Zip-slip guard | Block `../` path escape (**security baseline**) |
| 16 | Temp auto-clean | Wipe preview/temp leftovers |
| 18 | winget / scoop | Package after first releasable build |
| 19 | Ad-free auto-update | GitHub Releases only; **default OFF** |

### Explicitly out

- Master-password vault (optional local recent-password list later only)
- HoneyView / BandiView / other viewer install or store prompts
- Store-specific uninstall flows
- Promotional chrome on update notifications (update check itself is optional and ad-free)
- User-facing CLI (#17 rejected)
- Cloning EasyCrypt adware, trademarks, or proprietary `.ezc` wire format **unless** user later requires read-compat (see below)

### EasyCrypt-like module (approved direction)

Reference: EasyCrypt 2.x UX (AES-256 file encrypt, shell encrypt/decrypt, multi-file, email send, `.ezc` output). Rucha does **not** bundle EasyCrypt and ships **no ads**.

**In scope (equivalent UX, open format):**
- Encrypt selected file(s) → password → output encrypted container (proposed ext: `.renc` or similar)
- Decrypt container → restore original name/bytes
- Shell: Encrypt / Decrypt; double-click decrypt prompt
- Progress + optional low priority; optional delete source after successful encrypt (explicit confirm)
- Optional “attach to mail” after encrypt via default MAPI client
- Crypto: AES-256-GCM (or AES-256-CTR + HMAC); passphrase via strong KDF (e.g. Argon2id or PBKDF2-HMAC-SHA512 with high iterations); format documented in-repo

**Format decision (user: B, 2026-05-13): `.ezc` read compat required**

| Direction | Detail |
|-----------|--------|
| **Must** | Decrypt EasyCrypt **2.x** `.ezc` files users already have (password prompt → restore original) |
| **Must** | Encrypt path for *new* files: prefer documented open `.renc` **and/or** write `.ezc` if format fully understood and legal to interoperate |
| **Spike first** | Phase 9a: reverse-engineer / document EasyCrypt 2.x container (magic, KDF, AES mode, AAD, multi-file layout) on sample files; write format notes under `docs/` |
| **Fallback** | If `.ezc` write is unsafe/unclear: **read `.ezc` + write `.renc` only**, UI states “opens EasyCrypt 2.x; new encrypts use Rucha format” |
| **Non-goal** | Password recovery; supporting abandoned EasyCrypt 1.x (vendor already broke compat) unless samples prove trivial |
| **Legal/ethics** | Interop for user-owned ciphertext only; no bundling EasyCrypt binaries; no adware |

## Supported formats & file associations

Reference UI: Bandizip **환경 설정 → 파일 연결** (grouped checkboxes + 필수/전부/없음 + 지금 적용 + **Windows 기본 프로그램 설정** link). Rucha ships the same *workflow*, not Bandizip assets.

### Capability matrix (engine = bundled 7-Zip 26.x unless noted)

| Group | Extensions | Extract (read) | Create (write) | Associate |
|-------|------------|----------------|----------------|-----------|
| Archive | `.zip` `.zipx` `.7z` `.rar` `.001` (split) `.cab` `.arj` `.lha` `.lzh` `.zpaq` `.zstd`/`.zst` `.br` `.pea` (best-effort) | Yes via 7z where format supported | **v1 write focus:** `.zip` `.7z` (+ split/SFX later); others create = no or later | Yes (user checkbox) |
| Korean legacy | `.alz` `.egg` | Phase 10 / extra backend if 7z insufficient | No | Yes when readable |
| UNIX | `.tar` `.gz` `.tgz` `.bz` `.bz2` `.tbz` `.tbz2` `.xz` `.txz` `.lzma` `.tlz` `.lz` `.z` `.lz4` (+ uu/uue/xxe best-effort) | Yes via 7z | `.tar` `.tgz` `.gz` `.xz` when exposed in compress UI | Yes |
| App bundles | `.jar` `.war` `.apk` `.ipa` `.xpi` `.deb` `.asar` | Yes (zip-like / 7z) | Treat as zip where safe; not primary | Yes |
| Disc images | `.iso` `.img` `.isz` `.udf` `.wim` `.bin` `.i00` | Yes via 7z where supported | `.iso` later / limited | Yes (optional; IMG often unchecked by default) |
| Rucha crypto | `.renc` (open) + `.ezc` (EasyCrypt 2.x decrypt) | Crypto module (Phase 9) | `.renc` (+ `.ezc` if spike allows write) | Yes |
| Bandizip-only / niche | `.bh` `.pma` `.ace` `.arc` `.aes` (as in Bandizip list) | Associate only if 7z opens; else show “미지원” and leave unchecked by default | No | Optional checkbox, disabled or warn if unsupported |

**Essential preset (필수 파일 선택):** `.zip` `.7z` `.rar` `.tar` `.gz` `.tgz` `.xz` `.iso` + `.renc`/`.ezc` when crypto ships.

### Associations settings UI (required)

Mirror Bandizip layout in Rucha settings:

1. Left nav includes **파일 연결**
2. Title: 파일 연결 확장자 목록
3. Groups with multi-column checkboxes (압축 / UNIX / 기타 / CD·DVD / Rucha 암호화)
4. Buttons: **필수 파일 선택** / **전부 선택** / **선택 안 함** / **지금 적용**
5. Link: **Windows 기본 프로그램 설정** → open OS UI (`ms-settings:defaultapps` on Win10/11, fallback to classic Default Programs / `Computer\HKEY...` helper as needed)
6. Apply writes Rucha ProgIDs + optional “set as default” prompts per Windows rules (Win10+ often requires Settings UI — deep-link is mandatory even when silent assign is limited)

No ads on this page. No icon-pack store link.

## Ad-zero policy (hard rules)

- No ad slots in UI, settings, shell menus, progress, or About
- Network only for user-enabled functional needs (e.g. update check). No ads, stats, or recommendation URLs
- Do not port Bandizip `config.ini` promo URLs (HoneyView, BandiView, store)
- About = version, 7-Zip LGPL notice, repo link only. No buy/sponsor buttons
- Review gate: every new external URL must be checked for promo

## Lightness principles

Bandizip is already light. Rucha wins by **removing weight Bandizip still carries** (ads, web hosts, eager work) while keeping workflows.

1. Cold start: sync-load settings + recents only → empty window/drop zone. No network/WebView init
2. Lazy-load `7z.dll` on first archive operation
3. Prefer .NET 8 Native AOT + trim; if WinForms AOT blocks, use lean framework-dependent folder publish (avoid bloated self-contained unless required)
4. Ban WebView2 / CEF / Electron
5. Defaults: auto-update polling OFF, tray resident OFF
6. Thin shell extension: menus delegate; work runs in main exe
7. Ship UI exe + `7z.dll` (+ license); default locales ko/en only
8. Measurement gate after Phase 2: compare cold start and idle RSS vs Bandizip on same PC; if heavier, cut startup path before adding features

## Stack (decided)

| Layer | Choice | Why |
|-------|--------|-----|
| UI | .NET 8 + WinForms | Native feel, no web runtime, AOT/trim candidate |
| Engine | 7-Zip `7z.dll` (LGPL) + thin C# wrapper | Format breadth, split, SFX; lazy load |
| Settings | JSON (`%AppData%\RuchaZip\settings.json`; portable beside exe) | Small cold-start IO |
| Shell | Thin COM shell extension → `Rucha.App` | Keep Explorer process lean |
| Packaging | `dotnet publish` / AOT first + portable folder | No installer ads or bundled junk |

Rejected: Python/tkinter and Electron for this scope.

## Architecture

```mermaid
flowchart LR
  subgraph ui [WinForms UI]
    MainView[ArchiveViewer]
    CompressDlg[CompressDialog]
    ExtractDlg[ExtractDialog]
    SettingsDlg[SettingsDialog]
  end
  subgraph core [Rucha.Core]
    Session[ArchiveSession]
    Jobs[JobQueue]
    Policy[ExtractPolicy]
  end
  subgraph engine [Rucha.Engine]
    SevenZip[SevenZipBackend]
  end
  subgraph shell [Rucha.Shell]
    ContextMenu[ContextMenu]
  end
  MainView --> Session
  CompressDlg --> Jobs
  ExtractDlg --> Jobs
  ContextMenu --> Jobs
  Session --> SevenZip
  Jobs --> SevenZip
  SettingsDlg --> Policy
```

### Core types

- `ArchiveSession` — open handle, listing, code page, password state
- `ArchiveEntry` — path, sizes, time, CRC, attributes
- `Job` (`ExtractJob` / `CompressJob` / `TestJob` / `ModifyJob`) — progress, Pause/Cancel
- `ExtractMode` — `Here` | `Smart` | `NamedFolder` | `Custom`
- `OverwritePolicy` — `Ask` | `Overwrite` | `Skip` | `Rename`

### Target tree (implementation later)

```
rucha_zip/
  src/Rucha.App/
  src/Rucha.Core/
  src/Rucha.Engine/
  src/Rucha.Shell/
  native/7z/
  docs/superpowers/specs/
  README.md
```

## UI skeleton

1. Main: toolbar (open/extract/new/test/settings) + tree + list + status
2. Start screen: recents + drop zone (F6)
3. Extract dialog: destination, all/selected, named subfolder, delete after success
4. Compress dialog: file list, format, split, method, password, per-name, advanced (solid/encrypt names/threads)
5. Progress: name, speed, %, pause/stop; optional tray completion
6. Settings tabs mapped 1:1 to Bandizip setting groups as a checklist

Visual tone: dense utility UI, minimal chrome. Brand **Rucha** as the primary window/start-screen signal.

## Implementation phases

| Phase | Deliverable | Done when |
|-------|-------------|-----------|
| **0 Spec** | This document + README in git | Pushed |
| **1 Engine smoke** | Core+Engine automated tests (no shipped CLI) list/x/a/t | zip/7z round-trip + password zip |
| **2 Viewer GUI** | Open, list, code page, extract dialog, progress | Daily extract works |
| **3 Compress GUI** | New archive, level, password, split, test | Daily zip/7z compress |
| **4 Settings** | settings.json tabs, recents, tray option | Settings survive restart |
| **5 Shell** | Context extract/compress, double-click policy | Explorer shortcuts work |
| **6 Polish** | SFX, modify, format limitation messaging | Remaining C-scope items |
| **7 Extras A** | #15 zip-slip, #14 exe warn, #1 portable, #2 batch, #7 profiles, #11 extract-open | Security + daily UX |
| **8 Extras B** | #3 rename rules, #4 dark, #5 hotkeys, #6 presets, #10 hash, #12/#13 shell/assoc, #16 temp clean | Comfort |
| **9a .ezc spike** | Document EasyCrypt 2.x `.ezc` layout from samples | Can decrypt known test `.ezc` or record blocker |
| **9b File crypto** | Decrypt `.ezc`; encrypt `.renc` and/or `.ezc` if spike OK; shell hooks | Multi-file round-trip + open existing `.ezc` |
| **10 Extras C** | #8 alz/egg, #9 preview, #18 winget/scoop, #19 GitHub update OFF-by-default | Heavier / packaging |
| **11 Release docs** | LICENSE notes for 7z + crypto format spec | Ready to distribute |

Stop after each phase for a manual smoke. Do not implement everything in one pass.

**Current repo state:** Viewer/compress/settings/HKCU shell/`.renc`/`.ezc` decrypt/SFX/split/add-delete/batch/dark/hotkeys/preview/text preview/hash/update-manual/ALZ·EGG UnEGG/presets/repair/portable/winget+scoop skeletons landed. COM in-proc shell DLL deferred. Winget/scoop SHA filled on GitHub release.

## Risks

- RAR write / proprietary formats: read-only or explicit unsupported
- Shell extension stability: start with minimal menus; prefer out-of-proc work
- ZIP Korean code pages: manual + auto switch required
- LGPL `7z.dll`: dynamic link + license notice
- Scope creep from extras 1–19: keep phase gates; ship security (#15) before polish
- EasyCrypt `.ezc` compat (required): proprietary; spike may fail or only get read support — schedule 9a before promising write

## Success criteria

- Replace Bandizip for: smart extract from Explorer, password zip/7z, browse+selective extract, persisted settings
- Replace EasyCrypt for daily use: open existing **2.x `.ezc`**, new encrypts ad-free (`.renc` and/or `.ezc` after spike)
- Ad path count = 0
- Cold start / idle RSS ≤ Bandizip on same machine, or documented gap with startup cuts planned

## Resume hint

Shipped through Phase 10 extras. Remaining optional: COM shell DLL, vendor `.ezc` golden fixtures, publish release hashes.

## Rejected

- User-facing CLI (#17)
