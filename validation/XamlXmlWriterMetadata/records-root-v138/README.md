# Independent utility verifier receipt

`reproduction-receipt.json` records PASS for the independent C# verifier of the `XamlXmlWriterMetadata` utility, with acceptance status HOLD. It reports canonical metadata extraction and self-comparison, eight independently invoked negative controls, five immutable-scope argument rejections, and 203 guarded historical files. The metadata scope is one `System.Xaml.XamlXmlWriter` type with 19 declared rows, extracted from Microsoft WindowsDesktop reference version 10.0.13.

This evidence validates the isolated metadata utility and comparator checks only. It does not build or execute the product writer, inspect writer method bodies or private state, or establish product behavior/parity. Real source and actual product `System.Xaml.dll` artifacts remain necessary for acceptance. The existing historical evidence was preserved; this run's receipt is in `reproduction-receipt.json`.
