# Request cache policy converter validation

Official WPF v10.0.0 implementation and BCL descriptor guidance are retained in `Guidance`. The focused caller checks conversion behavior, error paths, and the upstream null-member descriptor behavior; descriptor invocation is not a policy round trip.

The verified .NET 10.0.13 run passes all three tests with 20/20 converter executable lines and 18/18 branches covered. Complete genuine-reference metadata is raw exact and rejects 175 leaf mutations. See the [retained evidence and scope](../../docs/validation/request-cache-localization-2026-10-17/README.md) and [consumer documentation](../../docs/request-cache-policy-converter.md). No native cache-converter runtime oracle is claimed.

Fresh strict .NET 8/9/10/11 managed builds and the .NET 10 facade build each report zero warnings/errors. The final v966 PresentationCore DLL/PDB matches the runtime-tested v950 component byte for byte; the final metadata comparison remains raw exact with 175 rejected mutations. The capsule records producer/PDB/source identity and tested-input hashes, without claiming whole-binary API parity or an exact build of the later build/SDK-only merge.
