namespace RPF.Presentation.Tests;

/// <summary>Checks the uninstrumented actor closure in the normal default load context.</summary>
public sealed class ActorClosureTests
{
    /// <summary>Loads and verifies all eight sealed product and dependency assemblies.</summary>
    [Test]
    public void ActualDefaultLoadContextMatchesSealedActor() => ClosureGuard.Verify();
}
