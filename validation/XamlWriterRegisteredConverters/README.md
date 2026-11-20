# XAML writer registered-converter checks

The focused TUnit fixture exercises the production XAML writer's converter lookups with instance-specific providers in both ordinary and registered-only discovery modes. It checks property values, local binding expressions, constructor descriptors, the built-in dynamic-resource expression, and provider precedence. It also runs the existing writer API and resource-serialization regressions.

On Fedora 45, all 20 managed cases passed. The showcase expression/value comparison passed a headless Wayland smoke using source-built presentation assemblies and a test-only PresentationUI dependency entry. The Windows WPF showcase cross-built but was not run on Windows. These checks do not establish full XAML writer Native AOT support; other descriptor and reflection paths remain, and the full folder-dialog strict publish has previously failed.
