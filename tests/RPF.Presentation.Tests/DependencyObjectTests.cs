namespace RPF.Presentation.Tests;
public sealed class DependencyObjectTests
{
    [Test]
    public async Task ObserveValueReplaysFiltersAndClears()
    {
        var source = new TextBlock();
        var values = new List<object?>();
        var subscription = source.ObserveValue(TextBlock.TextProperty).Subscribe(new Observer<object?>(values.Add));
        source.SetValue(FrameworkElement.DataContextProperty, "unrelated");
        source.Text = "hello";
        source.Text = "hello";
        source.ClearValue(TextBlock.TextProperty);
        subscription.Dispose();
        source.Text = "detached";
        await Assert.That(values.Count).IsEqualTo(3);
        await Assert.That(values[0]).IsEqualTo("");
        await Assert.That(values[1]).IsEqualTo("hello");
        await Assert.That(values[2]).IsEqualTo("");
    }
}
internal sealed class Observer<T>(Action<T> next) : IObserver<T>
{
    public void OnNext(T value) => next(value);
    public void OnError(Exception error) => throw error;
    public void OnCompleted() { }
}

