# EasyCrypt `.ezc` spike notes (Phase 9a)

Status: **blocked on samples** — EasyCrypt not installed on build machine.

## Goal

Decrypt EasyCrypt **2.x** `.ezc` files with user password.

## Next steps when samples available

1. Install EasyCrypt 2.4.x from vendor blog; verify SHA-256.
2. Encrypt known plaintext (`hello.txt`, password `test`) → capture `.ezc`.
3. Hex-dump header; identify magic, salt, KDF, AES mode, whether filename encrypted.
4. Document in this file; implement `EzcFile.Decrypt` behind feature flag.
5. If write-compatible: optional `.ezc` encrypt; else keep write as `.renc` only.

## Non-goals

- EasyCrypt 1.x
- Password recovery
- Bundling EasyCrypt adware binaries
