param([string]$Repository = (Resolve-Path "$PSScriptRoot/../..").Path)

$ErrorActionPreference = 'Stop'
$output = Join-Path $Repository 'artifacts/oracle'
New-Item -ItemType Directory -Force $output | Out-Null
$compiler = Get-ChildItem 'C:/Program Files/Microsoft Visual Studio' -Filter cl.exe -Recurse |
    Where-Object FullName -Like '*Hostx64/x64*' |
    Select-Object -First 1
if (-not $compiler) {
    $compiler = Get-ChildItem 'C:/Program Files/Microsoft Visual Studio' -Filter cl.exe -Recurse |
        Where-Object FullName -Like '*Hostx64\x64*' |
        Select-Object -First 1
}
if (-not $compiler) { throw 'The Windows x64 MSVC C compiler is required.' }
$toolchain = Split-Path (Split-Path (Split-Path (Split-Path $compiler.FullName)))
$msvcLibraries = Join-Path $toolchain 'lib/x64'
if (-not (Test-Path (Join-Path $msvcLibraries 'msvcrt.lib'))) {
    $msvcLibraries = Join-Path $toolchain 'lib/onecore/x64'
}
$sdk = Get-ChildItem 'C:/Program Files (x86)/Windows Kits/10/Lib' -Directory |
    Where-Object { Test-Path (Join-Path $_.FullName 'um/x64/kernel32.lib') } |
    Sort-Object Name -Descending | Select-Object -First 1
$previousLib = $env:LIB
try {
    $env:LIB = "$msvcLibraries;$(Join-Path $sdk.FullName 'um/x64');$(Join-Path $sdk.FullName 'ucrt/x64')"
    & cargo build --manifest-path (Join-Path $Repository 'tests/fixtures/servo-adapter-rust/Cargo.toml') --release --target-dir (Join-Path $output 'servo-rust-build')
    if ($LASTEXITCODE -ne 0) { throw "Rust oracle build failed: $LASTEXITCODE" }
    Copy-Item (Join-Path $output 'servo-rust-build/release/rpf_servo.dll') (Join-Path $output 'rpf_servo_rust.dll')
    & $compiler.FullName /nologo /LD /MD /std:c11 (Join-Path $PSScriptRoot 'mock-engine.c') "/Fo$(Join-Path $output 'mock-engine.obj')" /link "/OUT:$(Join-Path $output 'mock-servo-engine.dll')" "/IMPLIB:$(Join-Path $output 'mock-engine.lib')"
    if ($LASTEXITCODE -ne 0) { throw "Mock engine build failed: $LASTEXITCODE" }
    & $compiler.FullName /nologo /LD /MD /std:c11 /DPOPUP_FIXTURE (Join-Path $PSScriptRoot 'mock-engine.c') "/Fo$(Join-Path $output 'mock-popup-engine.obj')" /link "/OUT:$(Join-Path $output 'mock-popup-engine.dll')" "/IMPLIB:$(Join-Path $output 'mock-popup-engine.lib')"
    if ($LASTEXITCODE -ne 0) { throw "Popup mock engine build failed: $LASTEXITCODE" }
}
finally {
    $env:LIB = $previousLib
}
