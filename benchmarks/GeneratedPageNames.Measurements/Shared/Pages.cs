using System.Windows;
using System.Windows.Controls;
using GeneratedPageNames.Measurements;

namespace PageNamesFixture;

public static class Factories
{
    public static IPageObservation Create0() => new Names0();
    public static IPageObservation Create1() => new Names1();
    public static IPageObservation Create4() => new Names4();
    public static IPageObservation Create32() => new Names32();
    public static IPageObservation CreateHidden() => new Hidden();
}

public partial class Names0 : UserControl, IPageObservation
{
    public Names0() => InitializeComponent();
    public object Root => this;
    public int TargetCount => 32;
    public int DeclaredNameCount => 0;
    public object Target(int index) => ((Grid)Content!).Children[index];
    public string ReadName(int index) => ((FrameworkElement)Target(index)).Name;
    public void Rename(int index, string name) => ((FrameworkElement)Target(index)).Name = name;
    public object? Lookup(string name) => FindName(name);
}

public partial class Names1 : UserControl, IPageObservation
{
    public Names1() => InitializeComponent();
    public object Root => this;
    public int TargetCount => 32;
    public int DeclaredNameCount => 1;
    public object Target(int index) => ((Grid)Content!).Children[index];
    public string ReadName(int index) => ((FrameworkElement)Target(index)).Name;
    public void Rename(int index, string name) => ((FrameworkElement)Target(index)).Name = name;
    public object? Lookup(string name) => FindName(name);
}

public partial class Names4 : UserControl, IPageObservation
{
    public Names4() => InitializeComponent();
    public object Root => this;
    public int TargetCount => 32;
    public int DeclaredNameCount => 4;
    public object Target(int index) => ((Grid)Content!).Children[index];
    public string ReadName(int index) => ((FrameworkElement)Target(index)).Name;
    public void Rename(int index, string name) => ((FrameworkElement)Target(index)).Name = name;
    public object? Lookup(string name) => FindName(name);
}

public partial class Names32 : UserControl, IPageObservation
{
    public Names32() => InitializeComponent();
    public object Root => this;
    public int TargetCount => 32;
    public int DeclaredNameCount => 32;
    public object Target(int index) => ((Grid)Content!).Children[index];
    public string ReadName(int index) => ((FrameworkElement)Target(index)).Name;
    public void Rename(int index, string name) => ((FrameworkElement)Target(index)).Name = name;
    public object? Lookup(string name) => FindName(name);
}

public partial class Hidden : UserControl, IPageObservation
{
    public Hidden() => InitializeComponent();
    public object Root => this;
    public int TargetCount => 2;
    public int DeclaredNameCount => 2;
    public object Target(int index) => index switch
    {
        0 => ((Grid)Content!).Children[0],
        1 => ((ContentControl)((Grid)Content!).Children[1]).Content!,
        _ => throw new ArgumentOutOfRangeException(nameof(index))
    };
    public string ReadName(int index) => ((FrameworkElement)Target(index)).Name;
    public void Rename(int index, string name) => ((FrameworkElement)Target(index)).Name = name;
    public object? Lookup(string name) => FindName(name);
}
