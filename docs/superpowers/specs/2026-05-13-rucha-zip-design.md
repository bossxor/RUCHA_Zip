# Rucha Zip Design

Date: 2026-05-13  
Status: Approved for phased implementation (Phase 0 only landed in repo)  
Working directory: `f:\AI\tool\rucha_zip`

## Summary

Windows desktop archive manager inspired by Bandizip’s daily workflows and lightness. Goal is feature parity for real use (viewer, extract, compress, settings, thin shell integration), with **zero ads** and a cold-start/idle footprint that aims to match or beat Bandizip on the same PC. Bandizip binaries, icons, skins, and copy are not reused.

## Goals

- Open → list/preview → extract/compress/modify in a native Windows GUI
- Explorer context-menu shortcuts that call the same engine
- Carry over Bandizip practical behaviors (smart extract, overwrite policies, code page, split, SFX, etc.)
- Stay as light as possible: no WebView, no promo network calls, lazy-load engine

## Non-goals

- Password recovery / cracking
- Copying Bandizip DLL, icons, skins, or trademarked UI text
- Product registration / paid locks
- **Any advertising**: banners, popups, sponsors, affiliate links, Coupang/store pushes, HoneyView/BandiView install prompts, promo on start/exit/update, “recommendation” telemetry
- Full AMSI malware UI in v1 (deferred)
- Advanced broken-archive repair tooling in v1 (CRC test is in scope)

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
| Settings | General / associations / shell / extract / compress / view / security (temp) / misc / language |
| Shell | Double-click policy, extract/compress shortcuts, submenu, DnD add-to-zip |
| UX | Duplicate-file dialog, password prompt, progress+pause, optional tray minimize, low priority |

### Explicitly out

- Master-password vault (optional local recent-password list later only)
- HoneyView / BandiView / other viewer install or store prompts
- Store-specific uninstall flows
- Promotional chrome on update notifications (update check itself is optional and ad-free)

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
| **1 Engine smoke** | Core+Engine console list/x/a/t | zip/7z round-trip + password zip |
| **2 Viewer GUI** | Open, list, code page, extract dialog, progress | Daily extract works |
| **3 Compress GUI** | New archive, level, password, split, test | Daily zip/7z compress |
| **4 Settings** | settings.json tabs, recents, tray option | Settings survive restart |
| **5 Shell** | Context extract/compress, double-click policy | Explorer shortcuts work |
| **6 Polish** | SFX, modify, format limitation messaging | Remaining C-scope items |
| **7 Release docs** | LICENSE notes for 7z, packaging notes | Ready to distribute |

Stop after each phase for a manual smoke. Do not implement everything in one pass.

**Current repo state:** Phase 0 only. Phases 1–7 deferred.

## Risks

- RAR write / proprietary formats: read-only or explicit unsupported
- Shell extension stability: start with minimal menus; prefer out-of-proc work
- ZIP Korean code pages: manual + auto switch required
- LGPL `7z.dll`: dynamic link + license notice

## Success criteria

- Replace Bandizip for: smart extract from Explorer, password zip/7z, browse+selective extract, persisted settings
- Ad path count = 0
- Cold start / idle RSS ≤ Bandizip on same machine, or documented gap with startup cuts planned

## Resume hint

Next session: start **Phase 1** (`Rucha.Core` + `Rucha.Engine` + console smoke against `7z.dll`).
