public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Construction() => ToolTipEventArgsReferenceCaller.Construction();
    [Test] public void TypedDispatch() => ToolTipEventArgsReferenceCaller.Dispatch();
    [Test] public void AttachedHandlers() => ToolTipEventArgsReferenceCaller.AttachedHandlers();
}
