Current validation: [actual managed results](validation/managed-contracts-2026-10-18/README.md) retain passing builds, 63 focused tests, whole-file coverage and exact runtime metadata. XmlAttributeProperties retains its reference-only BeforeFieldInit mismatch; genuine Windows behavior remains unverified. The source-preparation narrative below is historical where it describes pending checks.

# Validation errors

`System.Windows.Controls.ValidationError` is a public, unsealed error container in PresentationFramework. It stores the rule, binding owner, optional error content and optional exception by reference. Construction does not invoke the rule or check the owner's type: any non-null object is accepted as `bindingInError`.

Both constructors reject a null `ruleInError`, then a null `bindingInError`, throwing `ArgumentNullException` with that parameter name. When both are null, `ruleInError` is reported first. The two-argument constructor supplies null content and exception; the four-argument constructor accepts either optional value as null.

`RuleInError`, `ErrorContent` and `Exception` have public getters and setters. Their setters retain replacements unchanged, including null. In particular, `RuleInError` can be set to null after construction despite the constructor's null guard. `BindingInError` has only a getter and keeps the original owner. These instance accessors are nonvirtual; the class remains subclassable.

The canonical WPF 10.0.13 signatures are nullable-oblivious: their reference nullability is `Unknown`, which does not remove constructor null guards. Genuine REF and runtime metadata have no custom attributes on the type, constructors, properties or seven accessors, including no `CompilerGeneratedAttribute` on accessors. The proposed alignment locally disables nullable annotations and uses explicit backing fields/accessors to match that contract. It preserves runtime behavior already present on external main `490c2267`.

The [dated validation dossier](validation/validation-error-2026-10-18/README.md) distinguishes fresh genuine authority extraction from candidate verification. Six focused tests are proposed; root build, candidate metadata comparison, test results and measured coverage remain **PENDING**. This section introduces no binding-validation runtime feature and establishes no Windows execution, error UI or full WPF parity.
