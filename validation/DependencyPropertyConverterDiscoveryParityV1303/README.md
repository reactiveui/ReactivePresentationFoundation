# DependencyProperty converter discovery V1303

Accepted against frozen recovery-v1310 on .NET 10.0.13; V1283 and its frozen V1295 qualified-conversion evidence are unchanged. The [dated discovery seal](../../docs/validation/dependency-property-converter-discovery-2026-10-17/README.md) retains this fixture's build/run receipts and the shared six-module actor proof with all 1,052 captured PDB source documents.

The genuine caller compiled against the official Windows Desktop 10.0.13 reference pack. CallerHost ran that unchanged caller against the six physical candidate assemblies and rejected assembly fallback. No production source is linked into the fixture. The bounded caller-launcher exited 0 with no timeout/error and reported PASS.

Checks the exact TypeConverterAttribute string, canonical assembly-qualified type binding, TypeDescriptor.GetConverter discovery of the real PresentationFramework converter, and qualified lookup through ITypeDescriptorContext / IXamlTypeResolver returning the registered property identity.

Pinned WindowsBase.dll reference metadata contains `System.Windows.Markup.DependencyPropertyConverter, PresentationFramework, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35, Custom=null`. The retained DependencyProperty.cs guidance uses BuildInfo constants for the same identity. The candidate PresentationFramework uses AssemblyVersion 10.0.0.0 and the matching Microsoft WPF public key. The passing caller explicitly establishes canonical v4 binding to the physical candidate v10 assembly before discovery.

The only product change is the DependencyProperty TypeConverterAttribute string; no new executable product code means changed executable line/branch coverage is N/A. Strict framework-first and facade-net10 builds each recorded zero warnings/errors. No ambient, BAML, all-framework or full dependency-property certification is claimed. Other pending recovery-v1310 features in shared source/harness evidence are identity evidence only. DependencyPropertyValueSerializer is outside this fixture's scope.
