using System.Reflection;
using System.Windows;
using System.Windows.Input;
using InputEventRegistration.Genuine;

namespace InputEventRegistration.Validation;

public static class Checks
{
    public static void NoElementAliases(string[] names)
    {
        var events = EventManager.GetRoutedEventsForOwner(typeof(UIElement));
        Require(events is null || !events.Any(identifier => names.Contains(identifier.Name)), "Owner initialization does not force UIElement aliases");
    }

    public static void OwnerCatalog(Type owner, string[] names)
    {
        var events = EventManager.GetRoutedEventsForOwner(owner);
        Require(events is not null, "Owner has a catalog");
        foreach (var name in names)
        {
            var identifier = (RoutedEvent)owner.GetField(name + "Event", BindingFlags.Public | BindingFlags.Static)!.GetValue(null)!;
            Require(events!.Count(value => ReferenceEquals(value, identifier)) == 1, "Owner catalog includes one identity: " + name);
            Require(identifier.OwnerType == owner, "Original owner: " + name);
        }
    }

    public static void IdentitiesAndCatalog()
    {
        var identifiers = new[] { Keyboard.KeyDownEvent, Keyboard.KeyUpEvent, Mouse.MouseWheelEvent, Mouse.PreviewMouseWheelEvent };
        var aliases = new[] { UIElement.KeyDownEvent, UIElement.KeyUpEvent, UIElement.MouseWheelEvent, UIElement.PreviewMouseWheelEvent };
        var names = new[] { "KeyDown", "KeyUp", "MouseWheel", "PreviewMouseWheel" };
        var catalog = EventManager.GetRoutedEvents();
        var elementCatalog = EventManager.GetRoutedEventsForOwner(typeof(UIElement));
        for (var index = 0; index < identifiers.Length; index++)
        {
            var identifier = identifiers[index];
            Require(ReferenceEquals(identifier, aliases[index]), "Alias identity: " + names[index]);
            Require(identifier.Name == names[index], "Name: " + names[index]);
            Require(identifier.OwnerType == (index < 2 ? typeof(Keyboard) : typeof(Mouse)), "Owner type");
            Require(identifier.HandlerType == (index < 2 ? typeof(KeyEventHandler) : typeof(MouseWheelEventHandler)), "Typed handler");
            Require(identifier.RoutingStrategy == (index == 3 ? RoutingStrategy.Tunnel : RoutingStrategy.Bubble), "Routing strategy");
            Require(catalog.Count(value => ReferenceEquals(value, identifier)) == 1, "Global catalog deduplicates aliases");
            Require(elementCatalog!.Count(value => ReferenceEquals(value, identifier)) == 1, "UIElement catalog includes aliases");
            Require(ReferenceEquals(identifier.AddOwner(typeof(UIElement)), identifier), "Repeated alias preserves identity");
        }
        OwnerCatalog(typeof(Keyboard), ["KeyDown", "KeyUp"]);
        OwnerCatalog(typeof(Mouse), ["MouseWheel", "PreviewMouseWheel"]);
        foreach (var type in new[] { typeof(Keyboard), typeof(Mouse), typeof(UIElement) })
            Require((type.Attributes & TypeAttributes.BeforeFieldInit) != 0, "BeforeFieldInit is preserved");
    }

    public static void GenuineCaller() => Require(Calls.Exercise(new UIElement(), new KeyEventArgs(Key.A), new KeyEventArgs(Key.B), new MouseWheelEventArgs(120), new MouseWheelEventArgs(-120)), "Unchanged genuine reference caller executed against product");

    public static void TypedClassAndWrapperDelivery()
    {
        var root = new Node("root"); var leaf = new Node("leaf"); root.Attach(leaf);
        var log = new List<string>();
        EventManager.RegisterClassHandler(typeof(Node), Keyboard.KeyDownEvent, new KeyEventHandler((sender, e) => { Require(e.Key == Key.A, "KeyDown typed payload"); log.Add(((Node)sender).Label + ":class-down"); }));
        EventManager.RegisterClassHandler(typeof(Node), Keyboard.KeyUpEvent, new KeyEventHandler((sender, e) => { Require(e.Key == Key.B, "KeyUp typed payload"); log.Add(((Node)sender).Label + ":class-up"); }));
        EventManager.RegisterClassHandler(typeof(Node), Mouse.MouseWheelEvent, new MouseWheelEventHandler((sender, e) => { Require(e.Delta == 120, "Wheel typed payload"); log.Add(((Node)sender).Label + ":class-wheel"); }));
        EventManager.RegisterClassHandler(typeof(Node), Mouse.PreviewMouseWheelEvent, new MouseWheelEventHandler((sender, e) => { Require(e.Delta == -120, "Preview typed payload"); log.Add(((Node)sender).Label + ":class-preview"); }));
        KeyEventHandler down = (sender, _) => log.Add(((Node)sender).Label + ":wrapper-down");
        KeyEventHandler up = (sender, _) => log.Add(((Node)sender).Label + ":wrapper-up");
        MouseWheelEventHandler wheel = (sender, _) => log.Add(((Node)sender).Label + ":wrapper-wheel");
        MouseWheelEventHandler preview = (sender, _) => log.Add(((Node)sender).Label + ":wrapper-preview");
        foreach (var node in new[] { root, leaf }) { node.KeyDown += down; node.KeyUp += up; node.MouseWheel += wheel; node.PreviewMouseWheel += preview; }
        leaf.RaiseEvent(new KeyEventArgs(Key.A) { RoutedEvent = Keyboard.KeyDownEvent });
        leaf.RaiseEvent(new KeyEventArgs(Key.B) { RoutedEvent = Keyboard.KeyUpEvent });
        leaf.RaiseEvent(new MouseWheelEventArgs(120) { RoutedEvent = Mouse.MouseWheelEvent });
        leaf.RaiseEvent(new MouseWheelEventArgs(-120) { RoutedEvent = Mouse.PreviewMouseWheelEvent });
        var expected = new[] { "down", "up", "wheel" }.SelectMany(name => new[] { "leaf:class-" + name, "leaf:wrapper-" + name, "root:class-" + name, "root:wrapper-" + name }).Concat(new[] { "root:class-preview", "root:wrapper-preview", "leaf:class-preview", "leaf:wrapper-preview" });
        Require(log.SequenceEqual(expected), "Typed class handlers and wrappers route using shared identities");
        foreach (var node in new[] { root, leaf }) { node.KeyDown -= down; node.KeyUp -= up; node.MouseWheel -= wheel; node.PreviewMouseWheel -= preview; }
        log.Clear();
        leaf.RaiseEvent(new KeyEventArgs(Key.A) { RoutedEvent = UIElement.KeyDownEvent });
        leaf.RaiseEvent(new KeyEventArgs(Key.B) { RoutedEvent = UIElement.KeyUpEvent });
        leaf.RaiseEvent(new MouseWheelEventArgs(120) { RoutedEvent = UIElement.MouseWheelEvent });
        leaf.RaiseEvent(new MouseWheelEventArgs(-120) { RoutedEvent = UIElement.PreviewMouseWheelEvent });
        Require(log.Count == 8 && log.All(value => value.Contains(":class-", StringComparison.Ordinal)), "Removed wrappers no longer deliver; class handlers still match UIElement aliases");
    }

    private static void Require(bool condition, string reason)
    {
        if (!condition) throw new InvalidOperationException(reason);
    }

    private sealed class Node(string label) : UIElement
    {
        public string Label { get; } = label;
        public void Attach(Node child) => AttachVisual(child);
    }
}
