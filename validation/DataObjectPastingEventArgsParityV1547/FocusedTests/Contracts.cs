public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Construction() => DataObjectPastingEventArgsReferenceCaller.Construction();
    [Test] public void Mutation() => DataObjectPastingEventArgsReferenceCaller.Mutation();
    [Test] public void Dispatch() => DataObjectPastingEventArgsReferenceCaller.Dispatch();
    [Test] public void ProductionData() => DataObjectPastingEventArgsReferenceCaller.ProductionData();
}
