using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Markup;

public static class ResourceInitializationCalls
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int Control() { var d = new ResourceDictionary(); d.Add("key", "value"); return d.Contains("key") && (string)d["key"] == "value" ? 31 : 0; }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int Initialization() { var d = new ResourceDictionary(); d.BeginInit(); d.Add("key", "value"); d.EndInit(); return d.Contains("key") ? 31 : 0; }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int InitializationInterface() { object d = new ResourceDictionary(); var init = (ISupportInitialize)d; init.BeginInit(); init.EndInit(); return 31; }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int UriContext() { object d = new ResourceDictionary(); var c = (IUriContext)d; var uri = new Uri("/Probe;component/Themes/Main.xaml", UriKind.Relative); c.BaseUri = uri; return ReferenceEquals(c.BaseUri, uri) ? 31 : 0; }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int Names() { var d = new ResourceDictionary(); return d.FindName("missing") is null ? 31 : 0; }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int NamesInterface() { object d = new ResourceDictionary(); var names = (INameScope)d; return names.FindName("missing") is null ? 31 : 0; }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int RegisterUnsupported() { try { new ResourceDictionary().RegisterName("name", new object()); return 0; } catch (NotSupportedException) { return 31; } }
}
