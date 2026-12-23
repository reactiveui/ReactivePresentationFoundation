// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Ribbon;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.Bindings.Benchmarks;

/// <summary>Measures real ribbon text box template creation and layout.</summary>
public class RibbonTextBoxBenchmarks
{
    /// <summary>The layout width.</summary>
    private const double LayoutWidth = 300;

    /// <summary>The layout height.</summary>
    private const double LayoutHeight = 100;

    /// <summary>The text supplied to each new control.</summary>
    private string _text = string.Empty;

    /// <summary>Gets or sets the text length.</summary>
    [Params(16, 256)]
    public int TextLength { get; set; }

    /// <summary>Prepares representative text outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _text = new('x', TextLength);
        TextServices.Measurer = new FixedTextMeasurer();
    }

    /// <summary>Creates the control and measures its styled template.</summary>
    /// <returns>The control after layout.</returns>
    [Benchmark]
    public RibbonTextBox CreateAndLayout()
    {
        var box = new RibbonTextBox { Text = _text, Label = "Value" };
        box.UpdateDefaultStyle();
        _ = box.ApplyTemplate();
        box.Measure(new(LayoutWidth, LayoutHeight));
        box.Arrange(new(0, 0, LayoutWidth, LayoutHeight));
        box.UpdateLayout();
        return box;
    }

    /// <summary>Supplies deterministic portable text metrics for template layout.</summary>
    private sealed class FixedTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public System.Windows.Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
