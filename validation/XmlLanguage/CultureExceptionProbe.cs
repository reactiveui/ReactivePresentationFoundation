#:property TargetFramework=net10.0
#:property PublishAot=false
using System.Globalization;
var samples = CultureInfo.GetCultures(CultureTypes.AllCultures).Select(c => c.Name).Concat(new[] {"root", "iv", "und", "qaa", "zz", "en-zz", "zh-latn", "x-private", "i-default", "en-001", "en-u-ca", "en-419", "abcd-efgh"}).Concat(Enumerable.Range('a',26).Select(c => ((char)c).ToString())).Concat(Enumerable.Range(0, 26 * 26).Select(n => $"{(char)('a' + n / 26)}{(char)('a' + n % 26)}"));
var failures=new List<string>();var neutral=0;
foreach(var tag in samples.Distinct())
{
    CultureInfo culture;
    try { culture=CultureInfo.GetCultureInfoByIetfLanguageTag(tag); } catch(ArgumentException) {continue;}
    if(!culture.IsNeutralCulture)continue;
    neutral++;
    try { var specific=CultureInfo.CreateSpecificCulture(culture.Name); _=CultureInfo.GetCultureInfoByIetfLanguageTag(specific.IetfLanguageTag); }
    catch(ArgumentException e) { failures.Add(tag+": "+e.ToString()); }
}
Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new {platform="Linux ICU", neutralCultures=neutral, specificCultureFailures=failures}));
