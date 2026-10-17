// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.ComponentModel;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;

public sealed class LookupBoundary
{
    [Test]
    public void DependencyObjectOwnersStopAtDependencyObject()
    {
        var converter = new RoutedEventConverter();
        var context = new ResolverContext { Owner = typeof(FrameworkElement) };
        foreach (var owner in new[] { typeof(object), typeof(DispatcherObject) })
        {
            var name = "V1194Boundary" + Guid.NewGuid().ToString("N");
            var registered = EventManager.RegisterRoutedEvent(name, RoutingStrategy.Direct, typeof(RoutedEventHandler), owner);
            RoutedEventConverterReferenceCaller.Expect<NotSupportedException>(() => converter.ConvertFrom(context, null, "FrameworkElement." + name));
            context.Owner = owner;
            RoutedEventConverterReferenceCaller.Check(ReferenceEquals(converter.ConvertFrom(context, null, owner.Name + "." + name), registered), "exact non-DependencyObject owner remains visible");
            context.Owner = typeof(FrameworkElement);
        }

        var boundaryName = "V1194DependencyObject" + Guid.NewGuid().ToString("N");
        var boundaryEvent = EventManager.RegisterRoutedEvent(boundaryName, RoutingStrategy.Direct, typeof(RoutedEventHandler), typeof(DependencyObject));
        RoutedEventConverterReferenceCaller.Check(ReferenceEquals(converter.ConvertFrom(context, null, "FrameworkElement." + boundaryName), boundaryEvent), "DependencyObject itself is searched");
    }

    [Test]
    public void OrdinaryOwnersRetainClrHierarchyAndInitializers()
    {
        var converter = new RoutedEventConverter();
        var context = new ResolverContext { Owner = typeof(PlainChild) };
        var value = converter.ConvertFrom(context, null, "PlainChild.V1194PlainBase");
        RoutedEventConverterReferenceCaller.Check(ReferenceEquals(value, PlainBase.Event), "ordinary base registration is initialized and inherited");
        RoutedEventConverterReferenceCaller.Check(PlainChild.Initialized, "ordinary child initializer runs");
        var name = "V1194Object" + Guid.NewGuid().ToString("N");
        var registered = EventManager.RegisterRoutedEvent(name, RoutingStrategy.Direct, typeof(RoutedEventHandler), typeof(object));
        RoutedEventConverterReferenceCaller.Check(ReferenceEquals(converter.ConvertFrom(context, null, "PlainChild." + name), registered), "ordinary hierarchy includes object");
    }

    private sealed class ResolverContext : ITypeDescriptorContext, IXamlTypeResolver
    {
        public Type Owner;
        public IContainer Container => null;
        public object Instance => null;
        public PropertyDescriptor PropertyDescriptor => null;
        public object GetService(Type type) => type == typeof(IXamlTypeResolver) ? this : null;
        public Type Resolve(string name) => Owner;
        public void OnComponentChanged() { }
        public bool OnComponentChanging() => true;
    }

    private class PlainBase
    {
        public static readonly RoutedEvent Event;
        static PlainBase() => Event = EventManager.RegisterRoutedEvent("V1194PlainBase", RoutingStrategy.Direct, typeof(RoutedEventHandler), typeof(PlainBase));
    }

    private sealed class PlainChild : PlainBase
    {
        public static readonly bool Initialized;
        static PlainChild() => Initialized = true;
    }
}
