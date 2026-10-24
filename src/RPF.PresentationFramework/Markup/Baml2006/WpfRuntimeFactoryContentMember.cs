// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;
using System.Xaml.Schema;

#nullable disable annotations

namespace System.Windows.Baml2006;

/// <summary>Describes a known read-only content collection without requiring reflected CLR accessors.</summary>
internal sealed class WpfRuntimeFactoryContentMember : XamlMember
{
    /// <summary>The canonical collection type.</summary>
    private readonly Type _valueType;

    /// <summary>The directly callable collection getter.</summary>
    private readonly Func<object, object> _getter;

    /// <summary>Initializes a new instance of the <see cref="WpfRuntimeFactoryContentMember"/> class.</summary>
    /// <param name="declaringType">The canonical framework owner.</param>
    /// <param name="name">The content collection member name.</param>
    /// <param name="valueType">The canonical collection type.</param>
    /// <param name="getter">The directly callable collection getter.</param>
    internal WpfRuntimeFactoryContentMember(XamlType declaringType, string name, Type valueType, Func<object, object> getter)
        : base(name, declaringType, false)
    {
        _valueType = valueType;
        _getter = getter;
    }

    /// <summary>Reports the known collection metadata.</summary>
    /// <returns>False because this member is known.</returns>
    protected override bool LookupIsUnknown() => false;

    /// <summary>Reports the absence of a collection setter.</summary>
    /// <returns>True because this collection has only a getter.</returns>
    protected override bool LookupIsReadOnly() => true;

    /// <summary>Reports the presence of a collection getter.</summary>
    /// <returns>False because this collection is readable.</returns>
    protected override bool LookupIsWriteOnly() => false;

    /// <summary>Reports the public getter's visibility.</summary>
    /// <returns>True because the canonical getter is public.</returns>
    protected override bool LookupIsReadPublic() => true;

    /// <summary>Reports the absence of a public setter.</summary>
    /// <returns>False because the canonical collection has no setter.</returns>
    protected override bool LookupIsWritePublic() => false;

    /// <summary>Gets the exact collection schema type.</summary>
    /// <returns>The known collection type.</returns>
    protected override XamlType LookupType() => DeclaringType.SchemaContext.GetXamlType(_valueType);

    /// <summary>Combines the known member with its directly callable getter.</summary>
    /// <returns>The collection getter invoker.</returns>
    protected override XamlMemberInvoker LookupInvoker() => new ContentMemberInvoker(this, _getter);

    /// <summary>Invokes a known getter without discovering or invoking a CLR accessor through reflection.</summary>
    private sealed class ContentMemberInvoker : XamlMemberInvoker
    {
        /// <summary>The read-only member whose invocation contract is retained.</summary>
        private readonly XamlMember _member;

        /// <summary>The directly callable collection getter.</summary>
        private readonly Func<object, object> _getter;

        /// <summary>Initializes a new instance of the <see cref="ContentMemberInvoker"/> class.</summary>
        /// <param name="member">The known content collection member.</param>
        /// <param name="getter">The directly callable collection getter.</param>
        internal ContentMemberInvoker(XamlMember member, Func<object, object> getter)
            : base(member)
        {
            _member = member;
            _getter = getter;
        }

        /// <summary>Reads the owned collection directly.</summary>
        /// <param name="instance">The framework owner.</param>
        /// <returns>The owner's collection.</returns>
        public override object GetValue(object instance)
        {
            ArgumentNullException.ThrowIfNull(instance);
            return _getter(instance);
        }

        /// <summary>Rejects assignment to the read-only collection.</summary>
        /// <param name="instance">The framework owner.</param>
        /// <param name="value">The proposed collection value.</param>
        public override void SetValue(object instance, object value)
        {
            ArgumentNullException.ThrowIfNull(instance);
            throw new NotSupportedException($"Cannot set the value of read-only member '{_member}'.");
        }
    }
}
