using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

public static class LogicalTreeReferenceCaller
{
    public static DependencyObject? Parent(DependencyObject node) => LogicalTreeHelper.GetParent(node);
    public static DependencyObject? Find(DependencyObject node, string name) => LogicalTreeHelper.FindLogicalNode(node, name);
    public static IEnumerable Children(DependencyObject node) => LogicalTreeHelper.GetChildren(node);
    public static IEnumerable ChildrenFE(FrameworkElement node) => LogicalTreeHelper.GetChildren(node);
    public static IEnumerable ChildrenFCE(FrameworkContentElement node) => LogicalTreeHelper.GetChildren(node);

    public class Element : FrameworkElement
    {
        public IEnumerator? Iterator;
        public bool ThrowGetter;
        public int Reads;
        protected override IEnumerator LogicalChildren { get { Reads++; if (ThrowGetter) throw new ProbeException(); return Iterator!; } }
        public void Attach(object child) => AddLogicalChild(child);
        public void Detach(object child) => RemoveLogicalChild(child);
        public void AttachVisual(UIElement child) => AddVisualChild(child);
    }
    public class Content : FrameworkContentElement
    {
        public IEnumerator? Iterator;
        public bool ThrowGetter;
        protected override IEnumerator LogicalChildren => ThrowGetter ? throw new ProbeException() : Iterator!;
    }
    public sealed class BaseContent : FrameworkContentElement
    {
        public IEnumerator BaseChildren() => base.LogicalChildren;
    }
    public sealed class ExplicitNameContent : FrameworkContentElement, IFrameworkInputElement
    {
        string IFrameworkInputElement.Name { get; set; } = "interfaceName";
    }
    public sealed class ProbeException : Exception { }
    public sealed class Cursor(object?[] values) : IEnumerator, IDisposable
    {
        public int Position = -1;
        public int Resets;
        public int Disposals;
        public string? ThrowAt;
        public object Current => ThrowAt == "Current" ? throw new ProbeException() : Position < 0 || Position >= values.Length ? throw new InvalidOperationException() : values[Position]!;
        public bool MoveNext() { if (ThrowAt == "MoveNext") throw new ProbeException(); return ++Position < values.Length; }
        public void Reset() { Resets++; if (ThrowAt == "Reset") throw new ProbeException(); Position = -1; }
        public void Dispose() { Disposals++; }
    }
}
