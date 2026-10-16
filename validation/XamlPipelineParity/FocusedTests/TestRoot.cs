[NotInParallel]
public sealed class TestRoot
{
    [Test]
    [DependsOn<Contracts>(ProceedOnFailure = true)]
    public void FrozenNodeV2All119RowsAndLoadedBindingAudit()
    {
        NodeContracts.AuditLoadedBindings("after-background-before-node");
        try { NodeContracts.MatchAllFrozenRows(); }
        finally { NodeContracts.AuditLoadedBindings("after-all-frozen-callers"); }
    }
}
