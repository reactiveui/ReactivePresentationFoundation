# Pinned WPF XPS validation schemas

These files are unmodified byte-array resource values extracted from dotnet/wpf
commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d` (WPF 10.0.13).
They are licensed under the MIT license by the .NET Foundation; see the repository
LICENSE. The extracted bytes are preserved exactly; attribution is recorded here.

| Resource source | SHA-256 |
| --- | --- |
| [Schemas_S0.resources](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/ReachFramework/Resources/generated/Schemas_S0.resources) | `5CDF6ABE2C660C560ABAE2A82020C8C40CBFCC501127C600B0205BFFBF63027A` |
| [Schemas_DocStructure.resources](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/ReachFramework/Resources/generated/Schemas_DocStructure.resources) | `F7234139E61F6DD28D20EEB6AF1814F1B8D674EAECECC013E4D6663D108EFFFC` |

| Extracted entry | Bytes | SHA-256 |
| --- | ---: | --- |
| `s0schema.xsd` | 48922 | `44A3122FF255718B22EB5A8DDA4211306345FE2E65FB4EDF54A34D3D7D4617AD` |
| `rdkey.xsd` | 703 | `C2634F7C055852D17F62F1D43E217133EF378FBCDFDDF1225A46969547F27BF5` |
| `DocStructure.xsd` | 9323 | `D1BBE65A7D43C44ABC52DDFF4D8E30FE2482A1BCAB59BCE970D6024127FAC0FE` |

Extraction uses `System.Resources.ResourceReader` and writes each entry's `byte[]`
directly, without text decoding or newline conversion. These runtime resource
values differ from the upstream Master XSDs: imports have no `schemaLocation`.
The schema factory disables external resolution. During schema import preprocessing
it supplies `XmlPreloadedResolver(XmlKnownDtds.None)` without a fallback resolver;
this enables System.Xml's built-in XML namespace schema, exactly as WPF's non-null
resolver does, while refusing every external resource. After compilation the
schema resolver is set to null. The XML namespace schema is supplied by the
runtime, not downloaded or reproduced locally. The relevant .NET behavior is in
[Preprocessor.LoadExternals](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Private.Xml/src/System/Xml/Schema/Preprocessor.cs)
and [XmlPreloadedResolver](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Private.Xml/src/System/Xml/Resolvers/XmlPreloadedResolver.cs).

This catalog is an unwired schema-validation foundation. A complete XPS loader
still needs XML compatibility preprocessing, root namespace validation, URI
attribute checks, package/resource validation, and restrictive object loading.
