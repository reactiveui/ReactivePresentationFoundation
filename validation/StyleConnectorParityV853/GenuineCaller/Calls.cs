using System.Windows.Markup;

public static class StyleConnectorReferenceCalls
{
    public static string Run()
    {
        var recorder = new Recorder();
        IStyleConnector connector = recorder;
        var target = new object();
        connector.Connect(17, target);
        connector.Connect(-3, null!);
        connector.Connect(int.MaxValue, recorder);
        if (recorder.Calls.Count != 3 || recorder.Calls[0].Id != 17 || !ReferenceEquals(recorder.Calls[0].Target, target)
            || recorder.Calls[1].Id != -3 || recorder.Calls[1].Target is not null
            || recorder.Calls[2].Id != int.MaxValue || !ReferenceEquals(recorder.Calls[2].Target, recorder))
            throw new InvalidOperationException("Interface dispatch did not preserve the connection records.");
        return "three-dispatches-identity-and-null-preserved";
    }

    private sealed class Recorder : IStyleConnector
    {
        internal List<(int Id, object? Target)> Calls { get; } = [];
        public void Connect(int connectionId, object target) => Calls.Add((connectionId, target));
    }
}
