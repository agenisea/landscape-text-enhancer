using System.Text.RegularExpressions;

namespace LandscapeTextEnhancer.Core;

public static partial class PiiDetector
{
    public record PiiScanResult(bool HasPii, List<string> TypesFound);

    public static PiiScanResult Scan(string text)
    {
        var types = new List<string>();

        try { if (EmailPattern().IsMatch(text)) types.Add("email"); } catch (RegexMatchTimeoutException) { types.Add("email"); }
        try { if (PhonePattern().IsMatch(text)) types.Add("phone"); } catch (RegexMatchTimeoutException) { types.Add("phone"); }
        try { if (SsnPattern().IsMatch(text)) types.Add("ssn"); } catch (RegexMatchTimeoutException) { types.Add("ssn"); }

        return new PiiScanResult(types.Count > 0, types);
    }

    [GeneratedRegex(@"[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}", RegexOptions.None, matchTimeoutMilliseconds: 100)]
    private static partial Regex EmailPattern();

    [GeneratedRegex(@"(\+?1[-.\s]?)?\(?\d{3}\)?[-.\s]?\d{3}[-.\s]?\d{4}", RegexOptions.None, matchTimeoutMilliseconds: 100)]
    private static partial Regex PhonePattern();

    [GeneratedRegex(@"\b\d{3}[-.\s]?\d{2}[-.\s]?\d{4}\b", RegexOptions.None, matchTimeoutMilliseconds: 100)]
    private static partial Regex SsnPattern();
}
