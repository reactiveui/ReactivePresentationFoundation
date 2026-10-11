// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF;

/// <summary>Provides a strongly typed enum registration for auto-generated DataGrid columns.</summary>
/// <typeparam name="TEnum">The exact enum represented by the column.</typeparam>
public static class DataGridEnumValuesRegistration<TEnum>
    where TEnum : struct, Enum
{
    /// <summary>Registers a factory that creates fresh typed enum arrays.</summary>
    public static void Register() => DataGridEnumValuesRegistry.Register(typeof(TEnum), static () => Enum.GetValues<TEnum>());
}
