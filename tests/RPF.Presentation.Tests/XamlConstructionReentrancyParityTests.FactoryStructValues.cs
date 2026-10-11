// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks visible user-defined struct arguments in elevated private factories.</summary>
/// <remarks>
/// Source-derived from DynamicMethodRuntime.LoadArguments, Emit_CastTo and UnloadArguments
/// at dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
/// Struct slots use unbox.any; nullable slots accept null or the exact underlying box.
/// Reference locals copy back only on normal return. These are not native WPF receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>The original non-default struct payload.</summary>
    private const int OriginalStructPayload = 137;

    /// <summary>The replacement struct payload.</summary>
    private const int ChangedStructPayload = 271;

    /// <summary>Exact struct boxes and nullable nulls retain their value without changing argument slots.</summary>
    /// <param name="nullable">Whether to use the nullable signature.</param>
    /// <param name="nullValue">Whether the argument is null.</param>
    /// <param name="privateAccess">Whether the exact private grant is present.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, true)]
    [Arguments(false, true, true)]
    [Arguments(true, false, true)]
    [Arguments(true, true, true)]
    [Arguments(false, false, false)]
    [Arguments(false, true, false)]
    [Arguments(true, false, false)]
    [Arguments(true, true, false)]
    public async Task ElevatedPrivateFactoryUnboxesVisibleStruct(bool nullable, bool nullValue, bool privateAccess)
    {
        using var writer = await CreateStructFactoryWriter(privateAccess);
        try
        {
            var state = new StructFactoryState();
            object? original = nullValue ? null : new FactoryPayload(OriginalStructPayload);
            StartStructFactory(writer, nullable ? nameof(StructFactoryRoot.CreateNullable) : nameof(StructFactoryRoot.Create), original, state);
            var arguments = await CaptureByRefFactoryArguments(writer);
            if (!privateAccess || (!nullable && nullValue))
            {
                if (!privateAccess)
                {
                    var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
                    await Assert.That(exception!.InnerException).IsTypeOf<MethodAccessException>();
                }
                else
                {
                    await Assert.That(() => writer.WriteEndObject()).Throws<NullReferenceException>();
                }

                await Assert.That(state.Calls).IsEqualTo(0);
                await Assert.That(writer.Result).IsNull();
            }
            else
            {
                writer.WriteEndObject();
                await Assert.That(writer.Result).IsTypeOf<StructFactoryRoot>();
                await Assert.That(state.Calls).IsEqualTo(1);
                await Assert.That(state.Received.HasValue).IsEqualTo(!nullValue);
                if (!nullValue)
                {
                    await Assert.That(state.Received!.Value.Number).IsEqualTo(OriginalStructPayload);
                }
            }

            await Assert.That(arguments[0]).IsSameReferenceAs(original);
            await Assert.That(arguments[1]).IsSameReferenceAs(state);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Struct reference locals copy back only when the factory returns normally.</summary>
    /// <param name="throwFromBody">Whether the body throws after assigning its local.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ElevatedPrivateFactoryCopiesBackVisibleStructOnlyOnSuccess(bool throwFromBody)
    {
        using var writer = await CreateStructFactoryWriter(privateAccess: true);
        try
        {
            var state = new StructFactoryState { ThrowFromBody = throwFromBody };
            object original = new FactoryPayload(OriginalStructPayload);
            StartStructFactory(writer, nameof(StructFactoryRoot.CreateRef), original, state);
            var arguments = await CaptureByRefFactoryArguments(writer);
            if (throwFromBody)
            {
                var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
                await Assert.That(exception!.InnerException).IsSameReferenceAs(state.Failure);
                await Assert.That(arguments[0]).IsSameReferenceAs(original);
                await Assert.That(writer.Result).IsNull();
            }
            else
            {
                writer.WriteEndObject();
                await Assert.That(writer.Result).IsTypeOf<StructFactoryRoot>();
                await Assert.That(arguments[0]).IsTypeOf<FactoryPayload>();
                await Assert.That(((FactoryPayload)arguments[0]!).Number).IsEqualTo(ChangedStructPayload);
            }

            await Assert.That(state.Calls).IsEqualTo(1);
            await Assert.That(state.Received!.Value.Number).IsEqualTo(OriginalStructPayload);
            await Assert.That(arguments[1]).IsSameReferenceAs(state);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Creates a writer with exact private access or insufficient assembly access.</summary>
    /// <param name="privateAccess">Whether to grant private access.</param>
    /// <returns>The writer.</returns>
    private static async Task<XamlObjectWriter> CreateStructFactoryWriter(bool privateAccess)
    {
        var settings = new XamlObjectWriterSettings();
        if (privateAccess)
        {
            var property = typeof(XamlObjectWriterSettings).GetProperty("AccessLevel");
            await Assert.That(property).IsNotNull();
            var grant = property!.PropertyType.GetMethod("PrivateAccessTo", [typeof(Type)]);
            await Assert.That(grant).IsNotNull();
            property.SetValue(settings, grant!.Invoke(null, [typeof(StructFactoryRoot)]));
        }
        else
        {
            await ConfigureFactoryAccess(settings, AssemblyFactoryAccess);
        }

        return new(new(), settings);
    }

    /// <summary>Writes the original slot and per-case observations.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="method">The factory.</param>
    /// <param name="value">The original box.</param>
    /// <param name="state">The observations.</param>
    private static void StartStructFactory(XamlObjectWriter writer, string method, object? value, StructFactoryState state)
    {
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(StructFactoryRoot)));
        writer.WriteStartMember(XamlLanguage.FactoryMethod);
        writer.WriteValue(method);
        writer.WriteEndMember();
        writer.WriteStartMember(XamlLanguage.Arguments);
        writer.WriteValue(value);
        writer.WriteValue(state);
        writer.WriteEndMember();
    }

    /// <summary>A visible user-defined value with a non-default payload.</summary>
    public readonly record struct FactoryPayload
    {
        /// <summary>Initializes a new instance of the <see cref="FactoryPayload"/> struct.</summary>
        /// <param name="number">The payload.</param>
        public FactoryPayload(int number) => Number = number;

        /// <summary>Gets the payload.</summary>
        public int Number { get; }
    }

    /// <summary>Provides struct factories behind incompatible public candidates.</summary>
    public sealed class StructFactoryRoot
    {
        /// <summary>Initializes a new instance of the <see cref="StructFactoryRoot"/> class.</summary>
        private StructFactoryRoot()
        {
        }

        /// <summary>Preserves the ordinary struct reference signature.</summary>
        /// <param name="value">The local.</param>
        /// <param name="state">The observations.</param>
        /// <returns>The root.</returns>
        private delegate StructFactoryRoot StructRefFactory(ref FactoryPayload value, StructFactoryState state);

        /// <summary>Preserves the private struct signature behind an incompatible public candidate.</summary>
        /// <returns>The public candidate never returns.</returns>
        public static StructFactoryRoot Create()
        {
            _ = (Func<FactoryPayload, StructFactoryState, StructFactoryRoot>)Create;
            throw new InvalidOperationException("Incompatible public candidate must not run.");
        }

        /// <summary>Preserves the private nullable signature.</summary>
        /// <returns>The public candidate never returns.</returns>
        public static StructFactoryRoot CreateNullable()
        {
            _ = (Func<FactoryPayload?, StructFactoryState, StructFactoryRoot>)CreateNullable;
            return Create();
        }

        /// <summary>Preserves the private reference signature.</summary>
        /// <returns>The public candidate never returns.</returns>
        public static StructFactoryRoot CreateRef()
        {
            _ = (StructRefFactory)CreateRef;
            return Create();
        }

        /// <summary>Records the unboxed value.</summary>
        /// <param name="value">The value.</param>
        /// <param name="state">The observations.</param>
        /// <returns>The root.</returns>
        private static StructFactoryRoot Create(FactoryPayload value, StructFactoryState state) => Finish(value, state);

        /// <summary>Records the unboxed nullable value.</summary>
        /// <param name="value">The value.</param>
        /// <param name="state">The observations.</param>
        /// <returns>The root.</returns>
        private static StructFactoryRoot CreateNullable(FactoryPayload? value, StructFactoryState state) => Finish(value, state);

        /// <summary>Changes the local before returning or throwing.</summary>
        /// <param name="value">The local.</param>
        /// <param name="state">The observations.</param>
        /// <returns>The root.</returns>
        private static StructFactoryRoot CreateRef(ref FactoryPayload value, StructFactoryState state)
        {
            var original = value;
            value = new(ChangedStructPayload);
            return Finish(original, state);
        }

        /// <summary>Records body entry and optionally raises the exact known failure.</summary>
        /// <param name="value">The original value.</param>
        /// <param name="state">The observations.</param>
        /// <returns>The root.</returns>
        private static StructFactoryRoot Finish(FactoryPayload? value, StructFactoryState state)
        {
            state.Calls++;
            state.Received = value;
            if (state.ThrowFromBody)
            {
                throw state.Failure;
            }

            return new();
        }
    }

    /// <summary>Isolates body observations for each writer.</summary>
    public sealed class StructFactoryState
    {
        /// <summary>Gets the exact body failure.</summary>
        public InvalidOperationException Failure { get; } = new("struct factory body");

        /// <summary>Gets or sets whether the body throws.</summary>
        public bool ThrowFromBody { get; set; }

        /// <summary>Gets or sets the body entry count.</summary>
        public int Calls { get; set; }

        /// <summary>Gets or sets the received original value.</summary>
        public FactoryPayload? Received { get; set; }
    }
}
