using System.Globalization;
using System.Text.Json;
using System.Windows.Markup;
Console.WriteLine(JsonSerializer.Serialize(new { scope="Supplementary original public WPF v10.0.0 C# compiled with a resource/SR.Format adapter; Linux ICU; not native Microsoft WPF runtime parity" }));
foreach(var tag in new[]{"", "und", "en", "en-US", "zh-chs", "i-klingon", "qaa", "x-private", "a", string.Join('-',Enumerable.Repeat("abcdefgh",15))})
{
    var language=XmlLanguage.GetLanguage(tag);
    string equivalent, specific;
    try { equivalent=language.GetEquivalentCulture().Name; } catch(Exception error) { equivalent=error.GetType().Name+":"+error.Message+":"+error.InnerException?.GetType().Name; }
    try { specific=language.GetSpecificCulture().Name; } catch(Exception error) { specific=error.GetType().Name+":"+error.Message+":"+error.InnerException?.GetType().Name; }
    Console.WriteLine(JsonSerializer.Serialize(new { tag, language.IetfLanguageTag, equivalent, specific, cached=ReferenceEquals(language,XmlLanguage.GetLanguage(tag.ToUpperInvariant())) }));
}
var prior=CultureInfo.CurrentCulture;
try
{
    var culture=new FormattingCulture(); CultureInfo.CurrentCulture=culture;
    _=XmlLanguage.GetLanguage("de-at").GetEquivalentCulture(); _=XmlLanguage.GetLanguage("de").GetSpecificCulture();
    Console.WriteLine(JsonSerializer.Serialize(new { successfulResolutionFormatCalls=culture.FormatCalls }));
    foreach(var mode in new[]{"malformed","equivalent","specific"})
    {
        try { if(mode=="malformed") XmlLanguage.GetLanguage("en_qq"); else if(mode=="equivalent") XmlLanguage.GetLanguage("i").GetEquivalentCulture(); else XmlLanguage.GetLanguage("x-private").GetSpecificCulture(); }
        catch(Exception error) { Console.WriteLine(JsonSerializer.Serialize(new { mode, error=error.GetType().Name, error.Message, inner=error.InnerException?.GetType().Name })); }
    }
    try { XmlLanguage.GetLanguage("b").GetEquivalentCulture(); } catch(InvalidOperationException) { }
    var beforeSpecific=culture.FormatCalls;
    try { XmlLanguage.GetLanguage("b").GetSpecificCulture(); } catch(InvalidOperationException error) { Console.WriteLine(JsonSerializer.Serialize(new { mode="specific-after-equivalent-failed", error.Message, formatCalls=culture.FormatCalls-beforeSpecific })); }
    try { XmlLanguage.GetLanguage("d").GetSpecificCulture(); } catch(InvalidOperationException error) { Console.WriteLine(JsonSerializer.Serialize(new { mode="specific-only", error.Message, inner=error.InnerException?.GetType().Name })); }
}
finally { CultureInfo.CurrentCulture=prior; }
sealed class FormattingCulture : CultureInfo, ICustomFormatter
{
    internal FormattingCulture() : base("en-US") { }
    internal int FormatCalls { get; private set; }
    public override object GetFormat(Type formatType) => formatType==typeof(ICustomFormatter)?this:base.GetFormat(formatType);
    public string Format(string format, object arg, IFormatProvider provider) { FormatCalls++; return "["+arg+"]"; }
}
