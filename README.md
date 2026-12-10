# Variant 23 · Encrypted file storage

A JavaScript website encrypts files locally with MAGENTA or RC5. An ASP.NET Core console server authenticates users and stores encrypted files in SQLite.

## Run on Windows

Install the .NET 10 SDK and the wasm-tools workload. From the repository directory run these PowerShell commands.

    dotnet workload install wasm-tools
    .\build.ps1
    dotnet dev-certs https --trust
    dotnet run --no-build -c Release --project src/Server -- --urls https://localhost:7183

Open https://localhost:7183 in Edge or Chrome. The first build restores SQLite and generates the browser runtime. The server creates its database under src/Server/data. Set DataDirectory to use a different directory.

## Defense walkthrough

1. Create an account with a password of at least eight characters.
2. Generate a key and keep the downloaded .key file. It contains 32 random bytes.
3. Select a file and a cipher profile. Upload the encrypted file. The list shows the stored path and ciphertext size.
4. Sign out and sign back in. Import the saved key and download the file. Compare the original and restored files with Get-FileHash.
5. Repeat with the other cipher, try a different key, then delete the file. Sign in as a second user to check ownership.

## Find a change

| Change | Entry point |
|---|---|
| Cipher rounds, subkeys, byte order | src/Crypto |
| Browser entry point for C# | src/Web/Program.cs |
| Profile selector, key file, envelope, worker | src/Server/wwwroot/js |
| Account rules, session lifetime | AccountEndpoints.cs and AccountStore.cs |
| File size and names | FilePolicy.cs |
| API routes and ownership | FileEndpoints.cs |
| Schema and persistence | Database.cs and FileStore.cs |
| Report layout | report/format.tex |

The browser derives separate encryption and authentication keys from the master key and a random salt. A worker runs CBC with a fresh IV, and the client verifies HMAC-SHA256 before decrypting. File names and stored sizes are visible to the server. These historical ciphers implement the course specification.

## Verify

    dotnet test tests/Crypto.Tests

After the release build, run node tests/verify-api.mjs for ownership, concurrency and restart checks. For the browser suite, install Node.js and Chrome, run npm ci and then node tests/verify-browser.mjs. Each suite launches a local server with a temporary database. It registers a disposable account, imports a downloaded key, verifies each supported profile byte for byte and deletes the test files.

Compile report/main.tex twice with XeLaTeX from report/. Set the official student details and repository URI in report/details.tex before printing.

