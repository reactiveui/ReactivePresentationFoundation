Scenarios.Verify();
Scenarios.Dump();

internal static class SR
{
    internal static string Animation_KeySpline_InvalidValue => Scenarios.OfficialDiagnostic(nameof(Animation_KeySpline_InvalidValue));
    internal static string Converter_ConvertFromNotSupported => Scenarios.OfficialDiagnostic(nameof(Converter_ConvertFromNotSupported));
    internal const string TokenizerHelperExtraDataEncountered = "Extra data encountered at position {0} while parsing '{1}'.";
    internal static string TokenizerHelperPrematureStringTermination => Scenarios.OfficialDiagnostic(nameof(TokenizerHelperPrematureStringTermination));
    internal const string TokenizerHelperMissingEndQuote = "Missing end quote encountered while parsing '{0}'.";
    internal static string TokenizerHelperEmptyToken => Scenarios.OfficialDiagnostic(nameof(TokenizerHelperEmptyToken));
    internal static string Format(string format, params object[] args) => string.Format(System.Globalization.CultureInfo.CurrentCulture, format, args);
}
