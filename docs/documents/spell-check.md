# Spell check

[Docs](../README.md) > [Documents](README.md) > Spell check

**In one line:** underline misspelled words in a `TextBox` or `RichTextBox` and suggest corrections.

The right-click menu offers suggestions and "Ignore All". This is the built-in WPF way to check spelling, so use it before you add your own.

## Turn it on

Give the text box a name in XAML:

```xml
<TextBox x:Name="editor" AcceptsReturn="True" />
```

Then turn spell check on in C#. Put this after `InitializeComponent()`:

```csharp
using System.Windows.Controls;
using System.Windows.Markup;

editor.Language = XmlLanguage.GetLanguage("en-US");
SpellCheck.SetIsEnabled(editor, true);
```

`SpellCheck.IsEnabled` is an [attached property](../fundamentals/attached-properties.md). `Language` picks the dictionary. A `RichTextBox` uses the language of the text each word is in.

> [!IMPORTANT]
> **Limit: set `SpellCheck.IsEnabled` and `Language` in C#.** The portable XAML compiler does not accept them yet.

## Get the dictionaries

RPF uses the spell checker of the operating system when there is one.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    word(["A word to check"]):::neutral
    system{"Does the system checker know the language?"}:::neutral
    hunspell{"Is there a Hunspell dictionary for it?"}:::neutral
    os(["The system checker checks it"]):::view
    own(["Hunspell checks it"]):::model
    none(["The word is not checked"]):::neutral
    word --> system
    system -->|"yes"| os
    system -->|"no"| hunspell
    hunspell -->|"yes"| own
    hunspell -->|"no"| none
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

| System | What checks the words |
|---|---|
| Windows | The Windows spelling service, then Hunspell dictionaries your app supplies |
| macOS | The macOS spelling service, then Hunspell files on the machine |
| Linux | Hunspell files on the machine |

Hunspell is a common open format for spelling dictionaries. A dictionary is two files, such as `en_US.aff` and `en_US.dic`.

On Linux, install a dictionary with your package manager. The package is often named like `hunspell-en-us`.

RPF searches these folders for Hunspell files. Folders that you add in code come first.

| System | Folders |
| --- | --- |
| Linux | `~/.local/share/hunspell`, then `hunspell` inside each `XDG_DATA_DIRS` folder, then `/usr/share/myspell` and `/usr/share/myspell/dicts`. |
| macOS | `~/Library/Spelling` and `/Library/Spelling`. |
| Windows | None. Your app must supply its dictionaries. |

`XDG_DATA_DIRS` is a Linux environment variable that lists shared data folders. When it is not set, RPF uses `/usr/local/share` and `/usr/share`.

> [!WARNING]
> **Watch out: a missing dictionary gives no error.** A language with no dictionary is not checked, so nothing is underlined.

## Find errors in code

```csharp
using System.Windows.Documents;

var index = editor.GetNextSpellingErrorCharacterIndex(0, LogicalDirection.Forward);

if (index >= 0 && editor.GetSpellingError(index) is { } error)
{
    var suggestion = error.Suggestions.FirstOrDefault();
    if (suggestion is not null)
    {
        error.Correct(suggestion);
    }
}
```

These methods are for a `TextBox`. A `RichTextBox` has `GetNextSpellingErrorPosition`, `GetSpellingError` and `GetSpellingErrorRange`. They work with [`TextPointer`](rich-text-editing.md) positions.

`error.IgnoreAll()` stops flagging the word. The [commands](../fundamentals/commands.md) `EditingCommands.CorrectSpellingError` and `IgnoreSpellingError` do the same jobs from a menu.

## Add your own words

A custom dictionary is a text file with one word on each line. Add its address to `CustomDictionaries`.

```csharp
editor.SpellCheck.CustomDictionaries.Add(new Uri(wordListPath));
```

Use it for names and product words. A line such as `#LID 1033` limits the list to one language. 1033 is the Windows language number for US English.

## Watch the setting

This example shows whether spell check is on.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls;

var subscription = SpellCheck.ObserveIsEnabled(editor)
    .Subscribe(on => status.Text = on ? "Spell check on" : "Spell check off");

// When the view closes:
subscription.Dispose();
```

`status` is a `TextBlock`.

## Supply a Hunspell dictionary from your app

This is an RPF extra that WPF does not have. Use it on Windows, or to ship a dictionary with your app. It lives in the `RPF.Text` namespace, so it needs the [`Portable` backend](../getting-started/backends-and-platforms.md).

```csharp
using System.Globalization;
using System.IO;
using RPF.Text;

await using var affix = File.OpenRead("en_US.aff");
await using var words = File.OpenRead("en_US.dic");
SpellCheckDictionaries.Register(new CultureInfo("en-US"), affix, words);
```

`Register` reads both streams before it returns. `SpellCheckDictionaries.AddSearchDirectory(folder)` adds a folder to search instead.

## Plug in another spell check provider

Implement `RPF.Presentation.ISpellCheckBackendFactory` and set `PresentationRuntime.SpellCheckBackendFactory`. Its `Create` method returns an `ISpellCheckBackend`.

## Limits

- Words with digits, single letters, email addresses and web addresses are not checked.
- A hyphen splits a word into two words.
- Hunspell dictionaries must use UTF-8 or ISO-8859-1. RPF skips a dictionary that asks for another encoding.
- Suggestions depend on the dictionary, so they can differ from WPF.

## Go deeper

The types are [`SpellCheck`](../reference/system-windows-controls.md) and [`SpellCheckDictionaries`](../reference/rpf-media.md).

### How it works

1. Each control with spell check on keeps its own checking session.
2. A text change marks only the words around the edit as changed.
3. The session checks them on the UI thread at `Background` priority.
4. It asks the operating system checker first, if that checker knows the language. Otherwise it uses Hunspell dictionaries.
5. Words in your custom dictionaries and ignored words count as correct.

### How RPF finds a dictionary

RPF looks in this order for a tag such as `en-US`:

1. A dictionary registered for `en-US`.
2. A dictionary registered for `en`.
3. Files named `en_US`, `en-US` or `en` (`.aff` plus `.dic`) in each folder.
4. The first `en_*.dic` file in that folder, in name order.

| System | Folders, after those added with `AddSearchDirectory` |
|---|---|
| Linux | `~/.local/share/hunspell`, `hunspell` under each `XDG_DATA_DIRS` entry, `/usr/share/myspell`, `/usr/share/myspell/dicts` |
| macOS | `~/Library/Spelling`, `/Library/Spelling` |
| Windows | No default folders |

Without `XDG_DATA_DIRS`, RPF uses `/usr/local/share` and `/usr/share`.

### Every option

| Member | Default | Effect |
|---|---|---|
| `SpellCheck.IsEnabled` | `false` | Turns checking on |
| `SpellCheck.SpellingReform` | `PreAndPostreform`, or `Postreform` on a German system | Picks German spelling rules |
| `SpellCheck.CustomDictionaries` | Empty list of `Uri` | Extra correct words |
| `SpellCheckDictionaries.Unregister`, `Clear` | | Remove registered dictionaries |

`Prereform` looks for files whose names end in `_OLDSPELL`.

### Exceptions and edge cases

| Case | Result |
|---|---|
| `GetSpellingError` with a pointer from another document | `ArgumentException` |
| `AddSearchDirectory` with an empty string | `ArgumentException` |
| A custom dictionary file that is missing or unreadable | Skipped with no error |
| A word of one character, with a digit, or part of an address | Not checked |

`Ignore All` lasts while the session lives. Turning spell check off forgets the ignored words.

### Threading

Call the control members on the UI thread. `SpellCheckDictionaries` locks its shared store, so you can register a dictionary from any thread.

### Performance

- A registered dictionary is parsed on first use.
- Each control caches up to 50,000 word results.
- A context menu or `Suggest` call returns at most 10 suggestions.
- `Register` copies both streams into memory.

### Extend or replace it

Set `PresentationRuntime.SpellCheckBackendFactory` before spell check starts on a control. An `ISpellCheckBackend` has these members: `CanCheck`, `IsCorrect`, `Suggest`, `IgnoreWord` and `AddCustomDictionary`.

On Windows and macOS, RPF sets the factory at startup only if you have not set one.

### Differences from WPF

- RPF can use Hunspell dictionaries, which WPF cannot.
- A language that the system checker cannot handle falls back to Hunspell.
- The Windows service gets your custom words through a file in the temporary folder.

### Source

- `src/RPF.PresentationFramework/Controls/SpellCheck.cs`
- `src/RPF.PresentationFramework/Spelling/SpellCheckSession.cs`
- `src/RPF.PresentationFramework/Spelling/SpellDictionaryStore.cs`
- `src/RPF.PresentationFramework/Spelling/CompositeSpellingEngine.cs`
- `src/RPF.Platform/Platforms/windows/Spelling/`

## See also

- [Edit rich text](rich-text-editing.md)
- [TextBox](../controls/text-box.md)
