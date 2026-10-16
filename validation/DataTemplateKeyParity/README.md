# DataTemplateKey parity record

This validation covers the managed `System.Windows.DataTemplateKey` contract and its public declaration. The implementation derives from `TemplateKey`, selecting the `DataTemplate` category in both constructors. The parameterless constructor leaves the data type for initialization; the object constructor delegates validation and storage to the base class.

## Evidence

The retained `records/root-v25` run used the canonical genuine caller against the official runtime and compared its observations with the actual product. The caller retains 46 rows. Runnable constructor, initialization, equality, and ordinary `Dictionary<TemplateKey, …>` rows compare exactly. One official `ResourceDictionary` row is present, but constructing the official dictionary on Linux throws `System.TypeInitializationException`; that row cannot establish lookup parity. ResourceDictionary integration checked separately against the actual product is supplementary only and does not establish genuine equivalence or full template-engine behavior.

The complete public/protected declaration comparison passed, including constructor signatures, attributes, flags, parameter names, effective nullable metadata, and interfaces. Whole-file coverage for `src/RPF.PresentationFramework/DataTemplateKey.cs` passed: 4 of 4 executable lines covered (100%); the file has no executable branch points, so branch coverage is not applicable. The record also retains the focused run summary (4 passed, 0 failed) and restoration receipt confirming restoration succeeded and the manifest remained unchanged.

Useful retained evidence:

- `records/root-v25/data-key-genuine-oracle.log.gz` — official caller observations, including the Linux `ResourceDictionary` exception.
- `records/root-v25/data-key-metadata-comparison.json` and `data-key-candidate-metadata.json` — declaration comparison and actual declaration.
- `records/root-v25/data-key-coverage-receipt.json` and `data-key.cobertura.xml.gz` — whole-file coverage receipt and report.
- `records/root-v25/data-key-run.log.gz` — focused run summary.
- `records/root-v25/data-key-restoration.json` and `data-key-manifest.json` — artifact restoration and input pins.

This evidence establishes the bounded key contract above. It does not establish `ResourceDictionary` lookup parity on the official Linux runtime or complete template selection, loading, or rendering behavior.
