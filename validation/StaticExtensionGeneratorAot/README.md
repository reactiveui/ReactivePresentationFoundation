# Generated static owner Native AOT validation

This TUnit executable references standalone System.Xaml as a source project and enables the RPF analyzer. It checks
that a directly assigned static owner is registered without initializing it early and that an indirect owner still
requires registration. This fixture does not exercise the published System.Xaml package's ownership guard or establish
complete XAML or application Native AOT support.
