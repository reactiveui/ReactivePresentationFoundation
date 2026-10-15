# Dependency-property identity validation

This bounded feature adds `GlobalIndex`, `IsValidType(object)` and the canonical
`GetHashCode`/`ToString` overrides. It does not certify complete property-system
or WPF parity. The clean-room specification is the Microsoft WindowsBase
10.0.13 public metadata and XML documentation; no implementation bodies were
read. Native WPF was not executed.

The [current combined integration](root/README.md) includes canonical callback
annotations, actual RPF SDK admission and 1,823 passing local tests. Its
[independent evidence](root-independent/README.md) records final private assembly
owners, unchanged callers, allocations and exact public metadata. The isolated
worker results below remain historical and use different products.

The isolated worker started at commit
`14b2d7b97fd5ec56ba7b5546a527465e8f579b4e`. Its original property-system source
matches the previously frozen `final-007` products. The baseline uses that
`RPF.WindowsBase.dll` (`c2f30abdc5f3e76b8b348712478b7ff13bda82aaba53b408215d5f04a49a57ef`)
and its actual WindowsBase facade and managed runtime dependencies. The updated
WindowsBase product is
`feff4dfad2af8df369e3e8ab7cb464138848fbb23c54d60a439fd79bcd6b698f`.
This is an isolated feature product; later combined integration must receive
its own validation and product guards.

The frozen genuine WPF caller DLL is
`87cc08bec35f1c3a07aa9171db2785a3f31aa129f507c2690e55ce4db21e6aa9`.
Its build references are recorded. Its bytes remain unchanged between actual
baseline and updated runs. The observer uses a private assembly context and
executes the actual caller methods. Baseline `Common` passes, `Index` and
`TypeOnly` throw the expected missing-member exceptions, and `Representations`
reports marker 1. The updated product returns marker 31 for all four, with
process exit 0. Baseline unavailable measurements are exceptions, not zero
allocation measurements. The eight updated allocation actors all exit 0.

`records/reference-declarations.json` and `candidate-declarations.json` match
byte-for-byte for the five selected declaration rows. The candidate metadata
was freshly decoded from the measured DLL. The full audit input is retained;
its unrelated, historical supporting-type baseline is not updated here.

The strict product build and strict .NET 10 test build pass with zero warnings
and errors. The unchanged, frozen 137-test WindowsBase actor passes against the
updated product. The freshly compiled actor passes 144/144 with zero skips or
failures, including seven new tests covering concurrent uniqueness, aliases and
metadata, CLR/null/nullable/enum compatibility, callback independence and
exceptions, collection of dead registrations, and reentrant metadata application
observing stable dictionary identity. Both observed test process exits are 0.
The full historical worker test TRX is included as `.trx.txt` so the repository's
generated-report ignore rule does not omit it. Its bytes and hash are unchanged.
Allocation observations and their limits are
explained in the [user guide](../../dependency-property-identities.md).

`records/setup` preserves unsuccessful observer/build setup attempts. The first
observer used the default assembly context and hit the host WindowsBase identity
mismatch. Its four files named `.exit` contain raw exception JSON rather than
usable process-status records; they are excluded from proof. The actual baseline
is the corrected private-context run in `records/baseline`, with separate valid
JSON and numeric exit files. Initial strict tests also caught analyzer issues;
the first test build attempted unavailable framework references because it
omitted `-f net10.0`. All failures remain alongside the final successful builds.

The SHA-256 ledgers retain the worker's original artifact paths for provenance.
They describe immutable private product/actor closures, not redistributed
Microsoft reference binaries. `files.sha256` uses paths relative to this
directory and covers the published evidence. Validation ran on Linux x64 with
.NET 10; Windows and macOS remain unverified.
