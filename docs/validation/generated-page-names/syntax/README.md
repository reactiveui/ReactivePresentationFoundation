# Genuine WPF Name syntax

Independent standard WPF Page/BAML compilation against Microsoft.WindowsDesktop.App.Ref10.0.13 established these actual results before compiler edits:

| Input | Result |
| --- | --- |
| Literal `Name="PlainName"` | Strict0warnings/errors; actual generated internal Border field and code-behind field reference compile; Page.baml produced |
| `Name=""` | MC3010:invalid name |
| `Name="{Binding SomeName}"` | MC3079:markup extensions forbidden for Name/Uid |
| `x:Name="A" Name="B"` | MC3024:Name property set twice |

[plain.txt](plain.txt), [empty.txt](empty.txt), [binding.txt](binding.txt) and [both.txt](both.txt) retain each frozen project/XAML/code-behind, exact diagnostics and source checks. [plain-generated-field.txt](plain-generated-field.txt) contains actual generated source and output digests. [provenance.txt](provenance.txt) records SDK/reference pins, isolation and reproduction.

The invalid-markup results do not redefine programmatic runtime Name assignment or binding. No same-value A/A duplicate case or native WPF UI execution is inferred. These standalone builds enforce compiler warnings as errors, while local empty build imports deliberately exclude RPF-specific analyzer policy. No RPF product was referenced or edited by this matrix.

`package.sha256` guards the compact package. `raw-inputs.sha256` pins original sources, logs, binlogs and resolution assets retained locally; no binary or Microsoft implementation body is included.
