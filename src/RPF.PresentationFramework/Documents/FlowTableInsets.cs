// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>The space a table takes besides its columns.</summary>
/// <param name="Spacing">The space between cells.</param>
/// <param name="Margins">The sum of the left and right margins of the table.</param>
/// <param name="Leading">The border and padding on the side where the first column is.</param>
/// <param name="Trailing">The border and padding on the other side.</param>
internal readonly record struct FlowTableInsets(double Spacing, double Margins, double Leading, double Trailing);
