# XAML node types

`System.Xaml.XamlNodeType` is a public enum with `byte` storage. It identifies the kind of node in a XAML node stream using the canonical values below.

| Member | Value | Meaning |
| --- | --- | --- |
| `None` | 0 | No node is selected. |
| `StartObject` | 1 | An object begins. |
| `GetObject` | 2 | An existing object is obtained. |
| `EndObject` | 3 | An object ends. |
| `StartMember` | 4 | A member begins. |
| `EndMember` | 5 | A member ends. |
| `Value` | 6 | A value is supplied. |
| `NamespaceDeclaration` | 7 | A namespace is declared. |

The default value is `None`. The enum has no `FlagsAttribute`; its named values are node kinds. Byte values 8 through 255 can be represented by casts but have no declared names and fail `Enum.IsDefined`. Standard CLR enum operations provide parsing, formatting, boxing, comparison, and conversion. Numeric parsing accepts representable unnamed byte values; general formatting renders those values numerically.

The [validation receipts](../validation/XamlNodeType/README.md) establish the exact public metadata against the canonical reference and compare an unchanged reference-compiled caller against a genuine managed implementation and the product. The caller exercises all 256 byte values. This is a declaration-only foundation: it adds no parser, reader, writer, loader, or node-stream processing implementation, and the receipts make no integration claim for those components.
