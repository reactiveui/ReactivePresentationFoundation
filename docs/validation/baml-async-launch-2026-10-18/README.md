# BAML compatibility launch tests — 18 October 2026

The two existing BAML activation tests now await `WpfCompatibilityHost.LaunchAsync`. Their synchronous fixture entry points, returned child counts and assertions are unchanged. This resolves the two blocking-API call sites reported in publication `8425a4a7c23f5af54bf684c06dd25ea47e53818b`.

Root built the actual `RPF.Baml.Tests` project with its normal analyzers enabled for Release/net10.0: **zero warnings and errors**. The focused `BamlLoaderTests` run passed **10/10**, including both corrected calls, on Linux x64 with .NET 10.0.13. The bounded process exited zero without timeout. Source, test binary and PDB hashes, the exact diff, build output, bounded receipt and raw TUnit report are retained here.

The producer was copied from main `5cc95f98`, with the separately pending Color value-core source. `MinVerVersionOverride=0.0.0-preview.0` supplies version information for this source-only checkout; it does not disable analyzers. No product executable code changed in this section, so a new-product-code coverage percentage is not applicable. This evidence does not establish complete product coverage.

The reporting hosts also reported these call sites for net11.0. A corrected Windows/Linux full multi-target solution run remains pending; root's focused verification here is net10.0 only. The external Windows clipboard access-denied incident remains open and its cause unknown.

Verify retained files with `sha256sum -c SHA256SUMS` from this directory. Absolute binary paths in `inputs.sha256` describe private execution inputs, which are not distributed here. No private binary payload is included.
