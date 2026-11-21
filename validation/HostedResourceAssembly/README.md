# Native-hosted application resources

This Linux validation host starts .NET with `hostfxr` and invokes the TUnit assertions in
`NativeHostResourceAssemblyProbe` without a managed entry point. Each case runs in a fresh process. The checks verify
that `Assembly.GetEntryAssembly()` is null, that a named component can supply an image and profile without an
application resource assembly, and that assigning `Application.ResourceAssembly` permits unqualified image and profile
resources while rejecting later replacements. The runner also invokes an intentionally failing assertion and requires
it to be reported as a failure.

Build the test project for .NET 10, then provide the paths to the matching `libhostfxr.so` and native hosting headers:

```sh
dotnet build tests/RPF.Wpf.Skia.Tests/RPF.Wpf.Skia.Tests.csproj -c Release -p:TargetFrameworks=net10.0
validation/HostedResourceAssembly/run.sh "$HOSTFXR_LIBRARY" "$HOST_HEADER_DIRECTORY"
```

The test output must include the Linux x64 Skia runtime assets. The host requires a C compiler and the .NET native host
headers. The two success cases and failure self-check passed on Fedora 45 with .NET 10.0.13. Windows, macOS and visual
behavior are not covered by this host.
