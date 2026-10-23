# Explicit collection values in runtime XAML

Runtime XAML now distinguishes a writable collection property's explicit collection object from direct collection items. Previously, saving a graph containing a TextBlock could emit `<TextBlock.TextEffects><TextEffectCollection /></TextBlock.TextEffects>` and parsing it attempted to add that collection as a TextEffect item. The collection correctly rejected the incompatible value.

An assignable collection wrapper now becomes the property value, including an empty wrapper. Direct TextEffect items continue to populate the existing collection. A non-array markup extension without an `x:Key`, including `x:Null`, supplies a writable property's value. Read-only or non-public setters retain collection-item handling. The array/key exceptions follow WPF's parser decisions; this section does not introduce a new public API.

The comparison uses [WPF v10.0.13 XamlPullParser.cs](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/System.Xaml/System/Xaml/Parser/XamlPullParser.cs), particularly its collection `GetObject` preamble rules. The existing runtime graph round-trip regression and new populated-wrapper, empty-wrapper, direct-item and null-value assertions exercise the corrected path. SDK/settings-only migration is unchanged.

The integrated net10.0 build passed with zero warnings/errors, and all 47 selected XAML, collection and source-info cases passed without skips. [Validation evidence](validation/xaml-explicit-collection-2026-10-23/README.md) records both the original failure and final results.
