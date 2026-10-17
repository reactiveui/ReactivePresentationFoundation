public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void ConstructionAndMutation() => GeneratorPositionReferenceCaller.ConstructionAndMutation();
    [Test] public void BoundariesAndEquality() => GeneratorPositionReferenceCaller.BoundariesAndEquality();
    [Test] public void InvariantFormatting() => GeneratorPositionReferenceCaller.InvariantFormatting();
}
