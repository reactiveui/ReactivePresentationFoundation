// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks explicitly typed static lookup against observable Type callbacks.</summary>
public sealed partial class StaticExtensionTests
{
    /// <summary>The type name callback runs after capturing the selected type and member.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitTypeNameCallbackPreservesTheSelectedMemberAndType()
    {
        const string switchName = "RPF.ReflectionFallbackEnabled";
        var hadSwitch = AppContext.TryGetSwitch(switchName, out var original);
        try
        {
            foreach (var reflection in new[] { true, false })
            {
                ReflectionFallbackCacheIsolation.SetSwitch(switchName, reflection);
                var extension = new StaticExtension(nameof(Members.Reference));
                var type = new CallbackType(typeof(Members), () =>
                {
                    extension.Member = nameof(Members.Number);
                    extension.MemberType = typeof(OtherMembers);
                    return "Custom.Owner";
                });
                RPF.XamlStaticMemberRegistry.Register(type);
                extension.MemberType = type;
                await Assert.That(extension.ProvideValue(null!)).IsSameReferenceAs(Members.Reference);
                await Assert.That(extension.Member).IsEqualTo(nameof(Members.Number));
                await Assert.That(extension.MemberType).IsEqualTo(typeof(OtherMembers));
                await Assert.That(string.Join(",", type.Trace)).IsEqualTo("FullName,IsEnum,GetField:Reference");
            }
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(switchName, hadSwitch ? original : RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>A type name failure escapes unchanged before any reflection lookup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitTypeNameFailureEscapesBeforeLookup()
    {
        var failure = new InvalidOperationException("type name");
        var type = new CallbackType(typeof(Members), () => throw failure);
        var extension = new StaticExtension(nameof(Members.Reference)) { MemberType = type };
        await Assert.That(ReferenceEquals(Capture(() => extension.ProvideValue(null!)), failure)).IsTrue();
        await Assert.That(string.Join(",", type.Trace)).IsEqualTo("FullName");
    }

    /// <summary>Missing-member diagnostics use the captured type name and the current member text.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingMemberUsesCapturedTypeNameAndCurrentMember()
    {
        var extension = new StaticExtension("Missing");
        extension.MemberType = new CallbackType(typeof(Members), () =>
        {
            extension.Member = "Changed";
            return "Custom.Owner";
        });
        var error = Capture(() => extension.ProvideValue(null!)) as ArgumentException;
        await Assert.That(error).IsNotNull();
        await Assert.That(error!.ParamName).IsNull();
        await Assert.That(error.Message).StartsWith("'Custom.Owner.Changed' ");

        var noName = new CallbackType(typeof(Members), static () => null);
        var withoutName = new StaticExtension("Missing") { MemberType = noName };
        var noNameError = Capture(() => withoutName.ProvideValue(null!)) as ArgumentException;
        await Assert.That(noNameError).IsNotNull();
        await Assert.That(noNameError!.Message).StartsWith("'Missing' ");
    }

    /// <summary>Missing member and service diagnostics retain WPF's observable message text.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingStateAndServicesUseWpfMessages()
    {
        var missing = Capture(static () => new StaticExtension().ProvideValue(null!));
        await Assert.That(missing).IsTypeOf<InvalidOperationException>();
        await Assert.That(missing!.Message).IsEqualTo("StaticExtension must have Member property set before ProvideValue can be called.");
        var services = new Services(typeof(Members)) { Missing = true };
        var error = Capture(() => new StaticExtension("p:Owner.Value").ProvideValue(services));
        await Assert.That(error).IsTypeOf<ArgumentException>();
        await Assert.That(error!.Message).IsEqualTo("Markup extension 'StaticExtension' requires 'IXamlTypeResolver' be implemented in the IServiceProvider for ProvideValue.");
        var inherited = Capture(() => new NamedExtension().ProvideValue(services));
        await Assert.That(inherited).IsTypeOf<ArgumentException>();
        await Assert.That(inherited!.Message).IsEqualTo("Markup extension 'NamedExtension' requires 'IXamlTypeResolver' be implemented in the IServiceProvider for ProvideValue.");
    }

    /// <summary>Inherits the ordinary implementation to test the actual extension type in diagnostics.</summary>
    private sealed class NamedExtension : StaticExtension
    {
        /// <summary>Initializes a new instance of the <see cref="NamedExtension"/> class.</summary>
        public NamedExtension()
            : base("p:Owner.Value")
        {
        }
    }

    /// <summary>Delegates reflection to a real type while making callback order observable.</summary>
    /// <param name="type">The underlying reflection type.</param>
    /// <param name="name">The current type-name callback.</param>
    private sealed class CallbackType(Type type, Func<string?> name) : TypeDelegator(type)
    {
        /// <summary>Gets the observed callback sequence.</summary>
        public List<string> Trace { get; } = [];

        /// <inheritdoc/>
        public override string? FullName
        {
            get
            {
                Trace.Add("FullName");
                return name();
            }
        }

        /// <inheritdoc/>
        public override bool IsEnum
        {
            get
            {
                Trace.Add("IsEnum");
                return base.IsEnum;
            }
        }

        /// <inheritdoc/>
        public override FieldInfo? GetField(string name, BindingFlags bindingAttr)
        {
            Trace.Add($"GetField:{name}");
            return base.GetField(name, bindingAttr);
        }
    }
}
