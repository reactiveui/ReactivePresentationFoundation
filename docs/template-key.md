# TemplateKey

[`System.Windows.TemplateKey`](../src/RPF.PresentationFramework/TemplateKey.cs) is the extensible base for keys that identify template resources. It combines a template category with a `DataType`, which is either a `System.Type` or an XML element name represented by a string. [`DataTemplateKey`](../src/RPF.PresentationFramework/DataTemplateKey.cs) selects the `DataTemplate` category and offers both an initialization-friendly parameterless constructor and a constructor that accepts the data type.

The base class is public and abstract, derives from `ResourceKey`, implements `ISupportInitialize` explicitly, and carries a `TypeConverterAttribute` naming `System.Windows.Markup.TemplateKeyConverter`. Its protected `TemplateType` enum has `DataTemplate = 0` and `TableTemplate = 1`; its protected constructors accept a category alone or a category plus data type. `DataType` is oblivious in nullable metadata, matching the reference declaration.

## DataType and initialization

The category-only constructor leaves `DataType` unset. The two-argument protected constructor validates the value before storing the category and data type. A data type must be non-null and must be a `Type` or `string`. The exact type `object` is rejected; other `Type` values, including `void`, and all strings, including the empty string, are accepted. The exception parameter name is `dataType` in the constructor and `value` in the setter.

`DataType` can be assigned only while initialization is active. The setter checks that condition first, then checks whether an existing value is being replaced, and only then validates the candidate. Consequently, setting an invalid value outside initialization reports the initialization error; during initialization, replacing an existing value reports the cannot-change error even if the replacement is null or has an invalid type. An unset key accepts a valid string or type during initialization.

`BeginInit` enables assignment. `EndInit` first requires a non-null data type and then disables assignment. A failed `EndInit` leaves initialization active, so a later valid assignment is still possible. Calling `EndInit` without `BeginInit`, or calling either initialization method more than once, has no additional state effect apart from the missing-data-type check at `EndInit`. Once a value has been set, a later initialization cannot replace it, even with an equal but distinct string. Assigning the identical object reference is allowed. A key with a data type supplied by its constructor starts outside initialization and cannot be assigned again.

## Identity and display

Equality requires another `TemplateKey`, the same template category, and `Equals` equality for the data types. Thus equal strings and equal `Type` values produce equal keys of the same category; different categories, different data types, null and unrelated objects do not. The hash code is the integer category plus the data type's hash code, or zero when no data type is set. The category therefore distinguishes otherwise equal data types across template kinds. `ToString()` uses the runtime subclass name and formats the value as `SubclassName(value)`; an unset value is displayed as `null`.

`Assembly` returns the assembly only when `DataType` is a `Type`. It returns null for strings and for an unset value. `DataTemplateKey` uses the `DataTemplate` category for both constructors. Since `TemplateKey` is intentionally extensible, subclasses can choose another category through the protected constructor; the runtime type does not itself affect equality or hashing.

## Evidence and boundaries

The [TemplateKey parity record](../validation/TemplateKeyParity/README.md) describes the retained reference comparison and actual-product checks. Those checks establish the bounded key contract and declaration metadata. They do not establish template selection/rendering behavior, full template-engine integration, or `ResourceDictionary` lookup behavior. The neighboring [`TemplateKeyConverter`](../src/RPF.PresentationFramework/Markup/TemplateKeyConverter.cs) and `ResourceDictionary` have their own behavior and validation scope.
