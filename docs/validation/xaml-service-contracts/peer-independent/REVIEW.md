# XAML service interfaces: independent source admission

Result: no material source-admission blocker. This review authorizes no build or publication and makes no candidate-runtime claim.

Reviewed the two source files, SERVICE-CONTRACTS-PLAN.md, GROUP-BEFORE-RECEIPT.md, selected rich public-reference records, existing-peer comparison and shared caller in /dev/shm/rpf-type-extension-admission. Rechecked group-before.sha256 and records/service-candidate-source001.sha256: both exit 0. No compiler or product execution was performed for this review.

The new System.Windows.Markup.IXamlTypeResolver and System.Xaml.IRootObjectProvider belong directly to System.Xaml. Their single method and getter respectively match the canonical public abstract interface declarations: Resolve(string qualifiedTypeName) returns System.Type; RootObject is getter-only object. Narrow annotation islands express the three canonical Unknown reference positions. The reference records have empty type/member/position attributes, no parent interfaces, fields, optional/default parameters or custom modifiers. The source adds no state, implementation body or facade forwarder. Actual emitted flags, raw compiler carriers and effective NRT remain future candidate gates; source inspection alone does not establish raw-attribute equality.

Existing IProvideValueTarget and IUriContext remain unchanged; their selected rich projections compare exactly after only the assembly label is removed. No repair of those peers is warranted by this evidence.

The shared physical caller SHA-256 is 1931b22a771c2a62636585f51897137d8480af4067ac4e711e4dd88bc3bedcc8. Frozen genuine compilation passed with no warnings/errors; actual SDK compilation failed with five errors (one CS0234 and four CS0246). The original genuine DLL is 5975a72e38cd8369d09f6b3d6bf481148d0bce5bc97edffeed19f88026b49917. Before-runtime observations separately show HealthyControl marker 31/exit 0 and the expected IXamlTypeResolver TypeLoadException/exit 1 on the guarded private published closure. The healthy entry establishes existing type availability, not UI operation. No Microsoft implementation execution is claimed.

The caller exercises real user-provided IServiceProvider/interface exchange, exact requested service Types, named resolver input, nullable forwarding and object identities. It does not establish a framework-owned XAML resolver, root provider, parser or writer. TypeExtension state/cache work and namespace resolver/declaration work remain separate. Historical plan wording about unobserved before results is superseded explicitly by the later group receipt; it is not an after-result claim.

After RD publication and a fresh pull, retain the same caller/genuine DLL, compare all emitted new declarations and existing SX continuity, then run the admitted functional/runtime/ownership and regression gates. Preserve any compiler carrier difference explicitly rather than broadly filtering attributes.

Source SHA-256:

- Markup/IXamlTypeResolver.cs: bc9a66f48aa2bf72c177f38003943f1802494331703937c9f1745070f293602d
- IRootObjectProvider.cs: b727293a4a5a0a819000b000ab1fbd90d3b3ae9e6ec69b842f6b18793bccb882
