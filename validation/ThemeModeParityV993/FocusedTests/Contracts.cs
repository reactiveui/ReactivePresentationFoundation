public sealed class Contracts
{
    [Test] public void ValuesEqualityAndHashing() { CandidateGuard.Verify(); Caller.VerifyValues(); }
    [Test] public void ConverterCapabilities() { CandidateGuard.Verify(); Caller.VerifyCapabilities(); }
    [Test] public void ConversionAndExceptionBehavior() { CandidateGuard.Verify(); Caller.VerifyConversions(); }
}
