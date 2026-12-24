# Localization

[Docs](../README.md) > [Fundamentals](README.md) > Localization

**In one line:** localization is preparing your app for other languages and regions.

You move text out of your screens, translate it, and let .NET pick the right translation.

This page uses `.resx` [resource files](resources.md#name-a-file-inside-your-app), the usual way to translate a .NET app. WPF also has tools that edit compiled screens, which are rarely used today. See [About x:Uid and BAML](#about-xuid-and-baml).

## Show translated text

A `.resx` file stores named pieces of text. Add `Strings.resx` to your project folder for your main language.

```xml
<?xml version="1.0" encoding="utf-8"?>
<root>
  <resheader name="resmimetype">
    <value>text/microsoft-resx</value>
  </resheader>
  <resheader name="version">
    <value>2.0</value>
  </resheader>
  <resheader name="reader">
    <value>System.Resources.ResXResourceReader, System.Windows.Forms</value>
  </resheader>
  <resheader name="writer">
    <value>System.Resources.ResXResourceWriter, System.Windows.Forms</value>
  </resheader>
  <data name="WindowTitle" xml:space="preserve">
    <value>Orders</value>
  </data>
  <data name="Save" xml:space="preserve">
    <value>_Save</value>
  </data>
</root>
```

Add a small class that reads it. `ResourceManager` is the .NET class that finds the text for the current language.

```csharp
using System.Resources;

namespace HelloApp;

public static class Strings
{
    private static readonly ResourceManager Manager = new("HelloApp.Strings", typeof(Strings).Assembly);

    public static string WindowTitle => Get(nameof(WindowTitle));

    public static string Save => Get(nameof(Save));

    private static string Get(string name) => Manager.GetString(name) ?? name;
}
```

`"HelloApp.Strings"` is your root namespace followed by the file name. Put both files in the project folder so that the name matches.

Read the text in XAML with `{x:Static}`. It reads a static property.

```xml
<Window x:Class="HelloApp.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:local="clr-namespace:HelloApp"
        Title="{x:Static local:Strings.WindowTitle}">
    <Button Content="{x:Static local:Strings.Save}" />
</Window>
```

The underscore in `_Save` marks an [access key](focus-and-keyboard-navigation.md), so each language can choose its own letter.

## Add a language

1. Copy `Strings.resx` to a file with the language code in its name, such as `Strings.fr.resx` for French.
2. Translate each `value`. Keep each `name` unchanged.
3. Build the app.

The build puts each language in its own satellite assembly, such as `fr/HelloApp.resources.dll`. A satellite assembly is a file that holds only the text for one language. Ship these folders with your app.

A name that is missing from a translation falls back to the main file.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    read(["1. Your app reads Strings.Save"]):::view
    culture(["2. .NET checks CurrentUICulture"]):::model
    found{"Does a translation for that culture have the name?"}:::neutral
    translated(["Show the translated text"]):::view
    main(["Show the text from Strings.resx"]):::view
    read --> culture
    culture --> found
    found -->|"yes"| translated
    found -->|"no"| main
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Choose the language

.NET starts with the language of the operating system. To choose another, set the culture before the first window opens. A culture is a .NET object that stands for a language and a region.

```csharp
using System.Globalization;
using System.Windows;

namespace HelloApp;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        var culture = CultureInfo.GetCultureInfo("fr-FR");
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        base.OnStartup(e);
    }
}
```

`CurrentUICulture` chooses the translated text. `CurrentCulture` controls how numbers and dates look. The two `DefaultThreadCurrent` properties cover threads that start later.

## Change the language while the app runs

> [!WARNING]
> **Watch out: text does not update by itself.** `{x:Static}` reads the text once, when the window is built. To show another language, set the culture and then open a new window.

```csharp
CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de-DE");

var next = new MainWindow();
var old = Application.Current.MainWindow;
Application.Current.MainWindow = next;
next.Show();
old?.Close();
```

## Format numbers and dates

Put the whole sentence in the resource file, with placeholders such as `{0}`. Translators can then move the values to suit their grammar.

```csharp
// The resource value is "Order {0} is due on {1:d}".
Status.Text = string.Format(CultureInfo.CurrentCulture, Strings.OrderDue, number, dueDate);
```

`Strings.OrderDue` is a property that you add in the same way as `Save`.

> [!WARNING]
> **Watch out: bindings format differently from WPF.** A binding formats values with `CurrentCulture`. WPF instead uses the `Language` property of the element, which is US English unless you set it. Set `ConverterCulture` on a binding to use a different culture.

## Lay out right-to-left languages

Some languages, such as Arabic and Hebrew, read from right to left. `FlowDirection` says which way an element lays out. Child elements take the value from their parent, so set it on the window.

```csharp
public MainWindow()
{
    InitializeComponent();
    FlowDirection = CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft
        ? FlowDirection.RightToLeft
        : FlowDirection.LeftToRight;
}
```

With `RightToLeft`:

- Panels and controls appear as a mirror image. You do not change your layout.
- Text is not mirrored. `TextBlock` and `TextBox` order right-to-left characters correctly.
- The Left and Right arrow keys swap in controls such as menus, sliders, tree views and text boxes.

> [!IMPORTANT]
> **Limit: set `FlowDirection` in C#.** The portable XAML compiler does not accept `FlowDirection="RightToLeft"` yet.

## Watch the flow direction

This example prints the flow direction of the window.

```csharp
using ReactiveUI.Primitives;

IDisposable subscription = this.ObserveFlowDirection()
    .Subscribe(static direction => Console.WriteLine(direction));

subscription.Dispose();
```

## Look up an item

| Item | Use it to |
| --- | --- |
| `Strings.resx` | Store the text of your main language. |
| `Strings.fr.resx` | Store the French text. |
| `ResourceManager.GetString` | Find text for the current `CurrentUICulture`. |
| `{x:Static}` | Show a static property in XAML. |
| `CultureInfo.CurrentUICulture` | Choose the language of the text. |
| `CultureInfo.CurrentCulture` | Choose the format of numbers and dates. |
| `FlowDirection` | Lay out left to right or right to left. |

## Go deeper

### How it works

The portable XAML compiler turns `{x:Static}` into a direct reference to the property. A wrong name therefore fails the build.

[`FrameworkElement.FlowDirection`](../reference/system-windows-framework.md) is inherited. RPF mirrors an element whose direction differs from its parent. In a right-to-left element, controls read the Left key as Right and the reverse.

Bindings and `StringFormat` use `ConverterCulture`, or `CultureInfo.CurrentCulture` when it is not set.

### Every option

| Member | Default | Effect |
| --- | --- | --- |
| `FrameworkElement.FlowDirection` | `LeftToRight`, inherited | Sets the layout direction. |
| `FrameworkElement.Language` | `en-US`, inherited | An `XmlLanguage` tag for the element. It does not change binding formats. |
| `Binding.ConverterCulture` | Not set | The culture for one binding. |

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `FlowDirection` gets an undefined value | `ArgumentException`. |
| `BamlLocalizer` gets a `null` stream, target or dictionary | `ArgumentNullException`. |
| Two elements share an `x:Uid` | `BamlLocalizer` raises `ErrorNotify`. |

You can call `UpdateBaml` more than once. Each call works on a copy, so the loaded BAML does not change.

### Extend or replace it

Derive from `BamlLocalizabilityResolver` and pass it to `BamlLocalizer`. It decides what a translator can change. The two parts below cover the BAML tools.

#### About x:Uid and BAML

WPF has a second way to translate screens. You mark elements with `x:Uid`, a unique name that translation tools use. The tools then edit BAML (Binary Application Markup Language), the compiled binary form of XAML.

RPF supports these types because WPF has them. For a new app, use [resource files](#show-translated-text).

What works depends on the backend.

| Backend | `x:Uid` in your XAML |
| --- | --- |
| `Portable` | Not supported. The build stops with `Unsupported x:Uid.` The compiler makes C#, not BAML. Use resource files. |
| `WindowsWpf` | Microsoft's compiler handles it, as in WPF. |

#### Translate an existing BAML file

`BamlLocalizer` reads the translatable values from a BAML stream and writes a translated copy. Use it when you already have BAML, such as from a WPF build. It is in `System.Windows.Markup.Localizer`.

```csharp
using System.Collections;
using System.IO;
using System.Windows.Markup.Localizer;

await using var source = File.OpenRead("MainWindow.baml");
var localizer = new BamlLocalizer(source);
var resources = localizer.ExtractResources();
var updates = new BamlLocalizationDictionary();

foreach (DictionaryEntry entry in resources)
{
    var key = (BamlLocalizableResourceKey)entry.Key;
    var resource = (BamlLocalizableResource)entry.Value!;
    if (key.Uid == "SaveButton" && resource.Content == "Save")
    {
        resource.Content = "Enregistrer";
        updates.Add(key, resource);
    }
}

await using var target = File.Create("MainWindow.fr.baml");
localizer.UpdateBaml(target, updates);
```

Only elements that have an `x:Uid` are listed. `ErrorNotify` reports problems, such as two elements with the same `x:Uid`.

To load the result on the `Portable` backend, use `BamlComponentLoader` from the `RPF.Baml` package. It supports only part of BAML, so test each screen.

### Differences from WPF

- Bindings format with `CurrentCulture`, not with the element's `Language`.
- The portable XAML compiler does not support `x:Uid`.
- Popup placement in right-to-left layouts does not fully match WPF.
- `BamlLocalizer` looks up types by name. [Trimming and Native AOT](../platform/native-aot-and-trimming.md) publishing can remove types that it needs. A `Portable` app cannot be published that way today.

### Source

- `src/RPF.PresentationFramework/FrameworkElement.FlowDirectionMirror.cs`
- `src/RPF.PresentationFramework/FrameworkElement.Language.cs`
- `src/RPF.PresentationFramework/BindingExpression.Transfers.cs`
- `src/RPF.PresentationFramework/Markup/Localizer/BamlLocalizer.cs`

## See also

- [XAML](xaml.md)
- [Resources](resources.md)
- [Value converters](../data/value-converters.md)
- [Text input](../platform/text-input-and-ime.md)
