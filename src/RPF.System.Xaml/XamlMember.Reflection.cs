// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Threading;
using System.Windows.Markup;

namespace System.Xaml;

/// <summary>Provides reflection and successful-result caching for member descriptors.</summary>
public partial class XamlMember
{
    /// <summary>Gets the schema context associated with the declaring type.</summary>
    private XamlSchemaContext Context => _declaringType.SchemaContext;

    /// <summary>Gets the chosen custom provider or CLR declaration.</summary>
    private ICustomAttributeProvider AttributeProvider => _provider.Get(() => LookupCustomAttributeProvider() ?? UnderlyingMember);

    /// <summary>Checks the parameter count of an attached setter.</summary>
    /// <param name="method">The setter to inspect.</param>
    /// <param name="parameterName">The constructor parameter name.</param>
    private static void ValidateSetter(MethodInfo method, string parameterName)
    {
        if (method is null || method.GetParameters().Length == 2)
        {
            return;
        }

        throw new ArgumentException("An attached setter requires two parameters.", parameterName);
    }

    /// <summary>Validates the restricted identifier grammar used for XAML member names.</summary>
    /// <param name="name">The name to validate.</param>
    /// <returns>Whether the name is valid.</returns>
    private static bool IsValidName(string name)
    {
        if (name.Length == 0)
        {
            return false;
        }

        for (int i = 0; i < name.Length; i++)
        {
            char ch = name[i];
            if (ch == '_' || char.IsLetter(ch))
            {
                continue;
            }

            if (i == 0)
            {
                return false;
            }

            UnicodeCategory category = char.GetUnicodeCategory(ch);
            if (!char.IsDigit(ch) && category is not UnicodeCategory.NonSpacingMark and not UnicodeCategory.SpacingCombiningMark)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Resolves an attribute type name from CLR metadata.</summary>
    /// <param name="name">The assembly-qualified type name.</param>
    /// <returns>The resolved type.</returns>
    private static Type ResolveAttributeType(string name)
    {
        Type result = RPF.XamlAttributeTypeNameRegistry.Resolve(name);
        return result ?? throw new XamlSchemaException($"Unable to resolve attribute type '{name}'.");
    }

    /// <summary>Decodes the constructor type argument without executing CLR attribute constructors.</summary>
    /// <param name="value">The attribute instance or metadata record.</param>
    /// <param name="attributeType">The attribute type requested from the provider.</param>
    /// <returns>The referenced type, or null when the custom provider cannot resolve it.</returns>
    private static Type ReadAttributeType(object value, Type attributeType)
    {
        if (value is CustomAttributeData data)
        {
            object argument = data.ConstructorArguments[0].Value;
            return argument is Type type ? type : ResolveAttributeType((string)argument);
        }

        if (attributeType == typeof(TypeConverterAttribute))
        {
            return RPF.XamlAttributeTypeNameRegistry.Resolve(((TypeConverterAttribute)value).ConverterTypeName);
        }

        if (attributeType == typeof(ValueSerializerAttribute))
        {
            return ((ValueSerializerAttribute)value).ValueSerializerType;
        }

        var loader = (XamlDeferLoadAttribute)value;
        return loader.LoaderType ?? RPF.XamlAttributeTypeNameRegistry.Resolve(loader.LoaderTypeName);
    }

    /// <summary>Checks whether an attribute is present.</summary>
    /// <param name="attributeType">The requested attribute type.</param>
    /// <returns>Whether the chosen provider declares the attribute.</returns>
    private bool HasAttribute(Type attributeType)
    {
        ICustomAttributeProvider provider = AttributeProvider;
        return provider is MemberInfo ? GetAttributeValues(attributeType).Count > 0 : provider?.IsDefined(attributeType, true) == true;
    }

    /// <summary>Reads the attributes from the chosen provider.</summary>
    /// <param name="attributeType">The requested attribute type.</param>
    /// <returns>The matching attributes or constructor records.</returns>
    private List<object> GetAttributeValues(Type attributeType)
    {
        ICustomAttributeProvider provider = AttributeProvider;
        if (provider is null)
        {
            return [];
        }

        if (provider is not MemberInfo member)
        {
            object[] attributes = provider.GetCustomAttributes(attributeType, true);
            var customResults = new List<object>(attributes.Length);
            customResults.AddRange(attributes);
            return customResults;
        }

        // CLR overrides do not inherit schema attributes from a base declaration.
        List<object> result = [];
        foreach (CustomAttributeData data in member.GetCustomAttributesData())
        {
            if (data.AttributeType == attributeType)
            {
                result.Add(data);
            }
        }

        return result;
    }

    /// <summary>Reads the first declared converter type.</summary>
    /// <param name="attributeType">The requested converter attribute.</param>
    /// <returns>The converter type, or null.</returns>
    private Type GetAttributeType(Type attributeType)
    {
        List<object> values = GetAttributeValues(attributeType);
        return values.Count == 0 ? null : ReadAttributeType(values[0], attributeType);
    }

    /// <summary>Reads the declared designer serialization visibility.</summary>
    /// <returns>The declared visibility or the visible default.</returns>
    private DesignerSerializationVisibility GetSerializationVisibility()
    {
        List<object> values = GetAttributeValues(typeof(DesignerSerializationVisibilityAttribute));
        if (values.Count == 0)
        {
            return DesignerSerializationVisibility.Visible;
        }

        object value = values[0];
        return value is CustomAttributeData data
            ? (DesignerSerializationVisibility)data.ConstructorArguments[0].Value
            : ((DesignerSerializationVisibilityAttribute)value).Visibility;
    }

    /// <summary>Publishes complete values only after a successful lookup, including null values.</summary>
    /// <typeparam name="T">The cached value type.</typeparam>
    private struct Cache<T>
    {
        /// <summary>The immutable published value and initialization marker.</summary>
        private Box _box;

        /// <summary>Gets the cached value without triggering a lookup.</summary>
        internal T Value => Volatile.Read(ref _box) is Box box ? box.Value : default;

        /// <summary>Gets the stored value, computing it when necessary.</summary>
        /// <param name="lookup">The lookup operation.</param>
        /// <returns>The successfully published value.</returns>
        internal T Get(Func<T> lookup)
        {
            Box box = Volatile.Read(ref _box);
            if (box is null)
            {
                box = new(lookup());
                box = Interlocked.CompareExchange(ref _box, box, null) ?? box;
            }

            return box.Value;
        }

        /// <summary>Sets a constructor-supplied value.</summary>
        /// <param name="value">The complete value.</param>
        internal void Set(T value) => Volatile.Write(ref _box, new(value));

        /// <summary>Stores a complete value independently of initialization state.</summary>
        /// <param name="value">The value to store.</param>
        private sealed class Box(T value)
        {
            /// <summary>Gets the immutable stored value.</summary>
            internal T Value { get; } = value;
        }
    }
}
