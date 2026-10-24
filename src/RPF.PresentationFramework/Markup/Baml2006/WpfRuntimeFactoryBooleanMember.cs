// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Xaml;
using System.Xaml.Schema;

#nullable disable annotations

namespace System.Windows.Baml2006;

/// <summary>Describes a known writable Boolean CLR member without requiring reflected accessors.</summary>
internal sealed class WpfRuntimeFactoryBooleanMember : XamlMember
{
    /// <summary>The directly callable getter.</summary>
    private readonly Func<object, bool> _getter;

    /// <summary>The directly callable setter.</summary>
    private readonly Action<object, bool> _setter;

    /// <summary>Initializes a new instance of the <see cref="WpfRuntimeFactoryBooleanMember"/> class.</summary>
    /// <param name="declaringType">The canonical framework owner.</param>
    /// <param name="name">The CLR member name.</param>
    /// <param name="getter">The directly callable getter.</param>
    /// <param name="setter">The directly callable setter.</param>
    internal WpfRuntimeFactoryBooleanMember(XamlType declaringType, string name, Func<object, bool> getter, Action<object, bool> setter)
        : base(name, declaringType, false)
    {
        _getter = getter;
        _setter = setter;
    }

    /// <summary>Reports the canonical member's known identity.</summary>
    /// <returns>False because this member is known.</returns>
    protected override bool LookupIsUnknown() => false;

    /// <summary>Reports the public setter's presence.</summary>
    /// <returns>False because the member is writable.</returns>
    protected override bool LookupIsReadOnly() => false;

    /// <summary>Reports the public getter's presence.</summary>
    /// <returns>False because the member is readable.</returns>
    protected override bool LookupIsWriteOnly() => false;

    /// <summary>Reports the public getter's visibility.</summary>
    /// <returns>True because the canonical getter is public.</returns>
    protected override bool LookupIsReadPublic() => true;

    /// <summary>Reports the public setter's visibility.</summary>
    /// <returns>True because the canonical setter is public.</returns>
    protected override bool LookupIsWritePublic() => true;

    /// <summary>Gets the Boolean schema type.</summary>
    /// <returns>The known Boolean type.</returns>
    protected override XamlType LookupType() => DeclaringType.SchemaContext.GetXamlType(typeof(bool));

    /// <summary>Supplies the canonical clipboard-only CLR property's designer metadata.</summary>
    /// <returns>The hidden serialization and default-value attributes.</returns>
    protected override ICustomAttributeProvider LookupCustomAttributeProvider() => BooleanMemberAttributes.Instance;

    /// <summary>Supplies the Boolean converter without reflective converter construction.</summary>
    /// <returns>The canonical Boolean converter descriptor.</returns>
    protected override XamlValueConverter<TypeConverter> LookupTypeConverter() =>
        new WpfRuntimeFactoryConverter(typeof(BooleanConverter), null, null, static () => new BooleanConverter());

    /// <summary>Combines the known member with directly callable accessors.</summary>
    /// <returns>The CLR getter and setter invoker.</returns>
    protected override XamlMemberInvoker LookupInvoker() => new BooleanMemberInvoker(this, _getter, _setter);

    /// <summary>Preserves canonical attributes when CLR property metadata was trimmed.</summary>
    private sealed class BooleanMemberAttributes : ICustomAttributeProvider
    {
        /// <summary>Gets the shared immutable attribute provider.</summary>
        internal static BooleanMemberAttributes Instance { get; } = new();

        /// <summary>Gets the canonical attributes.</summary>
        /// <param name="inherit">Whether inherited attributes are requested.</param>
        /// <returns>The hidden serialization and true default-value attributes.</returns>
        public object[] GetCustomAttributes(bool inherit) =>
            [new DesignerSerializationVisibilityAttribute(DesignerSerializationVisibility.Hidden), new DefaultValueAttribute(true)];

        /// <summary>Gets matching canonical attributes.</summary>
        /// <param name="attributeType">The requested attribute type.</param>
        /// <param name="inherit">Whether inherited attributes are requested.</param>
        /// <returns>The matching canonical attributes.</returns>
        public object[] GetCustomAttributes(Type attributeType, bool inherit)
        {
            ArgumentNullException.ThrowIfNull(attributeType);
            if (attributeType.IsAssignableFrom(typeof(DesignerSerializationVisibilityAttribute)))
            {
                return attributeType.IsAssignableFrom(typeof(DefaultValueAttribute))
                    ? GetCustomAttributes(inherit)
                    : [new DesignerSerializationVisibilityAttribute(DesignerSerializationVisibility.Hidden)];
            }

            return attributeType.IsAssignableFrom(typeof(DefaultValueAttribute)) ? [new DefaultValueAttribute(true)] : [];
        }

        /// <summary>Checks whether a canonical attribute is present.</summary>
        /// <param name="attributeType">The requested attribute type.</param>
        /// <param name="inherit">Whether inherited attributes are requested.</param>
        /// <returns>Whether a matching canonical attribute is present.</returns>
        public bool IsDefined(Type attributeType, bool inherit)
        {
            ArgumentNullException.ThrowIfNull(attributeType);
            return attributeType.IsAssignableFrom(typeof(DesignerSerializationVisibilityAttribute)) || attributeType.IsAssignableFrom(typeof(DefaultValueAttribute));
        }
    }

    /// <summary>Invokes known Boolean accessors without reflecting over CLR members.</summary>
    private sealed class BooleanMemberInvoker : XamlMemberInvoker
    {
        /// <summary>The canonical CLR owner type.</summary>
        private readonly Type _declaringType;

        /// <summary>The directly callable getter.</summary>
        private readonly Func<object, bool> _getter;

        /// <summary>The directly callable setter.</summary>
        private readonly Action<object, bool> _setter;

        /// <summary>Initializes a new instance of the <see cref="BooleanMemberInvoker"/> class.</summary>
        /// <param name="member">The known CLR member.</param>
        /// <param name="getter">The directly callable getter.</param>
        /// <param name="setter">The directly callable setter.</param>
        internal BooleanMemberInvoker(XamlMember member, Func<object, bool> getter, Action<object, bool> setter)
            : base(member)
        {
            _declaringType = member.DeclaringType.UnderlyingType;
            _getter = getter;
            _setter = setter;
        }

        /// <summary>Reads the known Boolean property directly.</summary>
        /// <param name="instance">The framework owner.</param>
        /// <returns>The current Boolean value.</returns>
        public override object GetValue(object instance)
        {
            ValidateInstance(instance);
            return _getter(instance);
        }

        /// <summary>Writes the known Boolean property with ordinary CLR invocation value handling.</summary>
        /// <param name="instance">The framework owner.</param>
        /// <param name="value">The Boolean value, or null for its default.</param>
        public override void SetValue(object instance, object value)
        {
            ValidateInstance(instance);
            if (value is null)
            {
                _setter(instance, false);
            }
            else if (value is bool boolean)
            {
                _setter(instance, boolean);
            }
            else
            {
                throw new ArgumentException($"Object of type '{value.GetType()}' cannot be converted to type '{typeof(bool)}'.");
            }
        }

        /// <summary>Preserves reflected CLR invocation's owner validation.</summary>
        /// <param name="instance">The proposed CLR owner.</param>
        private void ValidateInstance(object instance)
        {
            ArgumentNullException.ThrowIfNull(instance);
            if (_declaringType.IsInstanceOfType(instance))
            {
                return;
            }

            throw new TargetException("Object does not match target type.");
        }
    }
}
