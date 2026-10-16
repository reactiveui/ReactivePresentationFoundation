# DataTemplateKey

[`System.Windows.DataTemplateKey`](../src/RPF.PresentationFramework/DataTemplateKey.cs) is a concrete `TemplateKey` for data templates. Its parameterless constructor selects the `DataTemplate` category and leaves `DataType` unset for initialization. Its object constructor selects the same category and passes the supplied data type to the base class, which validates and stores it. Accepted data types are strings and `Type` values other than exactly `object`; null and other object types are rejected.

The parameterless form supports `ISupportInitialize`: call `BeginInit`, assign `DataType`, then call `EndInit`. The base class enforces assignment and validation rules. The data-type constructor creates an already initialized key whose `DataType` cannot be reassigned. `Assembly`, equality, hashing, string formatting, and `ProvideValue` behavior come from `TemplateKey` and `ResourceKey`; see the [TemplateKey contract](template-key.md) for those details.

## Evidence and boundaries

The [DataTemplateKey parity record](../validation/DataTemplateKeyParity/README.md) records independent comparison against the official caller/runtime, focused actual-product checks, declaration metadata, and source coverage. The official caller produced 46 observations. Runnable constructor, initialization, equality, and ordinary `Dictionary<TemplateKey, …>` observations compare exactly. Its single `ResourceDictionary` observation ends in `TypeInitializationException` on Linux, so that integration path is blocked and is not evidence of matching lookup behavior. Any separate actual `ResourceDictionary` observation is supplementary; this record does not establish genuine runtime equivalence for that path or full template-engine behavior.
