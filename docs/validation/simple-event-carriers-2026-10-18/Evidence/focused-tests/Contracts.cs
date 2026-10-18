// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Xps.Packaging;

namespace SimpleEventCarriersParityV3336.FocusedTests;

/// <summary>Exercises complete standalone event payload behavior without a window or package backend.</summary>
public sealed class Contracts
{
    /// <summary>The size payload is a snapshot, including unusual valid Size values.</summary>
    [Test]
    public void AutoResizePreservesEveryComponent()
    {
        const double FractionalWidth = 12.5;
        const double FractionalHeight = 0.125;
        const double OriginalWidth = 13;
        const double OriginalHeight = 17;
        const double ChangedWidth = 99;
        const double ChangedHeight = 101;
        Size[] sizes =
        [
            default,
            new Size(FractionalWidth, FractionalHeight),
            Size.Empty,
            new Size(double.NaN, double.PositiveInfinity),
            new Size(double.PositiveInfinity, double.NaN),
            new Size(-0.0, double.Epsilon),
        ];

        foreach (var size in sizes)
        {
            var payload = new AutoResizedEventArgs(size: size);
            EqualBits(size.Width, payload.Size.Width);
            EqualBits(size.Height, payload.Size.Height);
        }

        var original = new Size(OriginalWidth, OriginalHeight);
        var args = new AutoResizedEventArgs(original);
        original.Width = ChangedWidth;
        var returned = args.Size;
        returned.Height = ChangedHeight;
        EqualBits(OriginalWidth, args.Size.Width);
        EqualBits(OriginalHeight, args.Size.Height);
    }

    /// <summary>Packaging payloads preserve all enum bit patterns and signed counts without validation.</summary>
    [Test]
    public void PackagingPreservesRawValuesAndSnapshots()
    {
        const int FirstCount = 4;
        const int SecondCount = 5;
        int[] actionValues = [int.MinValue, -1, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, int.MaxValue];
        int[] counts = [int.MinValue, -1, 0, 1, int.MaxValue];
        foreach (var actionValue in actionValues)
        {
            foreach (var count in counts)
            {
                var payload = new PackagingProgressEventArgs(action: (PackagingAction)actionValue, numberCompleted: count);
                Require((int)payload.Action == actionValue, "The action must be preserved, including undefined values.");
                Require(payload.NumberCompleted == count, "The count must be preserved, including negative values.");
            }
        }

        var first = new PackagingProgressEventArgs(PackagingAction.ResourceAdded, FirstCount);
        var second = new PackagingProgressEventArgs(PackagingAction.FontAdded, SecondCount);
        Require(first.Action == PackagingAction.ResourceAdded && first.NumberCompleted == FirstCount, "The first payload must remain independent.");
        Require(second.Action == PackagingAction.FontAdded && second.NumberCompleted == SecondCount, "The second payload must retain its own values.");
    }

    /// <summary>Public constructors, owner identities, inheritance, parameter names and read-only properties match WPF.</summary>
    [Test]
    public void Shape()
    {
        VerifyShape(typeof(AutoResizedEventArgs), "PresentationCore", [typeof(Size)], ["size"], [("Size", typeof(Size))]);
        VerifyShape(
            typeof(PackagingProgressEventArgs),
            "ReachFramework",
            [typeof(PackagingAction), typeof(int)],
            ["action", "numberCompleted"],
            [("Action", typeof(PackagingAction)), ("NumberCompleted", typeof(int))]);
    }

    /// <summary>Checks canonical assembly ownership, inheritance, constructors and payload properties.</summary>
    /// <param name="type">The payload type to inspect.</param>
    /// <param name="assemblyName">The expected assembly name.</param>
    /// <param name="parameterTypes">The expected constructor parameter types.</param>
    /// <param name="parameterNames">The expected constructor parameter names.</param>
    /// <param name="properties">The expected declared payload properties.</param>
    private static void VerifyShape(Type type, string assemblyName, Type[] parameterTypes, string[] parameterNames, (string Name, Type Type)[] properties)
    {
        Require(type.Assembly.GetName().Name == assemblyName, "Canonical assembly ownership is required.");
        Require(type.IsPublic && !type.IsSealed && type.BaseType == typeof(EventArgs), "The payload must be a public unsealed EventArgs subclass.");
        var constructors = type.GetConstructors();
        Require(constructors.Length == 1, "Exactly one public constructor is expected.");
        var parameters = constructors[0].GetParameters();
        Require(parameters.Length == parameterTypes.Length, "Constructor arity must match.");
        for (var index = 0; index < parameters.Length; index++)
        {
            Require(parameters[index].Name == parameterNames[index] && parameters[index].ParameterType == parameterTypes[index], "Constructor parameter metadata must match.");
        }

        var declared = type.GetProperties(BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Instance);
        Require(declared.Length == properties.Length, "Only the canonical payload properties are public.");
        foreach (var property in properties)
        {
            var member = type.GetProperty(property.Name)!;
            Require(member.PropertyType == property.Type && member.GetMethod is { IsPublic: true } && member.SetMethod is null, "Properties expose public getters without setters.");
        }
    }

    /// <summary>Checks that a size component retains its exact floating-point bit pattern.</summary>
    /// <param name="expected">The original component.</param>
    /// <param name="actual">The stored component.</param>
    private static void EqualBits(double expected, double actual) =>
        Require(BitConverter.DoubleToInt64Bits(expected) == BitConverter.DoubleToInt64Bits(actual), "The size component bit pattern must be preserved.");

    /// <summary>Throws when a contract assertion fails.</summary>
    /// <param name="condition">Whether the assertion holds.</param>
    /// <param name="message">The failure message.</param>
    /// <exception cref="InvalidOperationException">The assertion failed.</exception>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }
}
