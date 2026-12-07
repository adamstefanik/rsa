using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Windows;
using RsaCipher.Core.Model;
using RsaCipher.Core.Services;
using RsaCipher.Wpf.Common;

namespace RsaCipher.Wpf.ViewModels;

public class MainViewModel : ObservableObject
{
    // Hľadanie prvočísel s 500 ciframi trvá približne dve sekundy, viac by už okno zbytočne zdržovalo.
    private const int MaxPrimeDigits = 500;
    private const int MaxBitsPerChar = 32;
    private const int MaxCharsPerBlock = 1000;

    private const string KeyDetailsHint = "Press Generate keys to see p, q, n, φ(n), e and d here.";
    private const string LogHint = "Intermediate calculations of the last encryption or decryption appear here.";

    // Hodnoty y, X a Z určí vyučujúci na hodine, preto sú v okne ako polia.
    private string _primeDigitsText = "50";
    private string _bitsPerCharText = "8";
    private string _charsPerBlockText = "10";
    private string _parametersMessage = "";

    private string _encryptModulus = "";
    private string _encryptExponent = "";
    private string _decryptModulus = "";
    private string _decryptExponent = "";
    private string _keyMessage = "";
    private string _keyDetails = KeyDetailsHint;

    private bool _isDecryptMode;
    private string _inputText = "";
    private string _previewText = "";
    private string _resultText = "";
    private string _calculationLog = LogHint;
    private string _statusMessage = "Ready.";
    private bool _isGenerating;

    // Výsledky kontroly vstupov, prepočítajú sa pri každej zmene v Refresh().
    private bool _digitsValid;
    private bool _bitsValid;
    private bool _charsValid;
    private int _primeDigits;
    private int _bitsPerChar;
    private int _charsPerBlock;
    private PublicKey? _publicKey;
    private PrivateKey? _privateKey;
    private string _filteredInput = "";
    private IReadOnlyList<BigInteger>? _inputBlocks;

    public MainViewModel()
    {
        GenerateKeysCommand = new AsyncRelayCommand(GenerateKeysAsync, () => _digitsValid && !_isGenerating);
        RunCommand = new RelayCommand(_ => Run(), _ => !_isGenerating && (IsDecryptMode ? CanDecrypt : CanEncrypt));
        ClearCommand = new RelayCommand(_ => Clear(), _ => !_isGenerating);
        CopyResultCommand = new RelayCommand(_ => CopyResult(), _ => ResultText != "");
        UseResultAsInputCommand = new RelayCommand(_ => UseResultAsInput(), _ => ResultText != "" && !_isGenerating);

        Refresh();
    }

    public AsyncRelayCommand GenerateKeysCommand { get; }
    public RelayCommand RunCommand { get; }
    public RelayCommand ClearCommand { get; }
    public RelayCommand CopyResultCommand { get; }
    public RelayCommand UseResultAsInputCommand { get; }

    public string PrimeDigitsText
    {
        get => _primeDigitsText;
        set
        {
            if (SetProperty(ref _primeDigitsText, value))
            {
                Refresh();
            }
        }
    }

    public string BitsPerCharText
    {
        get => _bitsPerCharText;
        set
        {
            if (SetProperty(ref _bitsPerCharText, value))
            {
                Refresh();
            }
        }
    }

    public string CharsPerBlockText
    {
        get => _charsPerBlockText;
        set
        {
            if (SetProperty(ref _charsPerBlockText, value))
            {
                Refresh();
            }
        }
    }

    public string ParametersMessage
    {
        get => _parametersMessage;
        private set => SetProperty(ref _parametersMessage, value);
    }

    public string EncryptModulus
    {
        get => _encryptModulus;
        set
        {
            if (SetProperty(ref _encryptModulus, value))
            {
                Refresh();
            }
        }
    }

    public string EncryptExponent
    {
        get => _encryptExponent;
        set
        {
            if (SetProperty(ref _encryptExponent, value))
            {
                Refresh();
            }
        }
    }

    public string DecryptModulus
    {
        get => _decryptModulus;
        set
        {
            if (SetProperty(ref _decryptModulus, value))
            {
                Refresh();
            }
        }
    }

    public string DecryptExponent
    {
        get => _decryptExponent;
        set
        {
            if (SetProperty(ref _decryptExponent, value))
            {
                Refresh();
            }
        }
    }

    public string KeyMessage
    {
        get => _keyMessage;
        private set => SetProperty(ref _keyMessage, value);
    }

    public string KeyDetails
    {
        get => _keyDetails;
        private set => SetProperty(ref _keyDetails, value);
    }

    public bool IsDecryptMode
    {
        get => _isDecryptMode;
        set
        {
            if (SetProperty(ref _isDecryptMode, value))
            {
                OnPropertyChanged(nameof(IsEncryptMode));
                OnPropertyChanged(nameof(RunButtonText));
                OnPropertyChanged(nameof(InputLabel));
                OnPropertyChanged(nameof(PreviewLabel));
                OnPropertyChanged(nameof(ResultLabel));
                Refresh();
            }
        }
    }

    public bool IsEncryptMode
    {
        get => !IsDecryptMode;
        set => IsDecryptMode = !value;
    }

    public string RunButtonText => IsDecryptMode ? "_Decrypt" : "_Encrypt";

    public string InputLabel => IsDecryptMode
        ? "Ciphertext blocks to decrypt (whole numbers separated by spaces or new lines):"
        : "Plaintext to encrypt:";

    public string PreviewLabel => IsDecryptMode ? "Blocks read:" : "Filtered text (printable ASCII only):";

    public string ResultLabel => IsDecryptMode ? "Decrypted text" : "Ciphertext blocks (one block per line)";

    public string InputText
    {
        get => _inputText;
        set
        {
            if (SetProperty(ref _inputText, value))
            {
                Refresh();
            }
        }
    }

    public string PreviewText
    {
        get => _previewText;
        private set => SetProperty(ref _previewText, value);
    }

    public string ResultText
    {
        get => _resultText;
        private set
        {
            if (SetProperty(ref _resultText, value))
            {
                CopyResultCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string CalculationLog
    {
        get => _calculationLog;
        private set => SetProperty(ref _calculationLog, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>Kým sa generujú kľúče, vstupy v ľavej časti okna sú zamknuté.</summary>
    public bool IsIdle => !_isGenerating;

    private bool IsGenerating
    {
        get => _isGenerating;
        set
        {
            if (SetProperty(ref _isGenerating, value))
            {
                OnPropertyChanged(nameof(IsIdle));
                RunCommand.RaiseCanExecuteChanged();
            }
        }
    }

    private bool CanEncrypt =>
        _bitsValid && _charsValid && _publicKey != null && _filteredInput.Length > 0
        && _charsPerBlock <= TextEncoder.MaxCharsPerBlock(_publicKey.N, _bitsPerChar);

    private bool CanDecrypt => _bitsValid && _privateKey != null && _inputBlocks is { Count: > 0 };

    // Prečíta všetky vstupy, vypočíta hlásenia a povolí alebo zakáže tlačidlá.
    private void Refresh()
    {
        _digitsValid = TryParseInt(PrimeDigitsText, KeyGenerator.MinPrimeDigits, MaxPrimeDigits, out _primeDigits);
        _bitsValid = TryParseInt(BitsPerCharText, TextEncoder.MinBitsPerChar, MaxBitsPerChar, out _bitsPerChar);
        _charsValid = TryParseInt(CharsPerBlockText, 1, MaxCharsPerBlock, out _charsPerBlock);

        string? publicKeyError = ReadKey(EncryptModulus, EncryptExponent, "e", out BigInteger publicN, out BigInteger e);
        _publicKey = publicKeyError == null ? new PublicKey(publicN, e) : null;

        string? privateKeyError = ReadKey(DecryptModulus, DecryptExponent, "d", out BigInteger privateN, out BigInteger d);
        _privateKey = privateKeyError == null ? new PrivateKey(privateN, d) : null;

        UpdateInput();
        KeyMessage = IsDecryptMode
            ? BuildKeyMessage(DecryptModulus, DecryptExponent, privateKeyError, _privateKey?.N)
            : BuildKeyMessage(EncryptModulus, EncryptExponent, publicKeyError, _publicKey?.N);
        ParametersMessage = BuildParametersMessage();

        RunCommand.RaiseCanExecuteChanged();
        GenerateKeysCommand.RaiseCanExecuteChanged();
    }

    // V režime šifrovania sa text filtruje, v režime dešifrovania sa čítajú čísla blokov.
    private void UpdateInput()
    {
        if (!IsDecryptMode)
        {
            _filteredInput = TextFilter.Filter(InputText);
            PreviewText = _filteredInput;
            return;
        }

        try
        {
            _inputBlocks = BlockFormatter.Parse(InputText);
            PreviewText = _inputBlocks.Count == 0 ? "No blocks yet." : $"{_inputBlocks.Count} block(s) read.";
        }
        catch (FormatException ex)
        {
            _inputBlocks = null;
            PreviewText = "Error: " + ex.Message;
        }
    }

    private static bool TryParseInt(string text, int min, int max, out int value)
    {
        return int.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out value)
            && value >= min && value <= max;
    }

    // Vráti chybu alebo null, keď sú obe časti kľúča v poriadku (1 < exponent < n).
    private static string? ReadKey(string modulusText, string exponentText, string exponentName, out BigInteger n, out BigInteger exponent)
    {
        exponent = BigInteger.Zero;
        if (!NumberParser.TryParse(modulusText, out n))
        {
            return "n must be a whole number (digits only).";
        }
        if (!NumberParser.TryParse(exponentText, out exponent))
        {
            return $"{exponentName} must be a whole number (digits only).";
        }
        if (n < 2 || exponent <= 1 || exponent >= n)
        {
            return $"{exponentName} must be greater than 1 and smaller than n.";
        }
        return null;
    }

    private static string BuildKeyMessage(string modulusText, string exponentText, string? error, BigInteger? n)
    {
        if (string.IsNullOrWhiteSpace(modulusText) && string.IsNullOrWhiteSpace(exponentText))
        {
            return "Generate the keys or type them in.";
        }
        return error != null ? "Error: " + error : $"Key is valid, n has {n!.Value.GetBitLength()} bits.";
    }

    private string BuildParametersMessage()
    {
        if (!_digitsValid)
        {
            return $"Error: prime digits (y) must be a whole number from {KeyGenerator.MinPrimeDigits} to {MaxPrimeDigits}.";
        }
        if (!_bitsValid)
        {
            return $"Error: bits per character (X) must be a whole number from {TextEncoder.MinBitsPerChar} to {MaxBitsPerChar}.";
        }
        if (IsDecryptMode)
        {
            return "Parameters are valid. Use the same X as for encryption.";
        }
        if (!_charsValid)
        {
            return $"Error: characters per block (Z) must be a whole number from 1 to {MaxCharsPerBlock}.";
        }
        if (_publicKey == null)
        {
            return "Parameters are valid.";
        }

        // Blok Z * X bitov musí byť menší než n, inak by sa po umocnení nedal jednoznačne dešifrovať.
        long modulusBits = _publicKey.N.GetBitLength();
        int maxChars = TextEncoder.MaxCharsPerBlock(_publicKey.N, _bitsPerChar);
        long blockBits = (long)_charsPerBlock * _bitsPerChar;

        if (maxChars == 0)
        {
            return $"Error: n has only {modulusBits} bits, too few for {_bitsPerChar} bits per character.";
        }
        if (_charsPerBlock > maxChars)
        {
            return $"Error: a block of Z x X = {blockBits} bits does not fit below n ({modulusBits} bits). Use Z up to {maxChars}.";
        }
        return $"A block has Z x X = {blockBits} bits, n has {modulusBits} bits (maximum Z = {maxChars}).";
    }

    private async Task GenerateKeysAsync()
    {
        IsGenerating = true;
        StatusMessage = $"Generating keys (primes with {_primeDigits} digits)...";

        // Progress si pamätá vlákno okna, takže hlásenia z pracovného vlákna sa doručia naň.
        var progress = new Progress<string>(message => StatusMessage = message);
        int digits = _primeDigits;

        try
        {
            RsaKeyPair pair = await Task.Run(() => KeyGenerator.Generate(digits, Random.Shared, progress));

            EncryptModulus = pair.N.ToString();
            EncryptExponent = pair.E.ToString();
            DecryptModulus = pair.N.ToString();
            DecryptExponent = pair.D.ToString();
            KeyDetails = TraceFormatter.Describe(pair);
            StatusMessage = $"Keys generated, n has {pair.N.GetBitLength()} bits.";
        }
        finally
        {
            IsGenerating = false;
        }
    }

    private void Run()
    {
        try
        {
            if (IsDecryptMode)
            {
                DecryptionResult result = RsaCipherService.Decrypt(_inputBlocks!, _privateKey!, _bitsPerChar);
                ResultText = result.Text;
                CalculationLog = TraceFormatter.Describe(result);
                StatusMessage = $"Decrypted {result.CipherBlocks.Count} block(s) into {result.Text.Length} characters.";
            }
            else
            {
                EncryptionResult result = RsaCipherService.Encrypt(InputText, _publicKey!, _bitsPerChar, _charsPerBlock);
                ResultText = BlockFormatter.Format(result.CipherBlocks);
                CalculationLog = TraceFormatter.Describe(result);
                StatusMessage = $"Encrypted {result.Text.Length} characters into {result.CipherBlocks.Count} block(s).";
            }
        }
        catch (ArgumentException ex)
        {
            ResultText = "";
            CalculationLog = LogHint;
            StatusMessage = "Error: " + ex.Message;
        }
    }

    private void Clear()
    {
        InputText = "";
        ResultText = "";
        CalculationLog = LogHint;
        StatusMessage = "Ready.";
    }

    // Po šifrovaní sa bloky presunú do dešifrovania, po dešifrovaní text do šifrovania.
    private void UseResultAsInput()
    {
        string result = ResultText;

        IsDecryptMode = !IsDecryptMode;
        InputText = result;
        ResultText = "";
        CalculationLog = LogHint;
        StatusMessage = IsDecryptMode
            ? "Ciphertext moved to the input. Press Decrypt."
            : "Text moved to the input. Press Encrypt.";
    }

    private void CopyResult()
    {
        try
        {
            Clipboard.SetText(ResultText);
            StatusMessage = "Result copied to clipboard.";
        }
        catch (ExternalException)
        {
            // Schránku môže mať práve otvorenú iná aplikácia.
            StatusMessage = "Error: Clipboard is not available, try again.";
        }
    }
}
