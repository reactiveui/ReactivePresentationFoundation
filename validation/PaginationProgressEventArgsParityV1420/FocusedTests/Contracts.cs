public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Construction() => PaginationProgressEventArgsReferenceCaller.Construction();
    [Test] public void Boundaries() => PaginationProgressEventArgsReferenceCaller.Boundaries();
    [Test] public void IndependentState() => PaginationProgressEventArgsReferenceCaller.IndependentState();
    [Test] public void Inheritance() => PaginationProgressEventArgsReferenceCaller.Inheritance();
    [Test] public void DelegateIdentity() => PaginationProgressEventArgsReferenceCaller.DelegateIdentity();
    [Test] public void DelegateComposition() => PaginationProgressEventArgsReferenceCaller.DelegateComposition();
    [Test] public void Reflection() => PaginationProgressEventArgsReferenceCaller.Reflection();
}
