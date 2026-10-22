// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks PointCollection parameter names used by existing WPF callers.</summary>
public sealed class PointCollectionParameterTests
{
    /// <summary>The destination length for a pair of points.</summary>
    private const int PairCount = 2;

    /// <summary>Named arguments compile and collection operations retain their behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicMethodsAcceptWpfParameterNames()
    {
        PointCollection points = new();
        Point value = new(1, 1);
        points.Add(value: value);
        await Assert.That(points.Contains(value: value)).IsTrue();
        await Assert.That(points.IndexOf(value: value)).IsEqualTo(0);
        points.Insert(index: 1, value: value);
        Point[] array = new Point[PairCount];
        points.CopyTo(array: array, index: 0);
        await Assert.That(array[1]).IsEqualTo(value);
        await Assert.That(points.Remove(value: value)).IsTrue();
        await Assert.That(points.Count).IsEqualTo(1);
    }

    /// <summary>Clone hooks and explicit formatting preserve their canonical parameter names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProtectedAndExplicitMethodsExposeWpfParameterNames()
    {
        Type type = typeof(PointCollection);
        foreach (string name in new[] { "CloneCore", "CloneCurrentValueCore", "GetAsFrozenCore", "GetCurrentValueAsFrozenCore" })
        {
            MethodInfo method = type.GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!;
            await Assert.That(method.GetParameters()[0].Name).IsEqualTo("source");
        }

        InterfaceMapping map = type.GetInterfaceMap(typeof(IFormattable));
        await Assert.That(map.TargetMethods.Length).IsEqualTo(1);
        ParameterInfo[] parameters = map.TargetMethods[0].GetParameters();
        await Assert.That(parameters[0].Name).IsEqualTo("format");
        await Assert.That(parameters[1].Name).IsEqualTo("provider");
    }
}
