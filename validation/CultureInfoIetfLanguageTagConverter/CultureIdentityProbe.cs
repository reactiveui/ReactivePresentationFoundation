#:property PublishAot=false
using System.Globalization;
using System.Text.Json;
foreach (var tag in new[] { "", "EN-us", "fr", "fr-CA", "tr-TR", "zh-Hans", "zh-Hant", "und", "qaa", "zz", "en_US" })
{
    var first = CultureInfo.GetCultureInfoByIetfLanguageTag(tag);
    var second = CultureInfo.GetCultureInfoByIetfLanguageTag(tag);
    Console.WriteLine(JsonSerializer.Serialize(new { tag, referenceEqual = ReferenceEquals(first, second), valueEqual = first.Equals(second), first.Name, first.IetfLanguageTag, first.IsReadOnly, first.UseUserOverride }));
}
