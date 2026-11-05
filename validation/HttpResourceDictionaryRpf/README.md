# HTTP resource dictionary regressions

This portable TUnit assembly checks `ResourceDictionary.Source` HTTP loading with initialized application converters. It covers direct and ordinary `XamlReader` loading, restrictive `XamlReader` loading, and HTTP `DocumentReference` / `PageContent` roots with nested remote dictionaries.

The assertions preserve WPF 10.0.13 behavior: dictionary MIME parameters are accepted; `text/plain` and `application/octet-stream` use extension fallback; the final response URI supplies the fallback extension while the original requested URI supplies nested paths. Failed loads record the new source, clear local entries, and retain old merged dictionary references. HTTP 404/500 failures carry protocol `WebException` responses. Other cases cover external BAML, wrong roots, malformed and empty XML, package boundaries before network access, and cleanup after failed loads.

Every test owns an ephemeral IPv4 loopback listener with a 30 second lifetime and bounded request headers. Listeners, accepted clients, streams, HTTP error responses, and the package registration are disposed. A dedicated dispatcher executor keeps each test's thread-affine objects on their owning dispatcher.

The 47 regular cases passed on Windows and Fedora 45, as did the isolated cold-converter case and all four navigation-switch cases. The default and opt-out page-policy cases also passed in separate processes on both platforms. The macOS target cross-compiled on Windows; macOS runtime and Native AOT behavior were not verified.

Build and run from the repository root with outputs isolated from other work:

```powershell
dotnet run --project validation/HttpResourceDictionaryRpf/HttpResourceDictionaryRpf.csproj --artifacts-path validation/HttpResourceDictionaryRpf/.artifacts -p:RPFWpfGeneratorRoot=C:/Projects/GitHub/ReactiveUI/RPF/validation/HttpResourceDictionaryRpf/.artifacts/generators -- --minimum-expected-tests 47 --coverage --coverage-output-format cobertura --results-directory validation/HttpResourceDictionaryRpf/results
```

The explicit cold converter test must run alone in a fresh process, before the application converter registry is initialized. Repeat the command with `--treenode-filter '/*/*/*/ColdConverterProcessFetchesBeforeConverterSelection' --minimum-expected-tests 1` in place of the warm suite runner arguments.

The standalone restrictive dictionary case invokes the existing private dictionary parser because RPF does not yet expose WPF's three-argument restrictive `XamlReader.Load` overload. The document and page cases exercise restrictive loading through their public APIs.

Custom members use the genuine oracle's exact route and markup. WPF's restrictive dictionary and document paths throw `NullReferenceException` for this filtered custom member, and its page path returns null. These measured outcomes are asserted explicitly; the separate normal-reader test also checks custom resources through two remote dictionary levels.

Two additional explicit tests check the process-cached navigation guard. Run each filter alone in a fresh process, using the same project and isolated output arguments above:

```powershell
dotnet run --project validation/HttpResourceDictionaryRpf/HttpResourceDictionaryRpf.csproj --artifacts-path validation/HttpResourceDictionaryRpf/.artifacts -p:RPFWpfGeneratorRoot=C:/Projects/GitHub/ReactiveUI/RPF/validation/HttpResourceDictionaryRpf/.artifacts/generators -- --treenode-filter '/*/*/*/DefaultPagePolicyProcess' --minimum-expected-tests 1
dotnet run --project validation/HttpResourceDictionaryRpf/HttpResourceDictionaryRpf.csproj --artifacts-path validation/HttpResourceDictionaryRpf/.artifacts -p:RPFWpfGeneratorRoot=C:/Projects/GitHub/ReactiveUI/RPF/validation/HttpResourceDictionaryRpf/.artifacts/generators -- --treenode-filter '/*/*/*/OptOutPagePolicyProcess' --minimum-expected-tests 1
```

The default case leaves the switch unset. The opt-out case sets `Switch.System.Windows.Markup.OptOutOfNavigationTypeRestrictiveXamlBlock` before reader access. Both check one-level and two-level direct null-reference errors, an external implicitly allowed dependency object's setter that raises a reflection-wrapped null-reference error, malformed XML, and top-level/nested HTTP 404 errors. The external setter wrapper must propagate in both processes. A top-level HTTP 404 throws `WebException`; a nested HTTP 404 throws `XamlParseException` retaining the original `WebException` as its direct inner exception. Both paths check the exact HTTP response type, 404 status, and response URI. Do not select both tests in the same invocation; WPF caches the switch on first access.

Four explicit `NavigationPolicySwitchTests` independently check the genuine WPF MediaElement behavior: an unset switch filters the child, `true` allows it, and changing either initial value after first use retains the initial decision. The two cache cases verify that both the page and its dictionary are fetched again after the change. Each test must run alone in a fresh process; this PowerShell loop starts four separate runs:

```powershell
foreach ($switchTest in @('DefaultNavigationPolicy', 'OptOutBeforeFirstUse', 'FalseThenTrueRemainsRestricted', 'TrueThenFalseRemainsOptedOut')) {
    dotnet run --project validation/HttpResourceDictionaryRpf/HttpResourceDictionaryRpf.csproj --artifacts-path validation/HttpResourceDictionaryRpf/.artifacts -p:RPFWpfGeneratorRoot=C:/Projects/GitHub/ReactiveUI/RPF/validation/HttpResourceDictionaryRpf/.artifacts/generators -- --treenode-filter "/*/*/NavigationPolicySwitchTests/$switchTest" --minimum-expected-tests 1
    if ($LASTEXITCODE -ne 0) { throw "Navigation switch test failed: $switchTest" }
}
```

Use an absolute generator root appropriate to the local checkout on other hosts. The focused suite does not replace the full presentation test assembly or cold converter registration probes. Genuine WPF observations are maintained independently in `validation/HttpResourceDictionarySourceOracle`.
