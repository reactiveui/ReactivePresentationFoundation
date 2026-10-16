using System.Globalization;
using System.Xml.Linq;
namespace MS.Internal.PresentationCore;
// Adapter supplies retained public resource values and a CurrentCulture SR.Format adapter.
internal static class SR
{
    private static readonly Dictionary<string,string> Values = XDocument.Load(Path.Combine(AppContext.BaseDirectory,"Strings.resx.txt")).Root!.Elements("data").ToDictionary(x => x.Attribute("name")!.Value, x => x.Element("value")!.Value);
    internal static string XmlLangGetCultureFailure => Values[nameof(XmlLangGetCultureFailure)];
    internal static string XmlLangGetSpecificCulture => Values[nameof(XmlLangGetSpecificCulture)];
    internal static string XmlLangMalformed => Values[nameof(XmlLangMalformed)];
    internal static string Enumerator_NotStarted => Values[nameof(Enumerator_NotStarted)];
    internal static string Enumerator_ReachedEnd => Values[nameof(Enumerator_ReachedEnd)];
    internal static string Format(string format, params object[] args) => string.Format(CultureInfo.CurrentCulture, format, args);
}
