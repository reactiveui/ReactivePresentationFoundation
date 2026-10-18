using System.Runtime.CompilerServices;

ClosureGuard.Verify();
if (args.Contains("--guard-only", StringComparer.Ordinal)) return;
Replay.Run();

internal static class Replay
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static void Run() => KeyFrameAnimationContractReferenceCallerV1966.VerifyAll();
}
