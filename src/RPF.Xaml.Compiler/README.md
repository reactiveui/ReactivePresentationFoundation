# RPF.Xaml.Compiler

The first-party XAML compiler used by the Reactive Presentation Foundation SDK.

This executable is bundled in `RPF.Sdk`; applications should select that SDK rather than reference the compiler as a runtime dependency. It converts the supported XAML subset into C# during portable builds and reports unsupported constructs during compilation. Windows builds using Microsoft WPF retain Microsoft's XAML toolchain.

Portable compilation runs on .NET 10, independently of the application's target framework. Full WPF XAML and BAML compatibility remains in development. See the [consumer guide](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/README.md) for SDK resolution, supported features and build options.

The compiler is independently implemented in C#. Its package metadata uses the canonical RPF icon and repository MIT LICENSE.

See [generated Resources population](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/xaml-resources-initialization.md) for dictionary capture, initialization and live template lookup behavior.
