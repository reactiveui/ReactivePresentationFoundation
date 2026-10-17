using System.Windows;
using System.Windows.Data;

namespace BindingInspectionParityV682;

public static class Probe
{
    private static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        "InspectionValue", typeof(int), typeof(DependencyObject), new System.Windows.PropertyMetadata(0));
    private static readonly DependencyProperty OtherProperty = DependencyProperty.Register(
        "OtherInspectionValue", typeof(int), typeof(DependencyObject), new System.Windows.PropertyMetadata(0));

    public static int Ordinary() => Exercise(new DependencyObject());
    public static int Visual() => Exercise(new FrameworkElement());
    public static int Content() => Exercise(new FrameworkContentElement());

    private static int Exercise(DependencyObject target)
    {
        Check(target, ValueProperty, null);
        target.SetValue(ValueProperty, 11);
        Check(target, ValueProperty, null);
        foreach (var mode in new[] { BindingMode.OneTime, BindingMode.OneWay })
        {
            var first = Definition(mode, 17);
            var expression = BindingOperations.SetBinding(target, ValueProperty, first);
            Check(target, ValueProperty, first);
            Require(ReferenceEquals(expression, BindingOperations.GetBindingExpressionBase(target, ValueProperty)), "expression identity");
            Check(target, OtherProperty, null);
            target.SetCurrentValue(ValueProperty, 23);
            Check(target, ValueProperty, first);
            var second = Definition(mode, 29);
            BindingOperations.SetBinding(target, ValueProperty, second);
            Check(target, ValueProperty, second);
            Require(!ReferenceEquals(first, BindingOperations.GetBinding(target, ValueProperty)), "replacement identity");
            BindingOperations.ClearBinding(target, ValueProperty);
            Check(target, ValueProperty, null);
            BindingOperations.ClearBinding(target, ValueProperty);
            Check(target, ValueProperty, null);
            BindingOperations.SetBinding(target, ValueProperty, Definition(mode, 31));
            target.ClearValue(ValueProperty);
            Check(target, ValueProperty, null);
            BindingOperations.SetBinding(target, ValueProperty, Definition(mode, 37));
            target.SetValue(ValueProperty, 41);
            Check(target, ValueProperty, null);
        }

        return 31;
    }

    public static int Nulls()
    {
        foreach (var query in Queries())
        {
            ExpectNull(() => query(null!, ValueProperty), "target");
            ExpectNull(() => query(new DependencyObject(), null!), "dp");
            ExpectNull(() => query(new FrameworkElement(), null!), "dp");
            ExpectNull(() => query(new FrameworkContentElement(), null!), "dp");
            ExpectNull(() => query(null!, null!), "target");
        }

        return 31;
    }

    public static int Threads()
    {
        foreach (var target in new DependencyObject[] { new DependencyObject(), new FrameworkElement(), new FrameworkContentElement() })
        {
            BindingOperations.SetBinding(target, ValueProperty, Definition(BindingMode.OneTime, 43));
            foreach (var query in Queries())
            {
                foreach (var property in new[] { ValueProperty, null! })
                {
                    Exception? failure = null;
                    var thread = new Thread(() => { try { query(target, property); } catch (Exception error) { failure = error; } });
                    thread.Start();
                    thread.Join();
                    Require(property is null
                        ? failure is ArgumentNullException { ParamName: "dp" }
                        : failure is InvalidOperationException, "canonical input validation before foreign thread access (native ordering unverified)");
                }
            }

            Check(target, ValueProperty, BindingOperations.GetBinding(target, ValueProperty));
            BindingOperations.ClearBinding(target, ValueProperty);
        }

        return 31;
    }

    private static Func<DependencyObject, DependencyProperty, object?>[] Queries() =>
        [ (target, property) => BindingOperations.GetBinding(target, property),
          (target, property) => BindingOperations.IsDataBound(target, property) ];

    private static Binding Definition(BindingMode mode, int value) => new(nameof(Source.Value)) { Source = new Source { Value = value }, Mode = mode };
    private static void Check(DependencyObject target, DependencyProperty property, Binding? expected)
    {
        Require(ReferenceEquals(BindingOperations.GetBinding(target, property), expected), "definition identity");
        Require(ReferenceEquals(BindingOperations.GetBindingBase(target, property), expected), "base definition identity");
        Require(BindingOperations.IsDataBound(target, property) == (expected is not null), "bound state");
    }

    private static void ExpectNull(Action action, string parameter)
    {
        try { action(); } catch (ArgumentNullException error) { Require(error.ParamName == parameter, "null parameter"); return; }
        throw new InvalidOperationException("Missing null validation");
    }

    private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    public sealed class Source { public int Value { get; set; } }
}
