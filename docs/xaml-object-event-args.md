# XAML object event arguments

RPF supplies `System.Xaml.XamlObjectEventArgs` in System.Xaml. This public, nonsealed class derives from `EventArgs` and has one public constructor, `XamlObjectEventArgs(object instance)`.

The constructor rejects null with `ArgumentNullException` and parameter name `instance`. For a nonnull value, `Instance` retains the exact supplied object reference. Mutations to that object remain visible through the event arguments; repeated reads return the same reference.

| Read-only property | Type | Public-constructor result |
| --- | --- | --- |
| `Instance` | `object` | The supplied reference |
| `ElementLineNumber` | `int` | `0` |
| `ElementLinePosition` | `int` | `0` |
| `SourceBamlUri` | `Uri` | `null` |

```csharp
using System.Xaml;

var instance = new List<string> { "created" };
var args = new XamlObjectEventArgs(instance);
instance.Add("updated");

bool sameInstance = ReferenceEquals(instance, args.Instance); // true
int line = args.ElementLineNumber;                          // 0
int position = args.ElementLinePosition;                    // 0
Uri source = args.SourceBamlUri;                            // null
```

The properties are nonvirtual and have no setters. Supplying an object that implements `IXamlLineInfo` does not transfer its coordinates: the constructor does not query that service. The reference-valued public declarations preserve the canonical reference's oblivious nullable metadata, including the URI getter that returns null.

This section establishes the public event-argument contract. It does not establish object-writer event delivery, writer line-information propagation, or BAML source URI propagation.

[Validation and reproduction](../validation/XamlObjectEventArgs/README.md) describe the nine matching public metadata rows against WindowsDesktop 10.0.13 and 18 matching observations against the separate official System.Xaml 10.0.12 runtime. Seven focused tests passed against the actual composed product DLL in both the agent and independent root runs. Each whole-file coverage gate covered 8/8 executable lines (100%); there were 0/0 reported branches, so branch coverage is not applicable.
