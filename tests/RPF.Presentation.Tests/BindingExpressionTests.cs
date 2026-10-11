using System.ComponentModel;
namespace RPF.Presentation.Tests;
public sealed class BindingExpressionTests
{
    [Test]
    public async Task NativeDependencyPropertyBindingUpdatesAndDisposes()
    {
        var source = new TextBlock { Text = "initial" };
        var target = new TextBlock();
        var binding = target.SetBinding(TextBlock.TextProperty, new Binding("Text") { Source = source });
        var initial = target.Text;
        source.SetValue(TextBlock.TextProperty, "changed");
        var changed = target.Text;
        binding.Dispose();
        source.Text = "detached";
        await Assert.That(initial).IsEqualTo("initial");
        await Assert.That(changed).IsEqualTo("changed");
        await Assert.That(target.Text).IsEqualTo("changed");
    }
    [Test]
    public async Task DataContextReplacementDetachesPreviousNotifications()
    {
        var first = new Model { Text = "first" };
        var second = new Model { Text = "second" };
        var target = new TextBlock { DataContext = first };
        var binding = target.SetBinding(TextBlock.TextProperty, new Binding("Text"));
        first.Text = "updated";
        var updated = target.Text;
        target.DataContext = second;
        first.Text = "stale";
        var replaced = target.Text;
        second.Text = "current";
        var current = target.Text;
        binding.Dispose();
        await Assert.That(updated).IsEqualTo("updated");
        await Assert.That(replaced).IsEqualTo("second");
        await Assert.That(current).IsEqualTo("current");
    }
    [Test]
    public async Task BackgroundNotificationsQueueToOwnerAndDisposedBindingsIgnoreQueuedWork()
    {
        var model = new Model { Text = "initial" };
        var target = new TextBlock();
        var binding = target.SetBinding(TextBlock.TextProperty, new Binding("Text") { Source = model });
        var thread = new Thread(() => model.Text = "background");
        thread.Start();
        thread.Join();
        var beforePump = target.Text;
        target.Dispatcher.Pump();
        var afterPump = target.Text;
        var next = new Thread(() => model.Text = "ignored");
        next.Start();
        next.Join();
        binding.Dispose();
        target.Dispatcher.Pump();
        var afterDispose = target.Text;
        await Assert.That(beforePump).IsEqualTo("initial");
        await Assert.That(afterPump).IsEqualTo("background");
        await Assert.That(afterDispose).IsEqualTo("background");
    }
    private sealed class Model : INotifyPropertyChanged
    {
        private string _text = "";
        public string Text { get => _text; set { _text = value; PropertyChanged?.Invoke(this, new(nameof(Text))); } }
        public event PropertyChangedEventHandler? PropertyChanged;
    }
}

