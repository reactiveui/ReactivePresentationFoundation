# Run only on disposable GitHub-hosted machines. Local runs can supply a pre-trusted
# certificate directly to the test executable as described in README.md.
$ErrorActionPreference = 'Stop'
if ($env:RPF_RUNNER_ENVIRONMENT -ne 'github-hosted' -or !$env:RUNNER_TEMP) {
    throw 'This script requires a disposable GitHub-hosted runner.'
}

$filter = '/*/*/(BitmapComponentAssemblyContractTests|HttpColorContextContractTests|BitmapImageHttpContractTests|ColorConvertedBitmapExtensionContractTests)/*'
$projects = @('tests/RPF.Wpf.Skia.Tests')
if ($IsWindows) {
    $projects += 'tests/BitmapSourcePixelOracle'
}

# Build before any test trust is installed.
foreach ($project in $projects) {
    [string[]]$target = if ($project -eq 'tests/BitmapSourcePixelOracle') { @('-p:RPFBitmapWpf11=true') } else { @('-f', 'net11.0') }
    dotnet build $project -c Release @target
    if ($LASTEXITCODE) { throw "Build failed for $project" }
}

$folder = [IO.Directory]::CreateTempSubdirectory('bitmap-tls-')
$public = Join-Path $folder.FullName 'server.pem'
$private = Join-Path $folder.FullName 'server.pfx'
$key = [Security.Cryptography.RSA]::Create(3072)
$previous = $env:SSL_CERT_FILE
try {
    $request = [Security.Cryptography.X509Certificates.CertificateRequest]::new(
        'CN=127.0.0.1', $key, [Security.Cryptography.HashAlgorithmName]::SHA256,
        [Security.Cryptography.RSASignaturePadding]::Pkcs1)
    $names = [Security.Cryptography.X509Certificates.SubjectAlternativeNameBuilder]::new()
    $names.AddIpAddress([Net.IPAddress]::Loopback)
    $request.CertificateExtensions.Add($names.Build())
    $request.CertificateExtensions.Add([Security.Cryptography.X509Certificates.X509BasicConstraintsExtension]::new($false, $false, 0, $true))
    $usage = [Security.Cryptography.OidCollection]::new()
    [void]$usage.Add([Security.Cryptography.Oid]::new('1.3.6.1.5.5.7.3.1'))
    $request.CertificateExtensions.Add([Security.Cryptography.X509Certificates.X509EnhancedKeyUsageExtension]::new($usage, $false))
    $now = [DateTimeOffset]::UtcNow
    $leaf = $request.CreateSelfSigned($now.AddMinutes(-5), $now.AddHours(1))
    [IO.File]::WriteAllText($public, $leaf.ExportCertificatePem())
    [IO.File]::WriteAllBytes($private, $leaf.Export([Security.Cryptography.X509Certificates.X509ContentType]::Pfx, ''))
    $env:RPF_HTTPS_TEST_CERTIFICATE = $private
    if ($IsWindows) {
        # CurrentUser root changes can wait on an interactive confirmation dialog.
        # The hosted VM is disposable and only receives the public server leaf.
        Write-Host 'Installing the one-hour loopback server leaf on the hosted Windows VM'
        $store = [Security.Cryptography.X509Certificates.X509Store]::new('Root', 'LocalMachine')
        $store.Open([Security.Cryptography.X509Certificates.OpenFlags]::ReadWrite)
        $identity = [Security.Cryptography.X509Certificates.X509Certificate2]::CreateFromPem($leaf.ExportCertificatePem())
        $store.Add($identity)
    } elseif ($IsMacOS) {
        # The client validates the chain and the subject name separately. Only the
        # non-CA leaf with serverAuth and the loopback IP SAN is installed.
        sudo security add-trusted-cert -d -r trustRoot -k /Library/Keychains/System.keychain $public
        if ($LASTEXITCODE) { throw 'Could not trust the loopback certificate.' }
        $installed = $true
        security verify-cert -c $public -p basic
        if ($LASTEXITCODE) { throw 'The certificate chain is not trusted by macOS.' }
        security verify-cert -c $public -p ssl -s 127.0.0.1
        if ($LASTEXITCODE) { throw 'The loopback identity failed macOS verification.' }
    } else {
        $env:SSL_CERT_FILE = $public
    }

    foreach ($project in $projects) {
        [string[]]$target = if ($project -eq 'tests/BitmapSourcePixelOracle') { @('-p:RPFBitmapWpf11=true') } else { @('-f', 'net11.0') }
        foreach ($protocol in 'None', 'Tls12') {
            Write-Host "Testing $project with server protocol $protocol"
            $env:RPF_BITMAP_SERVER_PROTOCOL = $protocol
            $results = "artifacts/test-results/native-xaml/$(Split-Path $project -Leaf)-$protocol"
            dotnet test --project $project -c Release @target --no-build --results-directory $results -- --treenode-filter $filter --report-trx
            if ($LASTEXITCODE) { throw "Tests failed for $project ($protocol)" }
            $report = Get-ChildItem -LiteralPath $results -Filter '*.trx' -File -ErrorAction Stop
            if ($report.Count -ne 1) { throw "Expected one TRX report for $project ($protocol)" }
            $summary = ([xml](Get-Content -Raw -LiteralPath $report.FullName)).TestRun.ResultSummary.Counters
            if ([int]$summary.passed -lt 60 -or $summary.passed -ne $summary.total) {
                throw "Incomplete bitmap transport coverage for $project ($protocol)."
            }
        }
    }
} finally {
    try {
        if ($store -and $identity) {
            Write-Host 'Removing the loopback server leaf from the hosted Windows VM'
            $store.Remove($identity)
        }
        if ($installed) {
            Write-Host 'Resetting trust for the temporary loopback server leaf'
            sudo security add-trusted-cert -d -r unspecified -k /Library/Keychains/System.keychain $public
            if ($LASTEXITCODE) { throw 'Failed to restore default trust evaluation.' }
            Write-Host 'Removing the temporary loopback public certificate'
            sudo security delete-certificate -Z $leaf.Thumbprint /Library/Keychains/System.keychain
            if ($LASTEXITCODE) { throw 'Failed to remove loopback certificate.' }
            # Check the chain again in a fresh process after removing the public certificate.
            $check = Start-Process -FilePath /usr/bin/security -ArgumentList @('verify-cert', '-c', $public, '-p', 'ssl', '-s', '127.0.0.1') -NoNewWindow -Wait -PassThru
            if ($check.ExitCode -eq 0) { throw 'The temporary leaf is still trusted.' }
            Write-Host 'The runner rejected the removed certificate as expected.'
        }
    } finally {
        if ($identity) { $identity.Dispose() }
        if ($store) { $store.Dispose() }
        if ($leaf) { $leaf.Dispose() }
        $key.Dispose()
        $env:SSL_CERT_FILE = $previous
        $env:RPF_HTTPS_TEST_CERTIFICATE = $null
        $env:RPF_BITMAP_SERVER_PROTOCOL = $null
        [IO.File]::Delete($private)
        [IO.File]::Delete($public)
        $folder.Delete()
    }
}
