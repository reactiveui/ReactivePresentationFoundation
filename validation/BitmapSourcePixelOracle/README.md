# BitmapSourcePixelOracle

Checks bitmap decoding, conversion, color profiles and downloads against expected pixels.
Other test projects compile many of these source files, so they run on WPF and RPF.

## Run it

On Windows with WPF:

```sh
dotnet test --project validation/BitmapSourcePixelOracle -c Release
dotnet test --project validation/BitmapSourcePixelOracle -c Release -p:RPFBitmapWpf11=true
```

The second command targets WPF 11. A failure means pixels or behavior differ from the expected result.

The HTTPS tests need a test certificate. Set `RPF_HTTPS_TEST_CERTIFICATE` to a `.pfx` file without a password.
On Linux, also set `SSL_CERT_FILE` to its `.pem` file. `Test-BitmapTransport.ps1` helps on Windows.
Set `RPF_WPF_GRAY8_GRID_REFERENCE=1` to run the large Gray8 color test.

To rebuild `ApplicationBitmap.g.resources`:

```sh
dotnet run tools/GenerateApplicationBitmapResources.cs
```
