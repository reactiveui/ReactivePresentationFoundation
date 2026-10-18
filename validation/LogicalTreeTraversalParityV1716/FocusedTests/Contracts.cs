public sealed class LogicalTreeContracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void TraversalAndEnumeratorContracts() => TraversalChecks.Verify();
}
