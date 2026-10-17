public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Shape() => NavigationProgressEventArgsReferenceCaller.Shape();
    [Test] public void SignedCounts() => NavigationProgressEventArgsReferenceCaller.SignedCounts();
    [Test] public void UriIdentity() => NavigationProgressEventArgsReferenceCaller.UriIdentity();
    [Test] public void NavigatorIdentity() => NavigationProgressEventArgsReferenceCaller.NavigatorIdentity();
    [Test] public void DelegateBehavior() => NavigationProgressEventArgsReferenceCaller.DelegateBehavior();
}
