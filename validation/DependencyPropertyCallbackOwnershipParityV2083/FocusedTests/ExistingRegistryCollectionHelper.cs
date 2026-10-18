namespace RPF.WindowsBase.Tests;

// Only the existing helper needed by the unchanged name-registry retention test.
// No new GC tests or the broad FreezableRetentionTests fixture are included.
internal static class FreezableRetentionTests
{
    internal static void CollectOwners()
    {
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
        GC.WaitForPendingFinalizers();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
    }
}
