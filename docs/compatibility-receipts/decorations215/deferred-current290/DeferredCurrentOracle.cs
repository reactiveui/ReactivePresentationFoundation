// Independent direct-call observation program for the internal deferred-current foundation.
// Its assembly uses the existing signed WindowsBase test friendship; no reflection activation or trimming root is added.
using System.Windows;

var property = Owner.TextProperty;
var owner = new Owner();
owner.SetValue(property, "original");
var replay = owner.ObserveValue(property);
var text = "abcd";
var calls = 0;
owner.InstallDeferredCurrentValueRequest(property, () => { calls++; return text; });
Console.WriteLine($"installed|calls={calls}|source={owner.HasNonDefaultValueSource(property)}");
Console.WriteLine($"local|{owner.ReadLocalValue(property)}|calls={calls}");
var locals = owner.GetLocalValueEnumerator();
locals.MoveNext();
Console.WriteLine($"enum|{locals.Current.Value}|calls={calls}");
text = "a!bcd";
Console.WriteLine($"edit-local|{owner.ReadLocalValue(property)}|calls={calls}");
Console.WriteLine($"effective|{owner.GetValue(property)}|calls={calls}");
text = "later";
Console.WriteLine($"cached|{owner.GetValue(property)}|local={owner.ReadLocalValue(property)}|calls={calls}");
var observed = new List<object?>();
using var subscription = replay.Subscribe(new Recorder(observed.Add));
Console.WriteLine($"replay|{observed.Single()}|callbacks={owner.Changes}");
owner.InstallDeferredCurrentValueRequest(property, static () => "fresh");
Console.WriteLine($"silent-read|{owner.GetValue(property)}|observations={observed.Count}|callbacks={owner.Changes}");
owner.InstallDeferredCurrentValueRequest(property, () =>
{
    owner.SetValue(property, "winner");
    return "obsolete";
});
Console.WriteLine($"reentrant|{owner.GetValue(property)}|local={owner.ReadLocalValue(property)}");
var failure = new InvalidOperationException("first");
owner.InstallDeferredCurrentValueRequest(property, () =>
{
    owner.InstallDeferredCurrentValueRequest(property, static () => "survivor");
    throw failure;
});
try { _ = owner.GetValue(property); }
catch (Exception actual) { Console.WriteLine($"first-exception|{ReferenceEquals(actual, failure)}"); }
Console.WriteLine($"survivor|{owner.GetValue(property)}");
owner.ClearValue(property);
Console.WriteLine($"clear|{owner.GetValue(property)}|locals={owner.GetLocalValueEnumerator().Count}");

sealed class Owner : DependencyObject
{
    internal static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        "Text", typeof(string), typeof(Owner), new("default", static (owner, _) => ((Owner)owner).Changes++));
    internal int Changes { get; private set; }
}

sealed class Recorder(Action<object?> next) : IObserver<object?>
{
    public void OnNext(object? value) => next(value);
    public void OnError(Exception error) => throw error;
    public void OnCompleted() { }
}
