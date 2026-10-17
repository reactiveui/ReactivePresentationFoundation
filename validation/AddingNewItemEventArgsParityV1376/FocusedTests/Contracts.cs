public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Construction() => AddingNewItemEventArgsReferenceCaller.Construction();
    [Test] public void NullMutation() => AddingNewItemEventArgsReferenceCaller.NullMutation();
    [Test] public void ReferenceMutation() => AddingNewItemEventArgsReferenceCaller.ReferenceMutation();
    [Test] public void ValueMutation() => AddingNewItemEventArgsReferenceCaller.ValueMutation();
    [Test] public void Inheritance() => AddingNewItemEventArgsReferenceCaller.Inheritance();
}
