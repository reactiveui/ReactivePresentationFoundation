# RPF.Reactive.Themes.Classic

Typed observables of the properties of the WPF Classic theme (`PresentationFramework.Classic`), for portable RPF and native Microsoft WPF.

Each dependency property `X` of a theme type, such as the chrome and decorator types in `Microsoft.Windows.Themes`, gives `ObserveX()`, which emits the current value and then each change. The members are generated at build time on ReactiveUI.Primitives without reflection, so they are safe for trimming and Native AOT, and they sit in the namespace of the observed type:

```csharp
using Microsoft.Windows.Themes;

IObservable<ClassicBorderStyle> styles = decorator.ObserveBorderStyle();
```

The WPF theme assemblies declare the same type names, so each theme has its own package; reference the one that matches the theme assembly the application uses. On the native WPF targets the package compiles against that theme only.

See [reactive programming](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/consumer/reactive-programming.md) for the conventions shared with `RPF.Reactive`.

Verified on Linux. Not verified on Windows or macOS.
