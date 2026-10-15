using NameCompatibilityFixture;

internal static class DiscoveryOracle
{
    private static int Main(string[] args) => (args.SingleOrDefault() switch
    {
        "preloaded" => KnownSignatureGaps.ConverterAfterExplicitLoad(),
        "contextual" => KnownSignatureGaps.ConverterContextualReflection(),
        _ => KnownSignatureGaps.ConverterDelayedLoad(),
    }) == 31 ? 0 : 1;
}
