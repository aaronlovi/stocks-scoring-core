namespace InnoAndLogic.Scoring.Rules.Common;

/// <summary>ISO 4217 currency codes, as the input contract and the FX package use them.</summary>
public static class CurrencyCode {
    /// <summary>True for three ASCII upper-case letters, such as <c>CAD</c>; false for null, lower case or any other length.</summary>
    public static bool IsValid(string? code) {
        if (code is null || code.Length != 3)
            return false;
        foreach (char letter in code) {
            if (letter < 'A' || letter > 'Z')
                return false;
        }
        return true;
    }
}
