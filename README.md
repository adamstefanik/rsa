![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?style=flat)
![C#](https://img.shields.io/badge/C%23-12-239120?style=flat)
![WPF](https://img.shields.io/badge/UI-WPF-0078D4?style=flat)
![xUnit](https://img.shields.io/badge/tests-xUnit-5E1F87?style=flat)

# RSA Cipher

A Windows desktop application that generates RSA keys and encrypts and decrypts ASCII text block by block. Course project for Applied Cryptography (AP3KR).

## Features

**Key generation**

- Two different random primes p and q, each with exactly y decimal digits. Candidates are random odd numbers from 10^(y-1) to 10^y - 1, filtered by trial division and tested with the Miller-Rabin test.
- n = p * q and phi(n) = (p - 1)(q - 1).
- Public exponent e is 65537 when it is coprime with phi(n), otherwise a random number 1 < e < phi(n) with gcd(e, phi(n)) = 1.
- Private exponent d = e^-1 mod phi(n), computed with the extended Euclidean algorithm. The check e * d mod phi(n) = 1 is shown.
- Public key (n, e), private key (n, d).

**Text to numbers**

- The text is case sensitive ASCII. Diacritics are removed, a tab or a new line becomes a space and everything outside printable ASCII (32 to 126) is dropped.
- Every character is written with exactly X bits, padded with zeros from the left. Z characters form one block, their bits are joined and read as one decimal number. The last block can be shorter.
- Back: the binary form of the number is padded with zeros from the left to a multiple of X and cut into groups of X bits. Each group is one character, so the length of the last block does not have to be stored.
- A block must stay below n, so Z * X has to be smaller than the bit length of n. The window shows the largest allowed Z.

**Encryption and decryption**

- c = m^e mod n and m = c^d mod n for every block, computed with `BigInteger.ModPow`.
- The five functions of the assignment: `KeyGenerator.Generate`, `TextEncoder.TextToBlocks`, `RsaCipherService.EncryptBlocks`, `RsaCipherService.DecryptBlocks` and `TextEncoder.BlocksToText`. Encryption and decryption are independent of each other.
- Known limitations: this is textbook RSA without padding, so the same block always gives the same ciphertext. Random numbers come from `System.Random`, as the assignment asks. The application is for learning, not for real data.

**User interface**

- The parameters y, X and Z are text fields with checks and messages, because their values are chosen in class.
- Keys are generated in the background, the status line shows the progress.
- Separate editable fields for the encryption key (n, e) and the decryption key (n, d). The key that the current mode does not use is disabled.
- Switch between encryption and decryption. The ciphertext is shown as numbers, one block per line. Decryption reads blocks separated by spaces, commas or new lines.
- Key pair listing with p, q, n, phi(n), e, d and the checks.
- Calculation steps for every block: characters, codes and bits, m and c when encrypting, binary form, padding and characters when decrypting.
- Copy the result, clear the fields, or move the result to the input and switch the mode.

## Tech Stack

- **C# 12 / .NET 8** - cipher logic on `System.Numerics.BigInteger`, no third-party packages
- **WPF** - user interface with a hand-written MVVM layer
- **xUnit** - unit and round-trip tests

## Requirements

- .NET 8 SDK (8.0.402 or a newer 8.0 release)
- Windows to run the application. Building and testing also work on macOS.

## Getting Started

1. Build the solution:
   ```bash
   dotnet build RsaCipher.sln
   ```
2. Run the tests:
   ```bash
   dotnet test tests/RsaCipher.Tests
   ```
3. Run the application (Windows only):
   ```bash
   dotnet run --project src/RsaCipher.Wpf
   ```

## Project Structure

```
rsa/
├── src/
│   ├── RsaCipher.Core/
│   │   ├── Model/        # Keys, key pair, encryption and decryption results
│   │   └── Services/     # Key and prime generation, text encoding, RSA, number formatting
│   └── RsaCipher.Wpf/
│       ├── Common/       # ObservableObject, RelayCommand, AsyncRelayCommand
│       ├── ViewModels/   # Window state and commands
│       └── Views/        # Main window
├── tests/
│   └── RsaCipher.Tests/
└── RsaCipher.sln
```

---

Made with care by <a href="https://github.com/adamstefanik">Adam Samuel Štefánik</a>.
