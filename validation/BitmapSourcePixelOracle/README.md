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
