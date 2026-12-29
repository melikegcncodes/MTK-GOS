using System.Text.RegularExpressions;
namespace MTKGOS.Application.AI;

public static partial class AdviceTextFormatter
{
    public static string ToPlainText(string text)
    {
        var plain = Heading().Replace(text.ReplaceLineEndings("\n"), "");
        plain = plain.Replace("**", "").Replace("__", "").Replace("```", "");
        return plain.Trim().ReplaceLineEndings("\r\n");
    }
    [GeneratedRegex(@"(?m)^\s{0,3}#{1,6}[ \t]+")]
    private static partial Regex Heading();
}
