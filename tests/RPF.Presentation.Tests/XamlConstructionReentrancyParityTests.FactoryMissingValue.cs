// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks fixed elevated reference slots against WPF emitted castclass invocation.</summary>
/// <remarks>
/// Source-derived from DynamicMethodRuntime.LoadArguments at dotnet/wpf commit
/// 4726a1a94599e1c2aa090f5326e2ca930f016c7d. Missing.Value is an ordinary
/// reference, not MethodInfo.Invoke's optional sentinel. Not a native runtime receipt.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Fixed private factory slots preserve sentinel identity and mixed ordering.</summary>
    /// <param name="multiple">Whether mixed argument slots surround the sentinel.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ElevatedPrivateFactoryPreservesMissingValueReference(bool multiple)
    {
        var settings = new XamlObjectWriterSettings();
        var property = typeof(XamlObjectWriterSettings).GetProperty("AccessLevel");
        await Assert.That(property).IsNotNull();
        var method = property!.PropertyType.GetMethod("PrivateAccessTo", [typeof(Type)]);
        await Assert.That(method).IsNotNull();
        var permission = method!.Invoke(null, [typeof(MissingValueFactoryRoot)]);
        await Assert.That(permission).IsNotNull();
        property.SetValue(settings, permission);
        using var writer = new XamlObjectWriter(new(), settings);
        try
        {
            var marker = new object();
            object?[] arguments = multiple ? [marker, Missing.Value, null, Missing.Value] : [Missing.Value];
            writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(MissingValueFactoryRoot)));
            writer.WriteStartMember(XamlLanguage.FactoryMethod);
            writer.WriteValue(multiple ? nameof(MissingValueFactoryRoot.CreateMixed) : nameof(MissingValueFactoryRoot.CreateSingle));
            writer.WriteEndMember();
            writer.WriteStartMember(XamlLanguage.Arguments);
            foreach (var argument in arguments)
            {
                writer.WriteValue(argument);
            }

            writer.WriteEndMember();
            writer.WriteEndObject();
            await Assert.That(writer.Result).IsTypeOf<MissingValueFactoryRoot>();
            var result = (MissingValueFactoryRoot)writer.Result!;
            await Assert.That(result.Arguments.Length).IsEqualTo(arguments.Length);
            for (var index = 0; index < arguments.Length; index++)
            {
                await Assert.That(result.Arguments[index]).IsSameReferenceAs(arguments[index]);
            }
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Provides incompatible public candidates and fixed private reference overloads.</summary>
    public sealed class MissingValueFactoryRoot
    {
        /// <summary>Initializes a new instance of the <see cref="MissingValueFactoryRoot"/> class.</summary>
        /// <param name="arguments">The exact callback references.</param>
        private MissingValueFactoryRoot(object?[] arguments) => Arguments = arguments;

        /// <summary>Gets the original callback argument references.</summary>
        public object?[] Arguments { get; }

        /// <summary>Preserves the private overload and exposes an incompatible public candidate.</summary>
        /// <returns>The public callback never returns.</returns>
        public static MissingValueFactoryRoot CreateSingle()
        {
            _ = (Func<object, MissingValueFactoryRoot>)CreateSingle;
            throw new InvalidOperationException("Incompatible public candidate must not run.");
        }

        /// <summary>Preserves the private overload and exposes an incompatible public candidate.</summary>
        /// <returns>The public callback never returns.</returns>
        public static MissingValueFactoryRoot CreateMixed()
        {
            _ = (Func<object, object, object?, object, MissingValueFactoryRoot>)CreateMixed;
            throw new InvalidOperationException("Incompatible public candidate must not run.");
        }

        /// <summary>Receives the sentinel as an ordinary required reference.</summary>
        /// <param name="argument">The original sentinel.</param>
        /// <returns>The original callback reference.</returns>
        private static MissingValueFactoryRoot CreateSingle(object argument) => new([argument]);

        /// <summary>Receives mixed required reference slots without rewriting the sentinel.</summary>
        /// <param name="first">An ordinary marker.</param>
        /// <param name="second">The sentinel.</param>
        /// <param name="third">The null slot.</param>
        /// <param name="fourth">The repeated sentinel.</param>
        /// <returns>The callback references in positional order.</returns>
        private static MissingValueFactoryRoot CreateMixed(object first, object second, object? third, object fourth) => new([first, second, third, fourth]);
    }
}
