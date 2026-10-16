# NamespaceMapEntry

`System.Windows.Markup.NamespaceMapEntry` associates an XML namespace, an assembly name, and a CLR namespace. Its parameterless constructor leaves all three properties unset. Its three-argument constructor initializes them in declaration order: `xmlNamespace`, then `assemblyName`, then `clrNamespace`; the first null argument throws `ArgumentNullException` with that parameter's name.

Each property setter rejects a null `value`, including when that property already has a value. For non-null inputs, the first assignment wins: subsequent assignments leave the original value unchanged. Empty strings and whitespace are valid first assignments and therefore also prevent later replacements. This behavior is per-property.

The focused validation compares all 253 recorded outcomes with an independently executed genuine public WindowsBase oracle, including constructor null-order, setter null behavior, first-assignment behavior, subclassing, and a public consumer roundtrip. It also compares the complete selected declaration metadata, including member names and flags, constructor parameter names, and oblivious nullable annotations. See the [validation record](../validation/NamespaceMapEntryParity/README.md) for evidence, identity and coverage details.

The managed Linux run establishes the recorded public managed behavior and contract for the frozen actor. It does not establish Windows rendering or native integration.
