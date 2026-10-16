using System.Collections;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using RPF.Core;

public static class RefreshAuthorityCalls
{
    public static object ContentBegin() => Content(false);
    public static object ContentCoerce() => Content(true);

    private static object Content(bool coercing)
    {
        var parent = "RPF.Presentation.Tests.ContentControlLogicalOwnershipTests";
        var owner = (ContentControl)Create(parent, coercing ? "CoerceNestedContent" : "BeginReentrantContent");
        var nested = (FrameworkContentElement)Create(parent, "ContentNode");
        var outer = (FrameworkContentElement)Create(parent, "ContentNode");
        var writes = new List<string>();
        using var subscription = owner.ObserveChanges(ContentControl.ContentProperty).Subscribe(new CallbackObserver(change => writes.Add(Name(change.NewValue))));
        if (coercing) owner.Content = outer;
        Set(owner, coercing ? "DuringCoerce" : "AfterBegin", (Action)(() => owner.Content = nested));
        owner.Content = outer;
        var changes = (IEnumerable)Get(Get(owner, "Log")!, "Changes")!;
        var hooks = new List<string[]>();
        foreach (var change in changes) hooks.Add([Name(Get(change!, "Old")), Name(Get(change!, "New"))]);
        var members = (object[])owner.GetType().GetMethod("Read", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(owner, null)!;
        return new { coercing, raw = Name(owner.ReadLocalValue(ContentControl.ContentProperty)), effective = Name(owner.Content), logical = members.Select(Name).ToArray(), nestedParent = ReferenceEquals(nested.Parent, owner), outerParent = ReferenceEquals(outer.Parent, owner), nestedChanges = Get(nested, "ParentChanges"), outerChanges = Get(outer, "ParentChanges"), writes, hooks };
        string Name(object? value) => ReferenceEquals(value, nested) ? "nested" : ReferenceEquals(value, outer) ? "outer" : value is null ? "null" : "other";
    }

    public static object BindingLower()
    {
        const string parent = "RPF.Presentation.Tests.BindingPropertyPublicationTests";
        var target = (FrameworkElement)Create(parent, "PublicationTarget", "coerce");
        var initial = Create(parent, "Payload", "initial");
        var incoming = Create(parent, "Payload", "incoming");
        var lower = Create(parent, "Payload", "lower");
        var property = (DependencyProperty)target.GetType().GetMethod("CreateProperty")!.Invoke(target, [initial])!;
        var source = Create(parent, "Source", initial);
        var expression = BindingOperations.SetBinding(target, property, new Binding("Value") { Source = source, Mode = BindingMode.TwoWay });
        var writes = new List<string>();
        using var subscription = target.ObserveChanges(property).Subscribe(new CallbackObserver(change => writes.Add(Label(change.NewValue))));
        object? nested = null;
        Set(target, "Reenter", (Action)(() =>
        {
            var before = Snapshot();
            target.GetType().GetMethod("SetStyle")!.Invoke(target, [lower]);
            nested = new { before, after = Snapshot(), effectiveNotifications = writes.ToArray() };
        }));
        Set(target, "Armed", true);
        Set(source, "Value", incoming);
        var after = Snapshot();
        var begins = Get(target, "Begins");
        var ends = Get(target, "Ends");
        target.CoerceValue(property);
        var fresh = Snapshot();
        BindingOperations.ClearBinding(target, property);
        return new { nested, after, fresh, cleared = Snapshot(), begins, ends, invokes = Get(target, "Invocations"), subscribers = Get(source, "Subscribers"), writes };
        object Snapshot() => new { raw = Label(target.ReadLocalValue(property)), effective = Label(target.GetValue(property)), baseValue = Label(target.GetType().GetMethod("ReadBase")!.Invoke(target, null)), bindingPreserved = ReferenceEquals(expression, BindingOperations.GetBindingExpression(target, property)) };
    }

    private static string Label(object? value) => ReferenceEquals(value, DependencyProperty.UnsetValue) ? "<Unset>" : value is null ? "null" : Get(value, "Label")?.ToString() ?? "other";
    private static object Create(string parent, string nested, params object[] arguments) => Activator.CreateInstance(Assembly.Load("RPF.Presentation.Tests").GetType(parent + "+" + nested, true)!, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, arguments, null)!;
    private static object? Get(object value, string name) => value.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(value);
    private static void Set(object value, string name, object? candidate) => value.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(value, candidate);
    private sealed class CallbackObserver(Action<ReactivePropertyChange<object?>> next) : IObserver<ReactivePropertyChange<object?>>
    {
        public void OnNext(ReactivePropertyChange<object?> value) => next(value);
        public void OnError(Exception error) => throw error;
        public void OnCompleted() { }
    }
}
