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
They do not establish FTP failure parity or physical display color accuracy.
