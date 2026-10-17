public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Construction() => GetPageNumberCompletedEventArgsReferenceCaller.Construction();
    [Test] public void IntegerBoundaries() => GetPageNumberCompletedEventArgsReferenceCaller.IntegerBoundaries();
    [Test] public void CompletionMatrix() => GetPageNumberCompletedEventArgsReferenceCaller.CompletionMatrix();
    [Test] public void IndependentState() => GetPageNumberCompletedEventArgsReferenceCaller.IndependentState();
    [Test] public void Inheritance() => GetPageNumberCompletedEventArgsReferenceCaller.Inheritance();
    [Test] public void DelegateIdentity() => GetPageNumberCompletedEventArgsReferenceCaller.DelegateIdentity();
    [Test] public void DelegateMulticast() => GetPageNumberCompletedEventArgsReferenceCaller.DelegateMulticast();
}
