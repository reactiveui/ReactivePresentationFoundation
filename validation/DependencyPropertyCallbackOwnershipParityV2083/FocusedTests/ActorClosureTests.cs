namespace RPF.WindowsBase.Tests;

/// <summary>Checks the uninstrumented actor closure in the normal default load context.</summary>
public sealed class ActorClosureTests
{
    [Test]
    public void ActualDefaultLoadContextMatchesSealedActor() => ClosureGuard.Verify();
}
