// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF;

namespace RPF.Presentation.Tests;

/// <summary>Checks named binding and nonvisual observation with registered property metadata.</summary>
[NotInParallel]
public sealed class BindingNamedDependencyPropertyTests
{
    /// <summary>The runtime switch for reflection fallback.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>The value supplied by the named binding.</summary>
    private const string Bound = "bound";

    /// <summary>Uses an inherited static field by name and the dependency property stored in it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NamedTargetUsesInheritedAliasField()
    {
        var target = new NamedTarget();
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(NamedTarget));
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            using var expression = target.SetBinding(nameof(NamedTarget.Alias), new Binding { Source = Bound });
            await Assert.That(expression.TargetProperty).IsSameReferenceAs(NamedTargetBase.StorageProperty);
            await Assert.That(target.GetValue(NamedTargetBase.StorageProperty)).IsEqualTo(Bound);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Wrong-type and null fields fall back to CLR even if the property name is registered as a dependency property.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NamedTargetsUseClrWhenTheirFieldsHaveNoDependencyProperty()
    {
        var target = new NamedTarget();
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(NamedTarget));
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            using var wrongType = target.SetBinding(nameof(NamedTarget.WrongType), new Binding { Source = "clr" });
            using var nullField = target.SetBinding(nameof(NamedTarget.NullField), new Binding { Source = "null field" });
            await Assert.That(target.WrongType).IsEqualTo("clr");
            await Assert.That(target.GetValue(NamedTarget.RegisteredWrongTypeProperty)).IsEqualTo("dependency default");
            await Assert.That(target.NullField).IsEqualTo("null field");
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>A dependency-property field alone does not make a name a valid binding target.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NamedTargetRequiresPublicClrProperty()
    {
        var target = new NamedTarget();
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(NamedTarget));
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            await Assert.That(() => target.SetBinding("Storage", new Binding { Source = Bound }))
                .Throws<InvalidOperationException>();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Named binding requires registration when reflection fallback is disabled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NamedTargetRequiresRegistrationWithReflectionDisabled()
    {
        var target = CreateIndirectTarget();
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            await Assert.That(() => target.SetBinding(nameof(IndirectTarget.Label), new Binding { Source = Bound }))
                .Throws<RuntimeTypeRegistrationException>();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>A nonvisual expression observes the aliased dependency property and reads the CLR getter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonvisualSourceAliasObservesChangesAndRetainsClrGetter()
    {
        var source = new NonvisualSource();
        var target = new SolidColorBrush();
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(NonvisualSource));
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            using var expression = (BindingExpression)BindingOperations.SetBinding(target, NonvisualSource.ValueProperty, new Binding(nameof(NonvisualSource.Alias))
            {
                Source = source,
                Mode = BindingMode.OneWay,
            });
            var initial = target.GetValue(NonvisualSource.ValueProperty);
            source.SetValue(NonvisualSource.ValueProperty, "updated");
            var updated = target.GetValue(NonvisualSource.ValueProperty);
            await Assert.That(initial).IsEqualTo("wrapped: initial");
            await Assert.That(updated).IsEqualTo("wrapped: updated");
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Creates a target whose runtime type is unavailable at the binding call site.</summary>
    /// <returns>The target without property lookup registration.</returns>
    private static IndirectTarget CreateIndirectTarget() => new();

    /// <summary>Declares a public static alias whose field type differs from the value's type.</summary>
    public class NamedTargetBase : FrameworkElement
    {
        /// <summary>The actual storage for the aliased dependency property.</summary>
        public static readonly DependencyProperty StorageProperty = DependencyProperty.Register("Storage", typeof(string), typeof(NamedTargetBase), new("initial"));

        /// <summary>Exposes the storage through a differently named field.</summary>
        public static readonly object AliasProperty = StorageProperty;

        /// <summary>Exposes the storage through a field hidden on the derived target.</summary>
        public static readonly object WrongTypeProperty = StorageProperty;

        /// <summary>Gets or sets the alias wrapper's own value.</summary>
        public string? Alias { get; set; }
    }

    /// <summary>Inherits the alias and declares fields that cannot provide a dependency property.</summary>
    public sealed class NamedTarget : NamedTargetBase
    {
        /// <summary>A same-name dependency property that has no matching public static dependency property value.</summary>
        public static readonly DependencyProperty RegisteredWrongTypeProperty = DependencyProperty.Register(nameof(WrongType), typeof(string), typeof(NamedTarget), new("dependency default"));

        /// <summary>The field has the expected name but stores a non-dependency-property value.</summary>
        public static new readonly object WrongTypeProperty = "not a dependency property";

        /// <summary>The field has the expected type but stores no dependency property.</summary>
        public static readonly DependencyProperty? NullFieldProperty;

        /// <summary>Gets or sets the CLR-only target with a wrong-type field.</summary>
        public string? WrongType { get; set; }

        /// <summary>Gets or sets the CLR-only target with a null field.</summary>
        public string? NullField { get; set; }
    }

    /// <summary>A target constructed away from the named binding call site.</summary>
    private sealed class IndirectTarget : FrameworkElement
    {
        /// <summary>Gets or sets the CLR binding target.</summary>
        public string? Label { get; set; }
    }

    /// <summary>Exposes a CLR getter that transforms a dependency property value.</summary>
    private sealed class NonvisualSource : DependencyObject
    {
        /// <summary>The value observed through the CLR alias and used as the receiving attached property.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached("Value", typeof(string), typeof(NonvisualSource), new("initial"));

        /// <summary>Uses a different field name for the same dependency property.</summary>
        public static readonly DependencyProperty AliasProperty = ValueProperty;

        /// <summary>Gets the transformed dependency value.</summary>
        public string Alias => $"wrapped: {GetValue(AliasProperty)}";
    }
}
