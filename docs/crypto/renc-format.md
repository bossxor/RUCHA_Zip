# `.renc` format (Rucha encrypted file)

Version 1. Open format for new encrypts. EasyCrypt `.ezc` is separate (Phase 9a).

## Layout (big-endian lengths)

| Field | Size | Notes |
|-------|------|-------|
| Magic | 4 | `RENC` |
| Version | 1 | `0x01` |
| PBKDF2 iterations | 4 | uint32 BE (default 210000) |
| Salt | 16 | random |
| Nonce | 12 | AES-GCM nonce |
| Name length | 2 | uint16 BE |
| Original file name | N | UTF-8 |
| Ciphertext | … | AES-256-GCM |
| Tag | 16 | GCM tag |

- KDF: PBKDF2-HMAC-SHA512 → 32-byte key  
- AAD: original file name bytes  
- No password recovery
