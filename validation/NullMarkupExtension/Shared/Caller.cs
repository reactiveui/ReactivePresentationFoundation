using System;
using System.Windows.Markup;

namespace NullMarkupAdmission;

// Authored after the coupled Array/Null observation proposal; this new file isolates Null admission.
// The same physical file is linked by both new projects. The original coupled evidence stays frozen.
public static class Caller
{
    public static int Control() => typeof(MarkupExtension).Assembly.GetName().Name == "System.Xaml" ? 31 : -1;

    public static int Value() => new NullExtension().ProvideValue(serviceProvider: null!) is null ? 31 : -1;
}
