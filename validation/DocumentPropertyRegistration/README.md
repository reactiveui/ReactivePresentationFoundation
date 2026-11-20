# Document property registration checks

This focused TUnit project runs the document viewer, reader and glyph tests, including checks for the types, owners, defaults and metadata flags of their dependency properties. It links the existing test sources so it can be run independently of the full presentation test project.

On Fedora 45 with .NET 10, 31 cases passed against the source-built framework. A headless Wayland fixed-report showcase smoke also passed using a test-only PresentationUI dependency entry. The Windows WPF showcase cross-built; Windows and macOS runtime behavior and visual comparison were not verified. These checks do not establish WPF parity or full Native AOT support.

```sh
dotnet run --project validation/DocumentPropertyRegistration/FocusedTests.csproj -c Release -f net10.0
```
