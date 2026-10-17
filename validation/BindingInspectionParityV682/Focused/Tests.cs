using BindingInspectionParityV682;
using TUnit.Core;

public sealed class InspectionTests
{
    [Test] public void Ordinary() => Passed(Probe.Ordinary());
    [Test] public void Visual() => Passed(Probe.Visual());
    [Test] public void Content() => Passed(Probe.Content());
    [Test] public void Nulls() => Passed(Probe.Nulls());
    [Test] public void Threads() => Passed(Probe.Threads());

    private static void Passed(int result)
    {
        if (result != 31) throw new InvalidOperationException("Inspection caller failed");
    }
}
