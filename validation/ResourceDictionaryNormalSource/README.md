# Normal ResourceDictionary.Source oracle

`Oracle.csproj` runs the shared `ResourceDictionaryNormalSourceTests` against genuine WPF and the .NET 10.0.13 Windows Desktop runtime with runtime roll-forward disabled. The same source is compiled by the RPF presentation tests.

Rejected loose-source cases run in isolated TUnit child processes for the WPF oracle. WPF retains some rejected source streams; the parent deletes the child-owned loose files after process termination has closed their handles. The RPF tests run these same assertions directly and dispose their fixtures normally. No forced garbage collection is used for cleanup.

The assertions cover loose page implicit/lazy resources, unrestricted versus restrictive custom CLR values, base URI retention, nested dictionary sources, eager failure mutation, MIME conversion, registered package parts, package boundaries, and WPF's source-adopted merged collection identity and notification owner behavior.

`ResourceDictionarySourceFallbackTests` is RPF-only coverage for the additive registered factory extension, independent constructor-scheduled loads, synchronous cycle rejection, and closing file streams after parser failures. The latter two are deliberate robustness differences from WPF; they are not asserted as WPF parity.

The normal source fallback uses the existing XAML schema and object writer. This oracle does not establish Native AOT support for arbitrary custom CLR XAML values. HTTP, site-of-origin resource loading, application resource discovery, and BAML decoding remain outside this source loader's supported transports; a missing default application resource reports WPF's `IOException`.

The isolated rejected-file cases explicitly initialize WPF's `Application` type, which registers its XAML and BAML MIME converters. Before that initialization, a fresh WPF process can report a generic dictionary conversion failure instead; the RPF fallback currently does not model this initialization-dependent distinction.
