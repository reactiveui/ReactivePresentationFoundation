using System;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Text.Json;
using System.Windows;
var converter = new CultureInfoIetfLanguageTagConverter();
foreach (var tag in new[] { "", "EN-us", "fr", "zh-Hans", "zh-CHS", "zh-CHT", "und", "en_US", " en", "en ", "invalid!", "en--us" })
{
    try
    {
        var culture = (CultureInfo)converter.ConvertFrom(null, null, tag);
        var descriptor = (InstanceDescriptor)converter.ConvertTo(null, null, culture, typeof(InstanceDescriptor));
        Console.WriteLine(JsonSerializer.Serialize(new { scope = "public MIT source guidance, platform BCL, not genuine WPF runtime", tag, culture.Name, culture.IetfLanguageTag, culture.IsReadOnly, culture.UseUserOverride, output = converter.ConvertTo(null, null, culture, typeof(string)), descriptor = descriptor.MemberInfo.ToString(), arguments = descriptor.Arguments, restored = descriptor.Invoke().ToString() }));
    }
    catch (Exception error) { Console.WriteLine(JsonSerializer.Serialize(new { tag, type = error.GetType().FullName, error.Message, paramName = (error as ArgumentException)?.ParamName })); }
}
