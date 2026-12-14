# Cryptography course project · Variant 23

This submission implements the “good” grade assignment. A JavaScript web client encrypts and decrypts files locally using student-written C# implementations of MAGENTA and RC5. An ASP.NET Core console application provides the authenticated HTTP API and stores encrypted files in SQLite.

[Explanatory note (PDF)](report/Курсовой_проект_по_криптографии_Седов_М.А._М8О-316БВ-24.pdf) · [LaTeX source](report/Курсовой_проект_по_криптографии_Седов_М.А._М8О-316БВ-24.tex)

## Run the application

On Windows, install the .NET 10 SDK. Run the following in PowerShell from the repository root. The workload and HTTPS certificate setup are needed once per development machine.

    dotnet workload install wasm-tools
    dotnet dev-certs https --trust
    .\build.ps1
    dotnet run --no-build -c Release --project src/Server -- --urls https://localhost:7183

Open https://localhost:7183 in Chrome or Edge. Create an account and generate a key file in the browser. The same key file is required to download and decrypt uploaded files after signing in again. The file list shows the path relative to the user's virtual root and the encrypted size in bytes. The plaintext limit is 16 MiB per file.

## Assignment coverage

| Task | Implementation | Source |
|---|---|---|
| 1. Two block ciphers | MAGENTA with 128-, 192- and 256-bit keys and RC5-32/12/16 implement a common single-block interface. | [Cipher library](src/Crypto) |
| 2. Console server | Registration with unique logins and hashed passwords, bearer-token sign-in, and owner-scoped list, upload, download and deletion. | [Server](src/Server) |
| 4. Interactive client | Browser forms, local key generation/import, asynchronous transfers, cancellation and error handling. A worker runs the C# cipher core through WebAssembly. | [Client modules](src/Server/wwwroot/js) and [C# entry point](src/Web/Program.cs) |

Each upload gets a random salt and IV. HKDF-SHA256 derives distinct encryption and authentication keys. The client verifies HMAC-SHA256 over the header and ciphertext before decryption. The server sees the display name and encrypted size. Its SQLite database is created under src/Server/data by default.

## Reproduce the checks

After building the application, run the commands below from the repository root. The API tests use Node.js 24 with node:sqlite. The browser suite also requires installed Chrome and the Playwright development dependency. Both suites start their own loopback server and use a temporary database.

    dotnet test tests/Crypto.Tests
    node tests/verify-api.mjs
    npm ci
    node tests/verify-browser.mjs

The cipher tests check published ciphertexts, all 256 entries of the MAGENTA substitution table and intermediate round values. RC5 examples come from Rivest's paper, appendix p. 12. The MAGENTA fixtures use the AES submission vectors reproduced in the [vector catalogue](https://hawkynt.github.io/Cipher/docs/algorithms/block-ciphers/magenta.html).

API tests cover registration races, expired tokens, ownership, size limits and persistence after restart. Browser tests cover all four profiles, wrong keys, altered headers, network loss, cancellation, and byte-for-byte recovery.

To rebuild the explanatory note, run XeLaTeX twice on Курсовой_проект_по_криптографии_Седов_М.А._М8О-316БВ-24.tex from the report directory with Times New Roman and Consolas installed.
