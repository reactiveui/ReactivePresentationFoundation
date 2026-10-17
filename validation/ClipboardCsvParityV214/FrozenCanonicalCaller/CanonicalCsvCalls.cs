using System.Windows;
namespace ClipboardCsvParityV214;
/// <summary>Public calls bound only to the genuine 10.0.13 reference contract.</summary>
public static class CanonicalCsvCalls
{
    public static string CsvName() => DataFormats.CommaSeparatedValue;
    public static void Set(string text, int format) => Clipboard.SetText(text, (TextDataFormat)format);
    public static string Get(int format) => Clipboard.GetText((TextDataFormat)format);
    public static bool Contains(int format) => Clipboard.ContainsText((TextDataFormat)format);
}
