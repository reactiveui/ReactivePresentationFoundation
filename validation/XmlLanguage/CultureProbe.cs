#:property TargetFramework=net10.0
#:property PublishAot=false
using System.Globalization;
foreach (var tag in new[] { "qaa", "b", "c", "d", "a", "x", "i", "zz", "zh-chs", "zh-cht", "i-klingon", "x-private", string.Join('-', Enumerable.Repeat("abcdefgh", 15)) })
{
    try { var culture = CultureInfo.GetCultureInfoByIetfLanguageTag(tag); Console.Write($"{tag}: {culture.Name} neutral={culture.IsNeutralCulture}; "); try {Console.WriteLine($"specific={CultureInfo.CreateSpecificCulture(culture.Name).Name}");} catch(Exception e) {Console.WriteLine(e.GetType().Name);} } catch(Exception e) {Console.WriteLine($"{tag}: {e.GetType().Name}");}
}
foreach (var tag in new[] { "", "und", "en", "en-us", "fr", "tr-tr", "zh-hant", "qaa", "i-klingon", "zz", "zh-chs" })
{
    var normalized = tag == "und" ? "" : tag;
    var first = CultureInfo.GetCultureInfoByIetfLanguageTag(normalized);
    var second = CultureInfo.GetCultureInfoByIetfLanguageTag(normalized);
    Console.WriteLine($"factory {tag}: same={ReferenceEquals(first, second)} names={first.Name}/{second.Name}");
}
