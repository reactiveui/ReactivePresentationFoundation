# Genuine WPF HTTP document source oracle

Run on Windows using `dotnet run --project validation/HttpDocumentSourceOracle -- --coverage --coverage-output-format cobertura`.
Both Microsoft.NETCore.App and Microsoft.WindowsDesktop.App are pinned to 10.0.13 with roll-forward disabled. Tests run through the existing STA dispatcher executor and use TUnit assertions. Each case starts a private TCP listener bound only to IPv4 loopback and an ephemeral port. There is no external network dependency or certificate/trust configuration change.

Windows result: 56 passed, 0 failed, 0 skipped (2026-11-04 session; host local clock may advance into 2026-11-05).

The same observations hold for DocumentReference.GetDocument(false) and PageContent.GetPageRoot(false):

| Response | Outcome |
| --- | --- |
| 200, application/xaml+xml, .bin or .txt | Loads the expected root |
| 200, APPLICATION/XAML+XML, .bin | Loads the expected root |
| 200, application/xaml+xml; charset=utf-8, .bin or .xaml | ApplicationException |
| 200, Application/Xaml+Xml; Charset=UTF-8, .bin or .xaml | ApplicationException |
| 200, application/vnd.ms-package.xps-fixedpage+xml, .bin | Loads either the FixedPage or FixedDocument root |
| 200, application/vnd.ms-package.xps-fixeddocument+xml, .bin | Loads either the FixedPage or FixedDocument root |
| 200, application/vnd.ms-package.xps-fixeddocumentsequence+xml, .bin | Loads either the FixedPage or FixedDocument root |
| 200, any of the three XPS media types above with ; charset=utf-8, .bin | ApplicationException |
| 200, text/plain, .xaml | Loads using extension fallback |
| 200, text/plain; charset=utf-8, .xaml | Loads using extension fallback |
| 200, text/plain; charset=utf-8, .bin | ApplicationException |
| 200, application/octet-stream, .xaml | Loads using extension fallback |
| 200, text/plain, .txt | ApplicationException |
| 200, application/json, .xaml | ApplicationException |
| 200, text/plain, .fdoc for document / .fpage for page | ApplicationException |
| 201, application/xaml+xml | Loads |
| 204, application/xaml+xml, empty body | XamlParseException |
| 404 | WebException, ProtocolError, response status NotFound |
| 500 | WebException, ProtocolError, response status InternalServerError |
| 302 to /target/final.bin with application/xaml+xml | Follows redirect and loads |
| 302 to a text/plain .xaml response | Loads even when the original URI ends in .bin |
| 302 to a text/plain .bin response | ApplicationException even when the original URI ends in .xaml |

Successful loaded roots have IUriContext.BaseUri equal to the resolved ORIGINAL requested source URI, including for redirects. Relative nested/ok.bin sources resolve against an explicitly assigned IUriContext.BaseUri and the resolved absolute source becomes the loaded root BaseUri. Tests verify received request paths as well as results.

The four `PageContentHttpAsyncTests` also pass against genuine WPF on Windows and, through `validation/PageContentHttpAsyncParity`, against RPF on Windows and Fedora 45. They cover deferred first completion, synchronous cache reuse, forced reload, MIME error completion, protocol errors on the dispatcher, and cancellation before dispatch.

The four `HttpDocumentCookieTests` pass against WPF 10.0.13: a session cookie from one document or page source is sent to a subsequent matching document or page source. RPF currently does not share these cookies. This probe uses a unique loopback path per case; browser integration, persistence, redirects and HTTPS are not established by it.

Limits: this oracle verifies HTTP. HTTPS success, TLS validation, package transport/boundary enforcement, authentication, proxy behavior, cancellation, malformed redirects, response disposal and resource URI traversal are not tested. A successful HTTPS oracle would require a trusted localhost certificate; no certificate validation bypass or trust-store mutation was introduced. Package-before-request enforcement belongs to the RPF implementation and regression tests rather than the genuine WPF transport oracle. Linux/macOS cannot run genuine WPF and were not run.

The Mtpunittestmcp coverage tools were consulted against the generated Cobertura report. This test-only oracle has no instrumented production module, so the report has no coverage data; its 56 TUnit cases passed independently of coverage collection.
