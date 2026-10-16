# BamlLocalizableResourceKey

`System.Windows.Markup.Localizer.BamlLocalizableResourceKey` identifies a localizable resource with three strings: `Uid`, `ClassName`, and `PropertyName`. The public constructor checks those arguments in that order and throws `ArgumentNullException` for the first null argument. It stores their values as given; class names that resemble assembly-qualified names remain intact and are not parsed.

`AssemblyName` returns `null` for every key created through the public constructor. Equality compares all three stored strings, and the hash is the XOR of their component hash codes. Hash values are runtime-process values, so the parity record compares the raw values inside one process across isolated assembly load contexts; it does not normalize or claim cross-process hash stability.

This is the managed key contract. It does not parse BAML or implement the full localization pipeline.

See the [parity validation notes](../validation/BamlLocalizableResourceKeyParity/README.md) for retained metadata, runtime, and coverage evidence.
