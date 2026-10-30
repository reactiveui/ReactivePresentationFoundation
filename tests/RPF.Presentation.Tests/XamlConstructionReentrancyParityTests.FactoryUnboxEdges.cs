// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks original primitive boxes in elevated factory invocation.</summary>
/// <remarks>
/// Source-derived from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d:
/// DynamicMethodRuntime.LoadArguments and Emit_CastTo emit unbox.any for value slots.
/// DefaultBinder at dotnet/runtime v10.0.0 uses Type.GetTypeCode and PrimitiveConversions
/// to bind both an integer-backed enum and a short to an integer parameter.
/// The emitted call unboxes the original argument without widening its box.
/// These expectations are not native WPF runtime receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Provides an integer-backed enum with every bit set.</summary>
    private enum UnboxFactoryValue
    {
        /// <summary>All integer bits are set.</summary>
        AllBits = -1,
    }

    /// <summary>An integer-backed enum preserves its bits and any later body exception.</summary>
    /// <param name="throwFromBody">Whether the body throws after unboxing.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ElevatedPrivateFactoryUnboxesIntegerBackedEnum(bool throwFromBody)
    {
        using var state = UnboxFactoryState.Activate();
        state.ThrowFromBody = throwFromBody;
        var settings = new XamlObjectWriterSettings();
        await ConfigureUnboxFactoryAccess(settings);
        using var writer = new XamlObjectWriter(new(), settings);
        try
        {
            StartUnboxFactory(writer, UnboxFactoryValue.AllBits);
            if (throwFromBody)
            {
                var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
                await Assert.That(exception!.InnerException).IsSameReferenceAs(state.KnownFailure);
                await Assert.That(writer.Result).IsNull();
            }
            else
            {
                writer.WriteEndObject();
                await Assert.That(writer.Result).IsTypeOf<UnboxFactoryRoot>();
                await Assert.That(((UnboxFactoryRoot)writer.Result!).Number).IsEqualTo(-1);
            }

            await Assert.That(state.Calls).IsEqualTo(1);
            await Assert.That(state.Number).IsEqualTo(-1);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A binder-compatible short fails unboxing before the body can throw its own failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ElevatedPrivateFactoryRejectsWideningBoxBeforeBody()
    {
        using var state = UnboxFactoryState.Activate();
        state.ThrowFromBody = true;
        var settings = new XamlObjectWriterSettings();
        await ConfigureUnboxFactoryAccess(settings);
        using var writer = new XamlObjectWriter(new(), settings);
        try
        {
            StartUnboxFactory(writer, (short)-1);
            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<InvalidCastException>();
            await Assert.That(state.Calls).IsEqualTo(0);
            await Assert.That(writer.Result).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Grants private access to the exact factory owner.</summary>
    /// <param name="settings">The settings receiving access.</param>
    /// <returns>The assertion task.</returns>
    private static async Task ConfigureUnboxFactoryAccess(XamlObjectWriterSettings settings)
    {
        var property = typeof(XamlObjectWriterSettings).GetProperty("AccessLevel");
        await Assert.That(property).IsNotNull();
        var method = property!.PropertyType.GetMethod("PrivateAccessTo", [typeof(Type)]);
        await Assert.That(method).IsNotNull();
        var permission = method!.Invoke(null, [typeof(UnboxFactoryRoot)]);
        await Assert.That(permission).IsNotNull();
        property.SetValue(settings, permission);
    }

    /// <summary>Writes the original boxed argument without completing construction.</summary>
    /// <param name="writer">The configured writer.</param>
    /// <param name="argument">The original box.</param>
    private static void StartUnboxFactory(XamlObjectWriter writer, object argument)
    {
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(UnboxFactoryRoot)));
        writer.WriteStartMember(XamlLanguage.FactoryMethod);
        writer.WriteValue(nameof(UnboxFactoryRoot.Create));
        writer.WriteEndMember();
        writer.WriteStartMember(XamlLanguage.Arguments);
        writer.WriteValue(argument);
        writer.WriteEndMember();
    }

    /// <summary>Provides a private integer factory behind an incompatible public candidate.</summary>
    public sealed class UnboxFactoryRoot
    {
        /// <summary>Initializes a new instance of the <see cref="UnboxFactoryRoot"/> class.</summary>
        /// <param name="number">The unboxed integer.</param>
        private UnboxFactoryRoot(int number) => Number = number;

        /// <summary>Gets the unboxed integer.</summary>
        public int Number { get; }

        /// <summary>Preserves the private overload while forcing transparent binding to fail.</summary>
        /// <returns>The public candidate never returns.</returns>
        public static UnboxFactoryRoot Create()
        {
            _ = (Func<int, UnboxFactoryRoot>)Create;
            throw new InvalidOperationException("Incompatible public candidate must not run.");
        }

        /// <summary>Records body entry after unboxing the original argument.</summary>
        /// <param name="number">The unboxed integer.</param>
        /// <returns>The unboxed integer result.</returns>
        private static UnboxFactoryRoot Create(int number)
        {
            var state = UnboxFactoryState.Current!;
            state.Calls++;
            state.Number = number;
            if (state.ThrowFromBody)
            {
                throw state.KnownFailure;
            }

            return new(number);
        }
    }

    /// <summary>Isolates callback ordering and exception identity per asynchronous flow.</summary>
    private sealed class UnboxFactoryState : IDisposable
    {
        /// <summary>The active asynchronous scope.</summary>
        private static readonly AsyncLocal<UnboxFactoryState?> Active = new();

        /// <summary>The preceding scope.</summary>
        private readonly UnboxFactoryState? _previous;

        /// <summary>Initializes a new instance of the <see cref="UnboxFactoryState"/> class.</summary>
        private UnboxFactoryState() => _previous = Active.Value;

        /// <summary>Gets the active state.</summary>
        public static UnboxFactoryState? Current => Active.Value;

        /// <summary>Gets the known body failure.</summary>
        public InvalidOperationException KnownFailure { get; } = new("integer factory body");

        /// <summary>Gets or sets whether body entry throws.</summary>
        public bool ThrowFromBody { get; set; }

        /// <summary>Gets or sets the number of body entries.</summary>
        public int Calls { get; set; }

        /// <summary>Gets or sets the integer received by the body.</summary>
        public int Number { get; set; }

        /// <summary>Activates state in the caller execution context.</summary>
        /// <returns>The scope restoring the preceding state on disposal.</returns>
        public static UnboxFactoryState Activate()
        {
            UnboxFactoryState state = new();
            Active.Value = state;
            return state;
        }

        /// <inheritdoc/>
        public void Dispose() => Active.Value = _previous;
    }
}
