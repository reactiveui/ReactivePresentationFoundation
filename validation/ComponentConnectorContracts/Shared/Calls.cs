using System.Windows.Controls;
using System.Windows.Markup;

namespace ComponentConnectorContracts;

public static class Calls
{
    public static void Forward(IComponentConnector connector, object? target) =>
        connector.Connect(connectionId: 23, target: target);

    public static int Run()
    {
        var recorder = new Recorder();
        Forward(recorder, null);
        ((IComponentConnector)recorder).InitializeComponent();
        return recorder.LastId == 23 && recorder.LastTarget is null
            && recorder.ConnectionCount == 1 && recorder.InitializationCount == 1 ? 31 : 1;
    }
}

public sealed class Recorder : IComponentConnector
{
    public int LastId { get; private set; }

    public object? LastTarget { get; private set; } = new object();

    public int ConnectionCount { get; private set; }

    public int InitializationCount { get; private set; }

    public void Connect(int connectionId, object target)
    {
        LastId = connectionId;
        LastTarget = target;
        ConnectionCount++;
    }

    public void InitializeComponent() => InitializationCount++;
}

public sealed class BamlRoot : UserControl, IComponentConnector
{
    public object? Connected { get; private set; }

    public void Connect(int connectionId, object target) => Connected = target;

    public void InitializeComponent()
    {
    }
}
