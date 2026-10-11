// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.Reflection;

namespace System.Xaml.Schema;

/// <summary>Provides invocation services for a XAML member.</summary>
public class XamlMemberInvoker
{
    /// <summary>Retains the singleton invoker for unknown members.</summary>
    private static readonly XamlMemberInvoker s_unknownInvoker = new();

    /// <summary>Retains the member whose protected accessor lookups are invoked.</summary>
    private readonly XamlMember _member;

    /// <summary>Retains the cached serialization query, including null.</summary>
    private MethodInfo _shouldSerializeMethod;

    /// <summary>Distinguishes a cached null query from an uninitialized query.</summary>
    private bool _shouldSerializeMethodIsSet;

    /// <summary>Initializes a new instance of the <see cref="XamlMemberInvoker"/> class.</summary>
    /// <param name="member">The member to invoke.</param>
    public XamlMemberInvoker(XamlMember member) => _member = member ?? throw new ArgumentNullException(nameof(member));

    /// <summary>Initializes a new instance of the <see cref="XamlMemberInvoker"/> class.</summary>
    protected XamlMemberInvoker()
    {
    }

    /// <summary>Gets the invoker for an unknown member.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "The explicit getter preserves canonical accessor metadata without CompilerGenerated attributes.")]
    public static XamlMemberInvoker UnknownInvoker
    {
        get => s_unknownInvoker;
    }

    /// <summary>Gets the underlying getter.</summary>
    public MethodInfo UnderlyingGetter => IsUnknown ? null : _member.Getter;

    /// <summary>Gets the underlying setter or event adder.</summary>
    public MethodInfo UnderlyingSetter => IsUnknown ? null : _member.Setter;

    /// <summary>Gets the invoker that rejects directive value access.</summary>
    internal static XamlMemberInvoker DirectiveInvoker { get; } = new DirectiveMemberInvoker();

    /// <summary>Gets whether the invoker lacks an underlying member.</summary>
    private bool IsUnknown => _member is null || _member.UnderlyingMember is null;

    /// <summary>Reads the member from an instance.</summary>
    /// <param name="instance">The target instance.</param>
    /// <returns>The member value.</returns>
    public virtual object GetValue(object instance)
    {
        ArgumentNullException.ThrowIfNull(instance);
        ThrowIfUnknown();
        var getter = UnderlyingGetter ?? throw new NotSupportedException($"Cannot get the value of write-only member '{_member}'.");
        return getter.IsStatic ? getter.Invoke(null, [instance]) : getter.Invoke(instance, []);
    }

    /// <summary>Writes the member on an instance.</summary>
    /// <param name="instance">The target instance.</param>
    /// <param name="value">The member value or event handler.</param>
    public virtual void SetValue(object instance, object value)
    {
        ArgumentNullException.ThrowIfNull(instance);
        ThrowIfUnknown();
        var setter = UnderlyingSetter ?? throw new NotSupportedException($"Cannot set the value of read-only member '{_member}'.");
        if (setter.IsStatic)
        {
            _ = setter.Invoke(null, [instance, value]);
        }
        else
        {
            _ = setter.Invoke(instance, [value]);
        }
    }

    /// <summary>Queries the member's ShouldSerialize method.</summary>
    /// <param name="instance">The target instance.</param>
    /// <returns>The explicit decision, or the default decision when no query exists.</returns>
    public virtual ShouldSerializeResult ShouldSerializeValue(object instance)
    {
        if (IsUnknown)
        {
            return ShouldSerializeResult.Default;
        }

        if (!_shouldSerializeMethodIsSet)
        {
            var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
            var arguments = Type.EmptyTypes;
            if (_member.IsAttachable)
            {
                arguments = [_member.TargetType.UnderlyingType ?? typeof(object)];
            }
            else
            {
                flags |= BindingFlags.Instance;
            }

            _shouldSerializeMethod = RPF.XamlShouldSerializeRegistry.GetMethod(_member.UnderlyingMember.DeclaringType, $"ShouldSerialize{_member.Name}", flags, arguments);
            _shouldSerializeMethodIsSet = true;
        }

        if (_shouldSerializeMethod is null)
        {
            return ShouldSerializeResult.Default;
        }

        var value = (bool)(_member.IsAttachable ? _shouldSerializeMethod.Invoke(null, [instance]) : _shouldSerializeMethod.Invoke(instance, null));
        return value ? ShouldSerializeResult.True : ShouldSerializeResult.False;
    }

    /// <summary>Rejects operations that require a known underlying member.</summary>
    private void ThrowIfUnknown()
    {
        if (!IsUnknown)
        {
            return;
        }

        throw new NotSupportedException("This operation is not supported on unknown members.");
    }

    /// <summary>Rejects value access on known XAML directives.</summary>
    private sealed class DirectiveMemberInvoker : XamlMemberInvoker
    {
        public override object GetValue(object instance) => throw new NotSupportedException("This operation is not supported on directives.");

        public override void SetValue(object instance, object value) => throw new NotSupportedException("This operation is not supported on directives.");
    }
}
