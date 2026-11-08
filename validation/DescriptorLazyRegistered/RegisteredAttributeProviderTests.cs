// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;
using RPF;

namespace DescriptorLazyRegistered;

/// <summary>Checks explicitly registered attached attribute provider names without reflection fallback.</summary>
[NotInParallel]
public sealed class RegisteredAttributeProviderTests
{
    /// <summary>The replacement property name.</summary>
    public static readonly string ReplacementPropertyName = "Replacement";

    /// <summary>The retry property name.</summary>
    private const string RetryPropertyName = "Retry";

    /// <summary>The missing property name.</summary>
    private const string MissingPropertyName = "Missing";

    /// <summary>The nonrecursive property name.</summary>
    private const string NonrecursivePropertyName = "Nonrecursive";

    /// <summary>The registered property default.</summary>
    private const int DefaultValue = 7;

    /// <summary>The known missing alias.</summary>
    private const string MissingName = "descriptor-missing-attribute-provider";

    /// <summary>Imports attributes from the selected public member or provider type.</summary>
    /// <param name="name">The attached property name.</param>
    /// <param name="category">The expected imported category.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Type", "provider type")]
    [Arguments("Property", "provider property")]
    [Arguments("Method", "provider method")]
    [Arguments("Field", "provider field")]
    [Arguments("Empty", "provider type")]
    [Arguments("Absent", "Misc")]
    public async Task RegisteredNamesImportTheSelectedAttributes(string name, string category)
    {
        Prepare();
        RuntimeTypeRegistry.RegisterAttributeProviderType(typeof(Provider).AssemblyQualifiedName!, typeof(Provider));
        var descriptor = DependencyPropertyDescriptor.FromProperty(Owner.Properties[name], typeof(Target));
        await Assert.That(descriptor.Category).IsEqualTo(category);
        await Assert.That(((DefaultValueAttribute)descriptor.Attributes[typeof(DefaultValueAttribute)]!).Value).IsEqualTo(DefaultValue);
        await Assert.That(CountProviders(descriptor.Attributes)).IsEqualTo(1);
    }

    /// <summary>An unknown name fails explicitly and the same descriptor retries after registration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnknownNameRetriesAfterRegistration()
    {
        Prepare();
        var descriptor = DependencyPropertyDescriptor.FromProperty(Owner.Properties[RetryPropertyName], typeof(Target));
#if !RPF_DESCRIPTOR_REFLECTION
        await Assert.That(() => descriptor.Attributes).Throws<RuntimeTypeRegistrationException>();
#endif
        RuntimeTypeRegistry.RegisterAttributeProviderType(typeof(RetryProvider).AssemblyQualifiedName!, typeof(RetryProvider));
        await Assert.That(descriptor.Category).IsEqualTo("provider type");
    }

    /// <summary>A registered missing name contributes no attributes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KnownMissingNameContributesNoAttributes()
    {
        Prepare();
        RuntimeTypeRegistry.RegisterMissingAttributeProviderType(MissingName);
        var descriptor = DependencyPropertyDescriptor.FromProperty(Owner.Properties[MissingPropertyName], typeof(Target));
        await Assert.That(descriptor.Category).IsEqualTo("Misc");
        await Assert.That(CountProviders(descriptor.Attributes)).IsEqualTo(1);
#if !RPF_DESCRIPTOR_REFLECTION
        RuntimeTypeRegistry.RegisterMissingAttributeProviderType(typeof(ReplacementProvider).AssemblyQualifiedName!);
        var cached = DependencyPropertyDescriptor.FromProperty(Owner.Properties[ReplacementPropertyName], typeof(Target));
        var pending = DependencyPropertyDescriptor.FromProperty(Owner.Properties[ReplacementPropertyName], typeof(OtherTarget));
        await Assert.That(cached.Category).IsEqualTo("Misc");
        RuntimeTypeRegistry.RegisterAttributeProviderType(typeof(ReplacementProvider).AssemblyQualifiedName!, typeof(ReplacementProvider));
        await Assert.That(cached.Category).IsEqualTo("Misc");
        await Assert.That(pending.Category).IsEqualTo("replacement provider");
#endif
    }

    /// <summary>Imported providers are retained as raw attributes without recursive expansion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImportedProviderIsNotRecursivelyExpanded()
    {
        Prepare();
        RuntimeTypeRegistry.RegisterAttributeProviderType(typeof(NonrecursiveProvider).AssemblyQualifiedName!, typeof(NonrecursiveProvider));
        var descriptor = DependencyPropertyDescriptor.FromProperty(Owner.Properties[NonrecursivePropertyName], typeof(Target));
        await Assert.That(descriptor.Category).IsEqualTo("nonrecursive provider");
        await Assert.That(descriptor.Description).IsEqualTo(string.Empty);
    }

    /// <summary>Invalid names are rejected by both explicit registration APIs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidRegistrationNamesAreRejected()
    {
        await Assert.That(static () => RuntimeTypeRegistry.RegisterAttributeProviderType(null!, typeof(Provider))).Throws<ArgumentNullException>();
        await Assert.That(static () => RuntimeTypeRegistry.RegisterMissingAttributeProviderType(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new MethodProviderAttribute(typeof(Provider), null)).Throws<ArgumentNullException>();
        RuntimeTypeRegistry.RegisterMissingAttributeProviderType(string.Empty);
        await Assert.That(static () => RuntimeTypeRegistry.RegisterAttributeProviderType("descriptor-null-provider-type", null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Counts retained provider declarations.</summary>
    /// <param name="attributes">The descriptor attributes.</param>
    /// <returns>The number of provider declarations.</returns>
    private static int CountProviders(AttributeCollection attributes)
    {
        var count = 0;
        foreach (Attribute attribute in attributes)
        {
            if (attribute is AttributeProviderAttribute)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Registers the required descriptor inputs.</summary>
    private static void Prepare()
    {
        RuntimeTypeRegistry.RegisterInitializer(typeof(DependencyObject));
        RuntimeTypeRegistry.RegisterInitializer(typeof(System.Windows.Threading.DispatcherObject));
        RuntimeTypeRegistry.RegisterInitializer(typeof(Target));
        RuntimeTypeRegistry.RegisterInitializer(typeof(OtherTarget));
        RuntimeTypeRegistry.RegisterInitializer(typeof(Owner));
        RuntimeTypeRegistry.RegisterReflectionTypeInput(typeof(DependencyObject));
        RuntimeTypeRegistry.RegisterReflectionTypeInput(typeof(int));
        RuntimeTypeRegistry.RegisterReflectionTypeInput(typeof(Owner));
        RuntimeTypeRegistry.RegisterPublicMethodLookup(typeof(Owner));
        RuntimeTypeRegistration<Target>.RegisterConverter();
        RuntimeTypeRegistration<OtherTarget>.RegisterConverter();
    }

    /// <summary>The attached owner for registered provider routes.</summary>
    public static class Owner
    {
        /// <summary>The attached identities indexed by their getter names.</summary>
        public static readonly IReadOnlyDictionary<string, DependencyProperty> Properties = CreateProperties();

        /// <summary>Creates the independent attached identities.</summary>
        /// <returns>The attached property map.</returns>
        public static Dictionary<string, DependencyProperty> CreateProperties()
        {
            var properties = new Dictionary<string, DependencyProperty>();
            foreach (var name in new[] { "Type", "Property", "Method", "Field", "Empty", "Absent", RetryPropertyName, MissingPropertyName, NonrecursivePropertyName, ReplacementPropertyName })
            {
                properties.Add(name, DependencyProperty.RegisterAttached(name, typeof(int), typeof(Owner), new(DefaultValue)));
            }

            return properties;
        }

        /// <summary>Gets the type import.</summary>
        /// <param name="target">The attached target.</param>
        /// <returns>The attached value.</returns>
        [MethodProvider(typeof(Provider))]
        public static int GetType(DependencyObject target) => (int)target.GetValue(Properties["Type"]);

        /// <summary>Gets the property import.</summary>
        /// <param name="target">The attached target.</param>
        /// <returns>The attached value.</returns>
        [MethodProvider(typeof(Provider), nameof(Provider.Value))]
        public static int GetProperty(DependencyObject target) => (int)target.GetValue(Properties["Property"]);

        /// <summary>Gets the method import.</summary>
        /// <param name="target">The attached target.</param>
        /// <returns>The attached value.</returns>
        [MethodProvider(typeof(Provider), nameof(Provider.Method))]
        public static int GetMethod(DependencyObject target) => (int)target.GetValue(Properties["Method"]);

        /// <summary>Gets the field import.</summary>
        /// <param name="target">The attached target.</param>
        /// <returns>The attached value.</returns>
        [MethodProvider(typeof(Provider), nameof(Provider.Field))]
        public static int GetField(DependencyObject target) => (int)target.GetValue(Properties["Field"]);

        /// <summary>Gets the empty member import.</summary>
        /// <param name="target">The attached target.</param>
        /// <returns>The attached value.</returns>
        [MethodProvider(typeof(Provider), "")]
        public static int GetEmpty(DependencyObject target) => (int)target.GetValue(Properties["Empty"]);

        /// <summary>Gets the absent member import.</summary>
        /// <param name="target">The attached target.</param>
        /// <returns>The attached value.</returns>
        [MethodProvider(typeof(Provider), "Absent")]
        public static int GetAbsent(DependencyObject target) => (int)target.GetValue(Properties["Absent"]);

        /// <summary>Gets the retry import.</summary>
        /// <param name="target">The attached target.</param>
        /// <returns>The attached value.</returns>
        [MethodProvider(typeof(RetryProvider))]
        public static int GetRetry(DependencyObject target) => (int)target.GetValue(Properties[RetryPropertyName]);

        /// <summary>Gets the known missing import.</summary>
        /// <param name="target">The attached target.</param>
        /// <returns>The attached value.</returns>
        [MethodProvider(MissingName)]
        public static int GetMissing(DependencyObject target) => (int)target.GetValue(Properties[MissingPropertyName]);

        /// <summary>Gets the nonrecursive import.</summary>
        /// <param name="target">The attached target.</param>
        /// <returns>The attached value.</returns>
        [MethodProvider(typeof(NonrecursiveProvider))]
        public static int GetNonrecursive(DependencyObject target) => (int)target.GetValue(Properties[NonrecursivePropertyName]);

        /// <summary>Gets the replacement import.</summary>
        /// <param name="target">The attached target.</param>
        /// <returns>The attached value.</returns>
        [MethodProvider(typeof(ReplacementProvider))]
        public static int GetReplacement(DependencyObject target) => (int)target.GetValue(Properties[ReplacementPropertyName]);
    }

    /// <summary>The independent attached target.</summary>
    public sealed class Target : DependencyObject;

    /// <summary>A second independent attached target.</summary>
    public sealed class OtherTarget : DependencyObject;

    /// <summary>The raw type and member attribute source.</summary>
    [System.ComponentModel.Category("provider type")]
    public sealed class Provider
    {
        /// <summary>The attributed field.</summary>
        [System.ComponentModel.Category("provider field")]
        public static readonly int Field = DefaultValue;

        /// <summary>Gets or sets the attributed property.</summary>
        [System.ComponentModel.Category("provider property")]
        public int Value { get; set; }

        /// <summary>The attributed method.</summary>
        [System.ComponentModel.Category("provider method")]
        public void Method()
        {
        }
    }

    /// <summary>The independent provider used to test registration retry.</summary>
    [System.ComponentModel.Category("provider type")]
    public sealed class RetryProvider
    {
        /// <summary>Gets or sets a value on the attribute source.</summary>
        public int Value { get; set; }
    }

    /// <summary>The independently replaceable provider.</summary>
    [System.ComponentModel.Category("replacement provider")]
    public sealed class ReplacementProvider
    {
        /// <summary>Gets or sets a value on the attribute source.</summary>
        public int Value { get; set; }
    }

    /// <summary>The source containing an unregistered nested provider.</summary>
    [System.ComponentModel.Category("nonrecursive provider")]
    [MethodProvider("descriptor-never-register-nested-provider")]
    public sealed class NonrecursiveProvider
    {
        /// <summary>Gets or sets a value on the attribute source.</summary>
        public int Value { get; set; }
    }

    /// <summary>Allows a provider declaration on attached getter methods.</summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
    public sealed class MethodProviderAttribute : AttributeProviderAttribute
    {
        /// <summary>Initializes a new instance of the <see cref="MethodProviderAttribute"/> class.</summary>
        /// <param name="name">The registered provider name.</param>
        public MethodProviderAttribute(string name)
            : base(name)
        {
        }

        /// <summary>Initializes a new instance of the <see cref="MethodProviderAttribute"/> class.</summary>
        /// <param name="type">The provider type.</param>
        public MethodProviderAttribute(Type type)
            : base(type)
        {
        }

        /// <summary>Initializes a new instance of the <see cref="MethodProviderAttribute"/> class.</summary>
        /// <param name="type">The provider type.</param>
        /// <param name="member">The member name.</param>
        public MethodProviderAttribute(Type type, string? member)
            : base(type.AssemblyQualifiedName!, member!)
        {
        }
    }
}
