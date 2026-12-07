namespace Course.Server;

public static class FilePolicy
{
    public const int MaxPlaintext = 16 * 1024 * 1024;
    public const int MaxEnvelope = MaxPlaintext + 22 + 16 + 16 + 32;

    public static bool ValidName(string name) => name.Length is > 0 and <= 200
        && name == name.Trim() && name is not "." and not ".."
        && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0
        && !name.Contains('/') && !name.Contains('\\') && !name.Any(char.IsControl);
}
