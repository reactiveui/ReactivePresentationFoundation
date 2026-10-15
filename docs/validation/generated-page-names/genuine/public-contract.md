# Selected public namescope contract and bounded admission

The signed Microsoft.WindowsDesktop.App.Ref **10.0.13** declarations are retained in reference-declarations.json; selected-namescope-contract.json keeps exact owners, base types, interfaces, namescope methods/flags/parameters and attached fields. No method bodies or target runtime were inspected. The copied BCL reader reads declaration tables only.

Physical owners: NameScope is WindowsBase; INameScope is System.Xaml; FrameworkElement, FrameworkContentElement, FrameworkTemplate, ControlTemplate, ResourceDictionary and Application are PresentationFramework. Historical API XML lists multiple assembly owners, so those lists alone are not a current physical-owner proof. ControlTemplate derives FrameworkTemplate in the genuine reference; the current RPF standalone ControlTemplate has an existing different base. The narrow compiler feature must not pretend to repair that binary inheritance gap.

The official WPF XAML namescope overview establishes page-root scope creation when page XAML is loaded/parsed and registration of each name in the pertinent scope. This supports lookup after successful InitializeComponent without requesting layout; it does not establish native Initialized-event timing. The root's own name is a page name. Later Name assignment does not automatically update the registered scope; explicit RegisterName is required. The mandatory rename probe requires the original key to remain stable. Its new-name lookup is reported separately and is not used to silently expand this compiler feature into a general lookup rewrite.

Styles/templates have independent instance scopes. A template part is created through template instantiation; it is not automatically a page-global name. Existing RPF visual fallback/template-boundary issues and the missing FrameworkTemplate base remain separate. No additional full runtime template API fixture is added to the minimal four-probe page control.

ResourceDictionary method-specific public documentation is precise:

- FindName(string name) always returns null.
- RegisterName(string name, object scopedElement) throws NotSupportedException in all cases.
- UnregisterName(string name) does nothing.

These are public implicit INameScope implementations in ref13, not a claim that every interface method throws. Resource keys remain separate from ordinary page names; Application has no FrameworkElement RegisterName method; static dictionary factories have no `this`. The compiler must not add NEW ordinary page-name registrations for resources/Application/static dictionary output. Preserve ordinary class fields unless genuine generated evidence requires otherwise. The pre-existing RPF 3D scene resource alias extension (Cube registered at the page root) is additive historical behavior and must remain intact; the ordinary dictionary rule is not a mandate to remove it.

The shared page deliberately installs a real ContentControl template before assigning its named Content, so the deferred TextBlock has a logical owner but VisualTreeHelper.GetParent returns null before any Measure/ApplyTemplate request. A direct visual forward-binding target isolates the compiler's missing page registration from the broader existing visual-only binding ancestor traversal gap.

## Actual compiled-page limitation and backlog

The primary genuine Page source compiles strictly with Microsoft WPF ref13 and contains genuine generated .g.cs, BAML and .g.resources. The frozen first DLL is ddd2aca413665e9269a8197718bfea9e03c4cb1cfb433155befe2734709a7d9c. On the current RPF loader, all four calls fail during real InitializeComponent with NotSupportedException: **BAML record PropertyComplexStart at offset782 is unsupported**. The assertion body has not run. The explicit RPF-bound bootstrap installs the real public BamlComponentLoader in the same private ALC, records the actual separate genuine actor path/hash/context, then invokes the unchanged public caller. This is an actual supported-loader boundary, not a Microsoft runtime result or a namescope-lookup failure.

Backlog item: implement/review real bounded BAML PropertyComplexStart handling as a separate functional loader feature with preserved current actor/record-offset failures, first genuine source/resources and fresh loader provenance. Do not add fake APIs, rewrite the actor or drop the valid template to make this compiler-only feature appear to fix BAML. The exact same-source RPF source-SDK build succeeds on the old compiler, passes its field/content/unmaterialized control and fails the other three named lookup/binding assertions; its new-compiler comparison is the operational proof for the current feature.

## Public source URLs

- https://raw.githubusercontent.com/dotnet/docs-desktop/main/dotnet-desktop-guide/wpf/advanced/wpf-xaml-namescopes.md
- https://raw.githubusercontent.com/dotnet/dotnet-api-docs/main/xml/System.Windows/NameScope.xml
- https://raw.githubusercontent.com/dotnet/dotnet-api-docs/main/xml/System.Windows/ResourceDictionary.xml

Files are retained verbatim with hashes. This addendum qualifies the earlier frozen source plan's short resource summary and records root-approved preservation of the existing 3D extension. It does not change the original plan bytes or authorize product edits.
