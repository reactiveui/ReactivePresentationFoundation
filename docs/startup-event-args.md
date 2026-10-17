# Startup event arguments

`System.Windows.StartupEventArgs` is a public, unsealed `EventArgs` subclass in `PresentationFramework`, which also owns `StartupEventHandler`. Its only constructor is internal and parameterless. Applications cannot construct it through a public constructor.

## Command-line arguments

`Args` has a public getter and no setter. The constructor leaves the argument array uninitialized. The first getter call reads `Environment.GetCommandLineArgs()`, copies every element after the first into a new `string[]`, and caches that array. The first process argument, identifying the executable, is excluded. Remaining strings retain their order and contents, including spaces, Unicode, and empty arguments; the getter performs no further parsing or normalization.

Subsequent reads return the same cached array without cloning. Although the property has no setter, its returned array is mutable: changing an element affects later reads from that instance. Each instance creates its own array when first accessed, so changing one instance's array does not change another instance's array or the process argument storage. With no arguments after the executable, the getter caches an empty array.

The internal `PerformDefaultAction` property starts as true and has internal get and set accessors. Assignments, including repeated values and resets, are retained independently for each instance. This flag is not part of the public API.

## Typed handler dispatch

The public delegate signature is `void StartupEventHandler(object sender, StartupEventArgs e)`. Its reference parameters and the `Args` property retain the canonical oblivious nullable metadata.

Ordinary delegate invocation passes the supplied sender and argument references unchanged, including null inputs. Multicast subscribers run in invocation-list order and receive the same argument object and cached array. Removing a subscriber follows ordinary delegate removal semantics. Subscriber exceptions propagate unchanged and prevent later subscribers from running.

```csharp
using System.Windows;

StartupEventHandler handler = (sender, e) =>
{
    foreach (var argument in e.Args)
    {
        Console.WriteLine(argument);
    }
};
```

## Validation scope

The [StartupEventArgs parity fixture](../validation/StartupEventArgsParityV1570/README.md) retains canonical WPF guidance, focused checks, metadata comparison infrastructure, and a caller intended to compile against genuine WindowsDesktop reference assemblies and execute against a physical candidate closure. Root verification of the frozen candidate passed: all 6 focused checks passed with no skips; both named types matched the genuine WindowsDesktop 10.0.13 reference in raw public/protected metadata, including nullable encodings. Mutation controls rejected 52 leaf mutations for `StartupEventArgs` and 159 for `StartupEventHandler`. Whole-source coverage reached 14/14 executable lines and 4/4 branches (100% each), including the private copy helper and lazy cache. The official-reference-compiled caller passed on .NET 10.0.13 against the six physical candidate assemblies with space-containing, Unicode, and empty arguments. The strict third framework build completed with zero warnings and zero errors. The [accepted root evidence dossier](validation/application-event-args-2026-10-17/README.md) retains the independently verified archive and checksum manifest.

This scope covers the standalone event-data contract and typed delegate. It does not establish `Application.Startup` registration or raising, `Application.Run`, default startup actions, startup URI handling, application lifecycle integration, or Windows WPF runtime parity.
