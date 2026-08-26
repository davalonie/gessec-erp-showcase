namespace Centralita.Shared.Validation;

public static class SpanishIdentityValidator
{
    private const string Letters = "TRWAGMYFPDXBNJZSQVHLCKE";

    public static bool IsValidDniOrNie(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        string normalized = value.Replace(" ", string.Empty).Replace("-", string.Empty).ToUpperInvariant();
        if (normalized.Length != 9 || !char.IsLetter(normalized[8])) return false;
        string digits = normalized[0] switch
        {
            'X' => "0" + normalized[1..8],
            'Y' => "1" + normalized[1..8],
            'Z' => "2" + normalized[1..8],
            _ => normalized[..8]
        };
        return digits.All(char.IsDigit) && normalized[8] == Letters[int.Parse(digits) % 23];
    }
}
