public sealed class Contracts
{
    [Test]
    public void GenuineReferenceCallerExecutesAgainstActualCandidate() => Caller.Verify();
}
