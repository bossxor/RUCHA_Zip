# Fixtures

## `hello.ezc`

CryptoAPI-shaped EasyCrypt 2.x header (`EZC\x02\x04\x04\x08`) sample.

- Password: `golden-password`
- Plaintext: `rucha-ezc-golden-v1`
- Generated with the same Windows CryptoAPI path Rucha uses for decrypt (`EzcFile.EncryptWithCryptoApi`).

Regenerate: `dotnet run --project tools/MakeEzcFixture`
