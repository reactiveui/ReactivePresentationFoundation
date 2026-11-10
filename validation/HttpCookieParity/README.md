# HTTP document cookie parity

This project runs the same TUnit cases as `HttpDocumentSourceOracle` against RPF.
Each case loads two HTTP sources from a private loopback server, using each
combination of `DocumentReference` and `PageContent`. The server sets a session
cookie on the first response and checks that the second request sends it.

From the repository root, run the RPF cases with:

```powershell
dotnet test --project validation/HttpCookieParity/HttpCookieParity.csproj --configuration Release
```

On Windows, compare with WPF 10.0.13 using:

```powershell
dotnet test --project validation/HttpDocumentSourceOracle/HttpDocumentSourceOracle.csproj --configuration Release -- --treenode-filter '/*/*/HttpDocumentCookieTests/*'
```

On 2026-11-10, the WPF cases passed 4 of 4 on Windows. The RPF cases failed
4 of 4 on Windows and Fedora: the second request did not carry the cookie. This is an
observed parity gap, so a failing RPF run is meaningful and must not be
treated as a passing parity result.

The cases cover synchronous loads and a single path-scoped session cookie.
They do not establish behavior for asynchronous loads, redirects, cookie
expiry, domain and path isolation, concurrency, persistence, browser
integration, or HTTPS. The broader HTTP source cases are documented in
`../HttpDocumentSourceOracle/README.md`.
