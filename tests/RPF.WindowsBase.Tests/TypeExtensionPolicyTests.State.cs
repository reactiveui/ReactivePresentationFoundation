// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises construction, mutable cache selection and real descriptor consumers.</summary>
public sealed partial class TypeExtensionPolicyTests
{
    /// <summary>An explicitly supplied type requires no provider or implicit resolver.</summary>
    private static void DirectType()
    {
        var extension = new TypeExtension(type: typeof(string));
        State(extension, typeof(string), null);
        Require(ReferenceEquals(extension.ProvideValue(serviceProvider: null), typeof(string)), "A direct type permits a null provider.");
    }

    /// <summary>A name consumes the canonical service and populates the public resolved type.</summary>
    private static void ResolveName() => NameConstructor(OriginalName);

    /// <summary>Names are retained verbatim and a successful resolution is cached across providers.</summary>
    /// <param name="name">The supplied empty, whitespace or ordinary name.</param>
    private static void NameConstructor(string name)
    {
        var extension = new TypeExtension(typeName: name);
        var first = new Resolver(typeof(string));
        var second = new Resolver(typeof(int));
        State(extension, null, name);
        Require(ReferenceEquals(extension.TypeName, name), "The name is retained rather than normalized.");
        Require(ReferenceEquals(extension.ProvideValue(first), typeof(string)), "The resolver result is returned.");
        State(extension, typeof(string), name);
        Require(first.RequestedService == typeof(IXamlTypeResolver) && first.Names.SequenceEqual([name]), "The exact service and unmodified name are consumed.");
        Require(
            ReferenceEquals(extension.ProvideValue(second), typeof(string)) && first.Services == 1 && first.Resolutions == 1 && second.Services == 0,
            "The cache bypasses later providers.");
    }

    /// <summary>The string constructor identifies its own public null argument.</summary>
    private static void NullNameConstructor() => Require(
        Expect<ArgumentNullException>(static () => _ = new TypeExtension(typeName: null)).ParamName == "typeName",
        "The string constructor rejects typeName.");

    /// <summary>The type constructor identifies its own public null argument.</summary>
    private static void NullTypeConstructor() => Require(Expect<ArgumentNullException>(static () => _ = new TypeExtension(type: null)).ParamName == "type", "The type constructor rejects type.");

    /// <summary>Null setter rejection preserves the previous populated or empty state.</summary>
    /// <param name="setName">Whether to reject a name assignment.</param>
    /// <param name="populated">Whether the alternative state is already populated.</param>
    private static void NullSetter(bool setName, bool populated)
    {
        var extension = SetterTarget(setName, populated);
        var priorType = extension.Type;
        var priorName = extension.TypeName;
        var error = setName ? Expect<ArgumentNullException>(() => extension.TypeName = null) : Expect<ArgumentNullException>(() => extension.Type = null);
        Require(error.ParamName == "value", "Both setters identify value.");
        State(extension, priorType, priorName);
    }

    /// <summary>Creates only the independent target needed by the rejected setter case.</summary>
    /// <param name="setName">Whether the opposite selected state is a type.</param>
    /// <param name="populated">Whether to seed the opposite selected state.</param>
    /// <returns>The actual target.</returns>
    private static TypeExtension SetterTarget(bool setName, bool populated)
    {
        if (!populated)
        {
            return new();
        }

        return setName ? new(typeof(string)) : new(OriginalName);
    }

    /// <summary>Each successful setter selects its mode and clears the other public state.</summary>
    /// <param name="typeFirst">Whether a type precedes the name assignment.</param>
    /// <param name="name">The unmodified name.</param>
    private static void CrossingSetters(bool typeFirst, string name)
    {
        var provider = new Resolver(typeof(int));
        if (typeFirst)
        {
            var extension = new TypeExtension(typeof(string)) { TypeName = name };
            State(extension, null, name);
            Require(ReferenceEquals(extension.ProvideValue(provider), typeof(int)), "The assigned name resolves after clearing the explicit type.");
            State(extension, typeof(int), name);
            return;
        }

        var typed = new TypeExtension(name) { Type = typeof(double) };
        State(typed, typeof(double), null);
        Require(ReferenceEquals(typed.ProvideValue(provider), typeof(double)) && provider.Services == 0, "An assigned type bypasses the old name and provider.");
    }

    /// <summary>Identical assignments still reset or select cache state.</summary>
    /// <param name="setType">Whether to assign the type rather than name.</param>
    /// <param name="equalValue">Whether to reuse the prior resolved value.</param>
    private static void ResetCache(bool setType, bool equalValue)
    {
        var extension = new TypeExtension(OriginalName);
        _ = extension.ProvideValue(new Resolver(typeof(string)));
        var next = new Resolver(typeof(int));
        if (setType)
        {
            var type = equalValue ? typeof(string) : typeof(double);
            extension.Type = type;
            State(extension, type, null);
            Require(ReferenceEquals(extension.ProvideValue(serviceProvider: null), type), "An identical or changed type clears the old name.");
            return;
        }

        var name = equalValue ? OriginalName : ChangedName;
        extension.TypeName = name;
        State(extension, null, name);
        Require(ReferenceEquals(extension.ProvideValue(next), typeof(int)) && next.Services == 1 && next.Resolutions == 1, "An identical or changed name invalidates the old cache.");
        State(extension, typeof(int), name);
    }

    /// <summary>A name-mode successful cache also permits a later null provider.</summary>
    private static void CachedNullProvider()
    {
        var extension = new TypeExtension(OriginalName);
        var provider = new Resolver(typeof(string));
        _ = extension.ProvideValue(provider);
        Require(
            ReferenceEquals(extension.ProvideValue(serviceProvider: null), typeof(string)) && provider.Services == 1 && provider.Resolutions == 1,
            "Cached name resolution bypasses null-provider validation.");
    }

    /// <summary>Ordinary provider replacement does not change an established cache.</summary>
    private static void RepeatedProviders()
    {
        var extension = new TypeExtension(OriginalName);
        var first = new Resolver(typeof(string));
        var second = new Resolver(typeof(int));
        _ = extension.ProvideValue(first);
        Require(
            ReferenceEquals(extension.ProvideValue(first), typeof(string)) && ReferenceEquals(extension.ProvideValue(second), typeof(string))
            && first.Services == 1 && first.Resolutions == 1 && second.Services == 0, "The first successful cache serves repeated and replacement providers.");
        State(extension, typeof(string), OriginalName);
    }

    /// <summary>Real descriptors call the actual public setters and the inherited virtual base slot remains extensible.</summary>
    private static void DescriptorAndDerivation()
    {
        var extension = new DerivedExtension();
        var (type, name) = Descriptors(extension);
        type.SetValue(extension, typeof(string));
        State(extension, typeof(string), null);
        Require(type.GetValue(extension) is Type actual && actual == typeof(string), "The descriptor reads the assigned CLR type.");
        name.SetValue(extension, OriginalName);
        State(extension, null, OriginalName);
        DescriptorMetadata(type, name);
        var converter = TypeDescriptor.GetConverter(extension);
        Require(
            converter.GetType().FullName == "System.Windows.Markup.TypeExtensionConverter" && !converter.CanConvertFrom(typeof(string))
                && converter.CanConvertTo(typeof(string)) && converter.CanConvertTo(typeof(System.ComponentModel.Design.Serialization.InstanceDescriptor)),
            "The runtime-attributed converter preserves BCL string fallback and adds the observed constructor descriptor.");
        Require(
            ReferenceEquals(extension.ProvideValue(new Resolver(typeof(int))), typeof(int)) && extension.Calls == 1,
            "A derived override can extend the same reusable base slot.");
    }

    /// <summary>Obtains real descriptors without substituting a metadata model.</summary>
    /// <param name="extension">The actual extension.</param>
    /// <returns>The two actual descriptors.</returns>
    private static (PropertyDescriptor Type, PropertyDescriptor Name) Descriptors(TypeExtension extension)
    {
        var properties = TypeDescriptor.GetProperties(extension);
        return (
            properties[nameof(TypeExtension.Type)] ?? throw new InvalidOperationException(),
            properties[nameof(TypeExtension.TypeName)] ?? throw new InvalidOperationException());
    }

    /// <summary>Asserts the unchanged construction and serialization descriptor behavior.</summary>
    /// <param name="type">The actual type descriptor.</param>
    /// <param name="name">The actual name descriptor.</param>
    private static void DescriptorMetadata(PropertyDescriptor type, PropertyDescriptor name) => Require(
        !type.IsReadOnly && !name.IsReadOnly && type.Attributes[typeof(ConstructorArgumentAttribute)] is ConstructorArgumentAttribute argument && argument.ArgumentName == "type"
            && name.Attributes[typeof(DesignerSerializationVisibilityAttribute)] is DesignerSerializationVisibilityAttribute visibility
            && visibility.Visibility == DesignerSerializationVisibility.Hidden,
        "Descriptor metadata preserves construction and serialization behavior.");

    /// <summary>An ordinary client override calls the canonical base method.</summary>
    private sealed class DerivedExtension : TypeExtension
    {
        /// <summary>Gets the observed override call count.</summary>
        public int Calls { get; private set; }

        /// <summary>Extends the original virtual slot.</summary>
        /// <param name="serviceProvider">The real provider.</param>
        /// <returns>The base value.</returns>
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            Calls++;
            return base.ProvideValue(serviceProvider: serviceProvider);
        }
    }
}
