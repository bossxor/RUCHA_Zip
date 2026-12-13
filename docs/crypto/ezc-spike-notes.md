# EasyCrypt `.ezc` (Phase 9a)

Status: **reader shipped** (`EzcFile`) — validate against vendor-made samples when available.

## Header (EasyCrypt 2.4.4.8 / EasyCryptEx)

7-byte WriteFile:

| Offset | Bytes | Meaning |
|--------|-------|---------|
| 0–2 | `45 5A 43` | ASCII `EZC` |
| 3 | `02` | major/container version |
| 4–5 | `04 04` | product minor markers (2.4.4.x) |
| 6 | `08` | build nibble / sub-version |

Remainder = ciphertext (CryptoAPI `CryptEncrypt` output).

## Crypto path

- Provider: `PROV_RSA_AES`
- Hash: `CALG_SHA_512` over **UTF-16LE** password (`CryptHashData`)
- Key: `CryptDeriveKey` → `CALG_AES_256`
- Mode: CBC, IV typically zeros unless `CryptSetKeyParam(KP_IV)` set
- Decrypt: `CryptDecrypt` final=TRUE

Rucha calls the same CryptoAPI sequence first; managed AES + truncated SHA-512 is fallback only.

## Original filename

`.ezc` strips trailing `.ezc` for output name (EasyCrypt keeps original basename before `.ezc`).

## Samples

Place vendor-encrypted fixtures under `tools/easycrypt/samples/` (gitignored binaries OK). Frida hook: `tools/easycrypt/frida_hook_encrypt.js`.

## Non-goals

- EasyCrypt 1.x
- Password recovery
- Bundling EasyCrypt adware
- Writing `.ezc` (write path remains `.renc`)
