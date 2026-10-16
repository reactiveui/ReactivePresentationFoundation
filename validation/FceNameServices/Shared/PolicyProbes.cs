using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;

// These are proposed RPF policy probes, not observed native-WPF behavior.
public static class FceNameServicePolicyProbes
{
    public static int CallbackReparentUsesOneCapturedScope()
    {
        var target = new Paragraph();
        var first = new ContentControl { Content = target };
        var second = new ContentControl();
        var firstValue = new object();
        var secondValue = new object();
        var next = new NameScope();
        next.RegisterName("value", secondValue);
        NameScope.SetNameScope(second, next);
        var calls = 0;
        object? nested = null;
        var original = new ControlledScope
        {
            Find = _ =>
            {
                calls++;
                first.Content = null;
                second.Content = target;
                nested = target.FindName("value");
                return firstValue;
            },
        };
        NameScope.SetNameScope(first, original);
        var result = target.FindName("value");
        return calls == 1 && ReferenceEquals(result, firstValue) && ReferenceEquals(nested, secondValue) && ReferenceEquals(target.FindName("value"), secondValue) ? 31 : 0;
    }

    public static int CustomScopeArgumentsAndErrorsAreForwarded()
    {
        var target = new Paragraph();
        var expected = new InvalidOperationException("Original scope failure.");
        var calls = 0;
        var scope = new ControlledScope
        {
            Find = name => { calls++; return name is null ? expected : null; },
            Register = (name, value) => { if (name is null && value is null) calls++; },
            Unregister = _ => throw expected,
        };
        NameScope.SetNameScope(target, scope);
        var result = target.FindName(null);
        target.RegisterName(null, null);
        Exception? failure = null;
        try
        {
            target.UnregisterName("value");
        }
        catch (Exception error)
        {
            failure = error;
        }

        return calls == 2 && ReferenceEquals(result, expected) && ReferenceEquals(failure, expected) ? 31 : 0;
    }

    public static int FormattingFallbackObservation()
    {
        var target = new Paragraph();
        var document = new FlowDocument(target);
        var editor = new RichTextBox { Document = document };
        var scope = new NameScope();
        var expected = new object();
        NameScope.SetNameScope(editor, scope);
        scope.RegisterName("value", expected);
        var actual = target.FindName("value");
        return ReferenceEquals(actual, expected) ? 31 : actual is null ? 17 : 0;
    }

    private sealed class ControlledScope : INameScope
    {
        public Func<string?, object?>? Find { get; init; }

        public Action<string?, object?>? Register { get; init; }

        public Action<string?>? Unregister { get; init; }

        public object? FindName(string? name) => Find?.Invoke(name);

        public void RegisterName(string? name, object? scopedElement) => Register?.Invoke(name, scopedElement);

        public void UnregisterName(string? name) => Unregister?.Invoke(name);
    }
}
