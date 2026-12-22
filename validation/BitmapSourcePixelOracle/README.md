# Bitmap source pixel oracle resources

Regenerate the stream-valued application resource fixture from the repository root:

```text
dotnet run tools/GenerateApplicationBitmapResources.cs
```

To write a separate copy for comparison, append `-- <output-file>`.

The opt-in HTTPS profile tests need a certificate for `127.0.0.1` that the test process trusts. On Linux, the following creates a disposable certificate and limits trust to the two test processes:

```sh
fixture=$(mktemp -d)
trap 'rm -rf -- "$fixture"' EXIT
openssl req -x509 -newkey rsa:2048 -nodes -days 1 -subj '/CN=127.0.0.1' \
  -addext 'subjectAltName=IP:127.0.0.1' -keyout "$fixture/key.pem" -out "$fixture/cert.pem"
openssl pkcs12 -export -inkey "$fixture/key.pem" -in "$fixture/cert.pem" \
  -out "$fixture/cert.pfx" -passout pass:
export SSL_CERT_FILE="$fixture/cert.pem" RPF_HTTPS_TEST_CERTIFICATE="$fixture/cert.pfx"
dotnet run --project tests/RPF.Media.Tests -c Release -f net10.0 -- \
  --treenode-filter '/*/*/HttpColorContextContractTests/*' --progress off
dotnet run --project tests/RPF.Wpf.Skia.Tests -c Release -f net10.0 -- \
  --treenode-filter '/*/*/ColorConvertedBitmapExtensionContractTests/HttpProfilesProduceConvertedBitmap*' --progress off
```

Without `RPF_HTTPS_TEST_CERTIFICATE`, the HTTPS cases skip; ordinary HTTP cases still run. Windows WPF execution requires separately arranging trust for the test certificate and running the shared oracle fixture; the Linux trust environment variable does not configure Windows certificate trust.

## Bitmap transport and component comparison

The workflow runs four shared TUnit classes on Windows, Ubuntu and macOS. It repeats
them against Windows Desktop 11 on the Windows runner. The existing .NET 10 reference
target remains the default. Select the newer reference with
`dotnet test --project validation/BitmapSourcePixelOracle -c Release -p:RPFBitmapWpf11=true`.
The shared filter is:

```text
/*/*/(BitmapComponentAssemblyContractTests|HttpColorContextContractTests|BitmapImageHttpContractTests|ColorConvertedBitmapExtensionContractTests)/*
```

The hosted-runner script `Test-BitmapTransport.ps1` builds before setting up a short-lived
loopback leaf. The certificate has an IP subject alternative name for 127.0.0.1 only.
The wrong-host case connects to localhost. For manual runs use the IP-only certificate
above, without a localhost DNS name. The untrusted cases create separate leaf certificates
and check that the server accepted a connection but received no HTTP request.

On Linux the script uses process-scoped trust. On hosted Windows it uses the disposable
VM root store and on hosted macOS it trusts the non-CA server leaf and checks its chain and loopback identity.
In a finally block the script removes the Windows trust entry, restores default
trust evaluation on macOS, deletes the Mac certificate and verifies rejection.
It deletes the temporary files on every platform. The clients
retain normal certificate validation. Each job uses platform negotiation first and
then sets `RPF_BITMAP_SERVER_PROTOCOL=Tls12` on the listener. Each report must have
at least 60 passes and no skips or failures.

On 22 December 2026 Windows x64 RPF and Windows Desktop 11.0.0 each passed 53 cases
with no failures and seven skips without a locally trusted certificate. Fedora 45 x64
passed all 60 cases in each mode without skips. The tests cover asynchronous image
completion and failure, profile snapshots and redirects, source and destination profile
rejection, conversion pixels, package and component identities, and resource resolution.
These tests do not measure physical display color accuracy.

## FTP and site-of-origin files

Run the shared transport cases from the repository root. The second command requires
Windows Desktop 11. The FTP listener binds only to loopback and serves an in-memory
bitmap and sRGB profile. No certificate or external FTP service is needed.

```powershell
dotnet test --project tests/RPF.Media.Tests -f net11.0 -c Release -- --treenode-filter "/*/*/ColorConvertedBitmapExtensionSchemeTests/*"
dotnet test --project validation/BitmapSourcePixelOracle -p:RPFBitmapWpf11=true -c Release -- --treenode-filter "/*/*/ColorConvertedBitmapExtensionSchemeTests/*"
```

WPF 11 reports the resolved local filename for missing site-of-origin images and
profiles, including decoded spaces. For FTP, the bitmap decoder reports a protocol
error for a missing file and a connection failure for an unreachable listener.
ColorContext reports both failures as `FileNotFoundException` with the absolute
URI path. WPF uses PASV on IPv4. RPF also tries EPSV first and falls back to PASV.
The success cases compare pixels against local files and check credential handling
and relative URI resolution.

### Failure-path measurements

Windows x64, 22 December 2026. BenchmarkDotNet 0.15.8 ran `SiteOfOriginBenchmarks`
in process in Release with concurrent workstation GC, six warmups and 18 iterations.
Each cell shows the mean and half-width of the 99.9% confidence interval in microseconds.
The baseline used the production code at `9a924bd4` and the same fixtures. The final
paired run followed the builds and separate EventPipe sessions with profiling off.

| Failure | .NET 10.0.15 baseline | Changed | .NET 11.0.0 baseline | Changed |
|---|---:|---:|---:|---:|
| FTP profile, 550 | 1033.21 ± 9.053 | 1035.71 ± 10.803 | 974.22 ± 108.495 | 997.49 ± 6.854 |
| Site image | 21.57 ± 0.378 | 21.15 ± 0.333 | 19.39 ± 0.084 | 18.63 ± 0.078 |
| Site profile, escaped space | 22.59 ± 0.438 | 21.40 ± 0.098 | 19.91 ± 0.097 | 19.71 ± 0.052 |

FTP timings and the .NET 10 image comparison overlap and are inconclusive.
The other site lookups measured lower in this run. The workloads include throwing
and catching the exceptions and exclude rendering and successful loads.

EventPipe sampled 18,000 calls per site case and 1,800 loopback failures per runtime
and version. CPU samples with an RPF media, packaging or FTP frame (inclusive/self)
were 2598/20 and 1344/4 on .NET 10, then 1914/19 and 1417/14 on .NET 11, baseline
and changed respectively. Different trace durations preclude interpreting raw counts
as speedups. GcVerbose attributed approximately 20.2 to 19.8 MB and 22.5 to 18.3 MB
of sampled strings to `TryOpenContentFile` on the two runtimes. The new
`OpenSiteOfOrigin` throw site accounted for 5.5 and 5.0 MB of sampled
`FileNotFoundException` objects. The lookup reuses its resolved path and leaves
message formatting to the exception. Eager interpolation had added a second string.
`FtpDownload.Open` retained protocol buffers (sampled character arrays of 6.9 to 8.8 MB
and 8.2 to 7.1 MB). These sampled totals exclude stacks without a matching RPF frame
and do not imply exact per-call sizes. Reporting the profile error requires translating
the FTP exception while retaining the decoder's original protocol behavior.
