# Genuine WPF HTTP ResourceDictionary.Source oracle

Windows WPF 10.0.13 results on 2026-11-05: **46 passed** in the regular matrix, **1 passed** in a fresh process for converter initialization, **4 passed** in separate fresh processes for the navigation-type switch, and **1 passed** for page errors with the opt-out enabled. The project pins both shared frameworks to 10.0.13 with roll-forward disabled and uses the existing STA dispatcher executor. Every assertion uses TUnit. Each test serves its own deterministic responses from an ephemeral IPv4 loopback TCP listener. No external network server, trust change or URL reservation is needed.

Run from the repository root:

```powershell
dotnet run --project validation/HttpResourceDictionarySourceOracle -- --coverage --coverage-output-format cobertura --results-directory validation/HttpResourceDictionarySourceOracle/results
dotnet run --project validation/HttpResourceDictionarySourceOracle -- --treenode-filter '/*/*/ColdConverterTests/FreshProcessConverterInitialization' --coverage --coverage-output-format cobertura --results-directory validation/HttpResourceDictionarySourceOracle/results-cold
dotnet run --project validation/HttpResourceDictionarySourceOracle -- --treenode-filter '/*/*/PageContentErrorTests/OptOutErrorChains' --minimum-expected-tests 1
```

The cold case is explicit because it must be the sole test in a fresh process. It checks that WPF's converter registry initially contains zero entries; do not run it after tests that initialize `Application`. Coverage files were produced and inspected through Mtpunittestmcp. The coverage collector excludes the test assembly, so the reports contain no production coverage; this project references genuine WPF rather than RPF.

## MIME and extension selection

These observations concern `ResourceDictionary.Source`, after `Application`'s static initializer registers its converters. They differ from the existing `HttpDocumentSourceOracle` document/page entry-point MIME observations.

| HTTP response | Dictionary result |
| --- | --- |
| `application/xaml+xml`, `.bin` or `.txt` | Loads |
| `APPLICATION/XAML+XML`, `.bin` | Loads |
| `application/xaml+xml; charset=utf-8`, `.xaml` | Loads |
| `Application/Xaml+Xml; Charset=UTF-8`, `.xaml` | Loads |
| `application/vnd.ms-package.xps-resourcedictionary+xml`, `.bin`, with or without `; charset=utf-8` | Loads |
| `text/plain`, `.xaml` or `.XAML` | Loads |
| `text/plain; charset=utf-8`, `.xaml` | Loads |
| `application/octet-stream`, `.xaml` | Loads |
| `text/plain`, `.bin` or `.fpage` | Generic dictionary load failure |
| `application/octet-stream`, `.bin` | Generic dictionary load failure |
| `application/json`, `.xaml` | Generic dictionary load failure |
| Missing or empty `Content-Type`, `.xaml` | Loads |
| Missing or empty `Content-Type`, `.baml` | External BAML failure |
| Explicit `text/plain` or `application/octet-stream`, `.baml` | Generic dictionary load failure |
| Explicit `application/baml+xml`, `.bin` | External BAML failure |
| 404 or 500 | `WebException`, `ProtocolError`, corresponding response status |
| 204 with empty body, or malformed XAML | `XamlParseException` |
| Valid XAML whose root is `FixedPage` | Generic dictionary load failure |

The generic failure is `InvalidOperationException` with `ResourceDictionary LoadFrom operation failed with URI '{source}'.` The external BAML failure is `InvalidOperationException` with `Navigation to BAML outside of the application is not supported.` The oracle deliberately serves XML text in BAML routes to verify converter selection before BAML parsing.

Every attempted source assignment records `Source` and clears local entries before failure. The receiver's `IUriContext.BaseUri` is unchanged. Failed loads retain existing merged dictionaries and their object identities; successful loads replace them with the loaded dictionary's merges.

## Redirects and nested base URIs

The same redirect behavior is asserted through five public entry points: direct `ResourceDictionary.Source`, normal `XamlReader.Load`, restrictive `XamlReader.Load`, `DocumentReference.GetDocument(false)` loading a `FixedDocument`, and `PageContent.GetPageRoot(false)` loading a `FixedPage`.

The outer base is `/roots/root.xaml`; relative dictionary source `../dict/redirect.xaml` returns 302 to `/target/final.xaml`. Its payload contains merged dictionary source `child.xaml`. WPF requests `/dict/child.xaml`. The nested dictionary's `IUriContext.BaseUri` remains `/dict/redirect.xaml`, even though the response body came from `/target/final.xaml`. The receiving sourced dictionary keeps its original `/roots/root.xaml` base and its relative `Source` spelling.

## Restrictive reader observation

A dictionary containing a standard brush and a custom `PolicyProbe` object loads both resources through direct source assignment and normal XAML loading. Restrictive XAML loading and a nested HTTP dictionary under `DocumentReference` throw an unwrapped `NullReferenceException` inside genuine WPF's loader. `PageContent` returns null for the same payload. All three restrictive cases assert that the dictionary HTTP request occurred. This pins a concrete WPF behavior for this payload; it does not establish the behavior of every excluded XAML type, or prescribe reproducing WPF's internal exception in RPF.

`TwoLevelNestedReaderPolicy` separately checks the two-level chain used by the RPF HTTP fixture: the root sources `../dict/policy-parent.xaml`, which merges `policy.xaml`, whose payload contains the brush and custom resource. Direct and normal loading again succeed. Restrictive loading and `DocumentReference` both throw outer `System.NullReferenceException` with no inner exception; `PageContent` returns null without throwing. All five cases assert the exact request sequence containing both `/dict/policy-parent.xaml` and `/dict/policy.xaml`, preceded by `/roots/root.xaml` for document/page entry points. The original one-level cases remain in the matrix.

`PagePolicyReturnsNullRoot` directly asserts the result of `PageContent.GetPageRoot(false)` for each policy chain. The result itself is null; this is not an artifact of projecting `?.Resources`. The test also confirms that the served root starts with `FixedPage`. The installed serviced WPF 10.0.13 runtime catches an outer `NullReferenceException` from the page's validating loader and returns null unless the navigation-type restriction opt-out is enabled. This catch is present in the [serviced PageContent source](https://source.dot.net/presentationframework/System/Windows/Documents/PageContent.cs.html), but absent from the older GitHub v10.0.13 tag. `DocumentReference` does not have this catch. Separate fresh-process probes established that the opt-out causes the exception to propagate and that a reflection-wrapped exception still propagates with either switch setting.

## Cold converter ordering

The isolated test first requests a missing dictionary while the converter registry is empty and observes `WebException`. It then requests valid HTTP XAML and observes the generic dictionary load failure, with the registry still empty. Both attempts record the selected `Source`, clear local entries and preserve old merges. After explicitly running the `Application` static initializer, assigning the same valid source requests it again and succeeds, replacing old merges. Thus network response acquisition precedes converter lookup, and failure does not cache a successful dictionary.

Only genuine WPF on Windows was executed. This oracle does not claim RPF parity, Linux/macOS execution, Native AOT support, TLS behavior, authentication, proxy behavior or cookie parity.

## Navigation-type switch and first-use caching

`NavigationPolicySwitchTests` measures `Switch.System.Windows.Markup.OptOutOfNavigationTypeRestrictiveXamlBlock` through `PageContent.GetPageRoot(false)`. The HTTP `FixedPage` root uses `ResourceDictionary.Source` to load `navigation-policy.xaml`. That dictionary contains a keyed `Grid` with one `MediaElement` child. This is separate from the custom `PolicyProbe` payload: the switch controls a navigation-type category, and these tests establish the behavior of `MediaElement` specifically.

| Setting before first load | Setting after first load | First grid children | Second grid children |
| --- | --- | --- | --- |
| Unset | No second load | 0 | — |
| `true` | No second load | 1 (`MediaElement`) | — |
| `false` | `true` | 0 | 0 |
| `true` | `false` | 1 (`MediaElement`) | 1 (`MediaElement`) |

Every case asserts that the switch was initially unset in its fresh process. Initial settings are applied before the `Application` static initializer and first page load. Cache cases confirm `AppContext.TryGetSwitch` reports the changed value, then create a new `PageContent` and assert that both page and dictionary are fetched again. WPF retains the initial policy decision for the second load.

Each explicit test must run alone in its own process. This PowerShell loop launches four independent runs; do not replace the filter with the entire class or combine these methods in one process:

```powershell
foreach ($switchTest in @('DefaultNavigationPolicy', 'OptOutBeforeFirstUse', 'FalseThenTrueRemainsRestricted', 'TrueThenFalseRemainsOptedOut')) {
    dotnet run --project validation/HttpResourceDictionarySourceOracle -- --treenode-filter "/*/*/NavigationPolicySwitchTests/$switchTest" --coverage --coverage-output-format cobertura --results-directory validation/HttpResourceDictionarySourceOracle/results
    if ($LASTEXITCODE -ne 0) { throw "Switch oracle failed: $switchTest" }
}
```

The switch changes exist only in each oracle process. No registry or machine-wide setting is changed.
