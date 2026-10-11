// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/PtsHost/TableParaClient.cs.
namespace System.Windows.Documents;

/// <summary>Calculates the widths of the columns of a table with the autofit algorithm of the PTS host of WPF (TableParaClient.ValidateTableWidths).</summary>
internal sealed class FlowTableColumns
{
    /// <summary>The largest width an automatic or percentage column asks for: WPF gives such columns no content based limits.</summary>
    private const double UnboundedMax = 10e5;

    /// <summary>The smallest width an automatic or percentage column gets.</summary>
    private const double UnboundedMin = 1;

    /// <summary>The percentage that all star columns together can take.</summary>
    private const double FullPercent = 100;

    /// <summary>The smallest relative difference that two widths still differ by.</summary>
    private const double Epsilon = 2.2204460492503131e-016;

    /// <summary>The constant that is added to the sum of two widths before the epsilon is applied.</summary>
    private const double CloseBias = 10;

    /// <summary>The share of the cell spacing that sits on each side of a cell.</summary>
    private const double HalfSpacing = 0.5;

    /// <summary>The widths the user asked for.</summary>
    private readonly GridLength[] _user;

    /// <summary>The smallest width of each column.</summary>
    private readonly double[] _min;

    /// <summary>The largest width of each column.</summary>
    private readonly double[] _max;

    /// <summary>The percentage of each star column after clamping the sum to 100.</summary>
    private readonly double[] _percent;

    /// <summary>The space the table takes besides its columns.</summary>
    private readonly FlowTableInsets _insets;

    /// <summary>The margin, border and padding of both sides and the cell spacing of all columns.</summary>
    private readonly double _totalPadding;

    /// <summary>The sum of the smallest widths of the absolute columns.</summary>
    private double _absoluteMin;

    /// <summary>The sum of the largest widths of the absolute columns.</summary>
    private double _absoluteMax;

    /// <summary>The sum of the smallest widths of the star columns.</summary>
    private double _scalableMin;

    /// <summary>The sum of the smallest widths of the automatic columns.</summary>
    private double _autoMin;

    /// <summary>The sum of the largest widths of the automatic columns.</summary>
    private double _autoMax;

    /// <summary>The sum of the percentages of the star columns.</summary>
    private double _totalPercent;

    /// <summary>The numerator of the largest ratio of a maximum width to a percentage.</summary>
    private double _ratioMul;

    /// <summary>The denominator of the largest ratio of a maximum width to a percentage.</summary>
    private double _ratioDiv = 1;

    /// <summary>Initializes a new instance of the <see cref="FlowTableColumns"/> class.</summary>
    /// <param name="user">The widths the user asked for, one for each column.</param>
    /// <param name="insets">The space the table takes besides its columns.</param>
    private FlowTableColumns(GridLength[] user, in FlowTableInsets insets)
    {
        _user = user;
        _insets = insets;
        _min = new double[user.Length];
        _max = new double[user.Length];
        _percent = new double[user.Length];
        _totalPadding = (insets.Spacing * user.Length) + insets.Margins + insets.Leading + insets.Trailing;
    }

    /// <summary>Calculates the column widths of a table.</summary>
    /// <param name="user">The widths the user asked for, one for each column.</param>
    /// <param name="available">The width the table may use, with its margins.</param>
    /// <param name="insets">The space the table takes besides its columns.</param>
    /// <param name="offsets">Receives the offset of each cell from the border box of the table, which is half the cell spacing inside its column.</param>
    /// <param name="tableWidth">Receives the width of the border box of the table.</param>
    /// <returns>The width of each column.</returns>
    internal static double[] Calculate(GridLength[] user, double available, in FlowTableInsets insets, out double[] offsets, out double tableWidth)
    {
        var solver = new FlowTableColumns(user, in insets);
        return solver.Solve(available, out offsets, out tableWidth);
    }

    /// <summary>Checks whether two widths are equal within the precision of WPF (DoubleUtil.AreClose).</summary>
    /// <param name="first">The first width.</param>
    /// <param name="second">The second width.</param>
    /// <returns>Whether the widths are close.</returns>
    private static bool Close(double first, double second)
    {
        var tolerance = (Math.Abs(first) + Math.Abs(second) + CloseBias) * Epsilon;
        return Math.Abs(first - second) <= tolerance;
    }

    /// <summary>Checks whether a width is greater than another and not close to it.</summary>
    /// <param name="value">The width.</param>
    /// <param name="other">The other width.</param>
    /// <returns>Whether the width is greater.</returns>
    private static bool Greater(double value, double other) => value > other && !Close(value, other);

    /// <summary>Checks whether a width is less than another and not close to it.</summary>
    /// <param name="value">The width.</param>
    /// <param name="other">The other width.</param>
    /// <returns>Whether the width is less.</returns>
    private static bool Less(double value, double other) => value < other && !Close(value, other);

    /// <summary>Checks whether a width fits into a space.</summary>
    /// <param name="width">The width.</param>
    /// <param name="space">The space.</param>
    /// <returns>Whether the width is not greater than the space.</returns>
    private static bool Fits(double width, double space) => width <= space || Close(width, space);

    /// <summary>Gets the smallest and largest width of a column.</summary>
    /// <param name="width">The width the user asked for.</param>
    /// <returns>The smallest and largest width.</returns>
    private static (double Min, double Max) GetLimits(GridLength width) =>
        width.GridUnitType == GridUnitType.Pixel ? (width.Value, width.Value) : (UnboundedMin, UnboundedMax);

    /// <summary>Shares a width between columns of one kind between their smallest and largest widths.</summary>
    /// <param name="min">The smallest width of the column.</param>
    /// <param name="max">The largest width of the column.</param>
    /// <param name="total">The width of all columns of the kind together.</param>
    /// <param name="totalMin">The sum of the smallest widths.</param>
    /// <param name="totalMax">The sum of the largest widths.</param>
    /// <param name="hasRange">Whether the columns have a range between their smallest and largest widths.</param>
    /// <returns>The width of the column.</returns>
    private static double Distribute(double min, double max, double total, double totalMin, double totalMax, bool hasRange)
    {
        if (Greater(total, totalMax))
        {
            return max + (max * (total - totalMax) / totalMax);
        }

        if (Close(total, totalMax))
        {
            return max;
        }

        if (Close(total, totalMin))
        {
            return min;
        }

        if (total >= totalMax)
        {
            return 0;
        }

        return hasRange
            ? max - ((max - min) * (totalMax - total) / (totalMax - totalMin))
            : max - (max * (totalMax - total) / totalMax);
    }

    /// <summary>Runs the algorithm.</summary>
    /// <param name="available">The width the table may use.</param>
    /// <param name="offsets">Receives the cell offsets.</param>
    /// <param name="tableWidth">Receives the width of the border box.</param>
    /// <returns>The column widths.</returns>
    private double[] Solve(double available, out double[] offsets, out double tableWidth)
    {
        var tableMin = _totalPadding;
        var tableMax = _totalPadding;
        for (var index = 0; index < _user.Length; index++)
        {
            var (min, max) = GetLimits(_user[index]);
            _min[index] = min;
            _max[index] = max;
            tableMin += min;
            tableMax += max;
        }

        Accumulate();
        var userWidth = GetTableUserWidth(available, tableMin, tableMax);
        if (userWidth >= _totalPadding || Close(userWidth, _totalPadding))
        {
            userWidth -= _totalPadding;
        }

        var absoluteAndAuto = GetAbsoluteAndAutoWidth(userWidth);
        DistributeAbsoluteAndAuto(absoluteAndAuto, out var absoluteWidths, out var autoWidths);
        var starShare = userWidth > 0 ? FullPercent * (userWidth - absoluteWidths - autoWidths) / userWidth : 0;
        return Place(userWidth, absoluteWidths, autoWidths, starShare, out offsets, out tableWidth);
    }

    /// <summary>Sums up the limits of the columns by kind (step 1).</summary>
    private void Accumulate()
    {
        for (var index = 0; index < _user.Length; index++)
        {
            var width = _user[index];
            if (width.IsAuto)
            {
                _autoMin += _min[index];
                _autoMax += _max[index];
            }
            else if (width.IsStar)
            {
                AccumulateStar(index, width.Value);
            }
            else
            {
                _absoluteMin += _min[index];
                _absoluteMax += _max[index];
            }
        }
    }

    /// <summary>Adds a star column, which WPF treats as a percentage of the table.</summary>
    /// <param name="index">The column index.</param>
    /// <param name="value">The star value.</param>
    private void AccumulateStar(int index, double value)
    {
        var percent = Math.Max(0, value);
        if (_totalPercent + percent > FullPercent)
        {
            percent = FullPercent - _totalPercent;
            _totalPercent = FullPercent;
        }
        else
        {
            _totalPercent += percent;
        }

        _percent[index] = percent;
        var ratio = percent == 0 ? 1 : percent;
        if (_max[index] * _ratioDiv > ratio * _ratioMul)
        {
            _ratioMul = _max[index];
            _ratioDiv = ratio;
        }

        _scalableMin += _min[index];
    }

    /// <summary>Gets the width of the table including its padding (step 2).</summary>
    /// <param name="available">The width the table may use.</param>
    /// <param name="tableMin">The smallest width of the table.</param>
    /// <param name="tableMax">The largest width of the table.</param>
    /// <returns>The width of the table.</returns>
    private double GetTableUserWidth(double available, double tableMin, double tableMax)
    {
        if (_totalPercent <= 0)
        {
            if (Less(tableMax, available))
            {
                return tableMax;
            }

            return Greater(tableMin, available) ? tableMin : available;
        }

        var rest = FullPercent - _totalPercent;
        if (rest > 0 && Greater((_absoluteMax + _autoMax) * _ratioDiv, rest * _ratioMul))
        {
            _ratioMul = _absoluteMax + _autoMax;
            _ratioDiv = rest;
        }

        var width = GetPercentTableWidth(available, rest);
        return Less(width, tableMin) ? tableMin : width;
    }

    /// <summary>Gets the width of a table that has star columns from the ratio of their largest width to their percentage.</summary>
    /// <param name="available">The width the table may use.</param>
    /// <param name="rest">The percentage that the star columns leave.</param>
    /// <returns>The width of the table.</returns>
    private double GetPercentTableWidth(double available, double rest)
    {
        if (rest <= 0 && !Close(_absoluteMax + _autoMax, 0))
        {
            return available;
        }

        var width = (_ratioMul * FullPercent / _ratioDiv) + _totalPadding;
        return Greater(width, available) ? available : width;
    }

    /// <summary>Gets the width that the absolute and automatic columns share (step 4).</summary>
    /// <param name="userWidth">The width of the table without its padding.</param>
    /// <returns>The shared width.</returns>
    private double GetAbsoluteAndAutoWidth(double userWidth)
    {
        if (_autoMax + _absoluteMax <= 0 || Close(_autoMax + _absoluteMax, 0))
        {
            return 0;
        }

        var shared = (FullPercent - _totalPercent) * userWidth / FullPercent;
        if (Less(shared, _absoluteMin + _autoMin))
        {
            shared = _absoluteMin + _autoMin;
        }

        var limit = userWidth - _scalableMin;
        return Greater(shared, limit) ? limit : shared;
    }

    /// <summary>Splits the shared width between the absolute and the automatic columns.</summary>
    /// <param name="shared">The shared width.</param>
    /// <param name="absoluteWidths">Receives the width of the absolute columns together.</param>
    /// <param name="autoWidths">Receives the width of the automatic columns together.</param>
    private void DistributeAbsoluteAndAuto(double shared, out double absoluteWidths, out double autoWidths)
    {
        var hasAuto = _autoMax > 0 && !Close(_autoMax, 0);
        if (_absoluteMax <= 0 || Close(_absoluteMax, 0))
        {
            absoluteWidths = 0;
            autoWidths = hasAuto ? GetAutoOnlyWidth(shared) : 0;
            return;
        }

        absoluteWidths = Greater(_absoluteMax, shared) ? shared : _absoluteMax;
        if (hasAuto)
        {
            SplitBetweenKinds(shared, ref absoluteWidths, out autoWidths);
            return;
        }

        autoWidths = 0;
        absoluteWidths = Less(absoluteWidths, shared) ? shared : absoluteWidths;
    }

    /// <summary>Gets the width of the automatic columns when there are no absolute columns.</summary>
    /// <param name="shared">The shared width.</param>
    /// <returns>The width.</returns>
    private double GetAutoOnlyWidth(double shared) => Less(_autoMin, shared) ? shared : _autoMin;

    /// <summary>Gives the automatic columns what the absolute columns leave, or the absolute columns their smallest width when that is not enough.</summary>
    /// <param name="shared">The shared width.</param>
    /// <param name="absoluteWidths">The width of the absolute columns together, which may shrink to their smallest width.</param>
    /// <param name="autoWidths">Receives the width of the automatic columns together.</param>
    private void SplitBetweenKinds(double shared, ref double absoluteWidths, out double autoWidths)
    {
        autoWidths = _autoMin;
        if (Fits(absoluteWidths + autoWidths, shared))
        {
            autoWidths = shared - absoluteWidths;
            return;
        }

        absoluteWidths = _absoluteMin;
        if (!Fits(absoluteWidths + autoWidths, shared))
        {
            return;
        }

        absoluteWidths = shared - autoWidths;
    }

    /// <summary>Gives each column its width and offset (the last loop of ValidateTableWidths).</summary>
    /// <param name="userWidth">The width of the table without its padding.</param>
    /// <param name="absoluteWidths">The width of the absolute columns together.</param>
    /// <param name="autoWidths">The width of the automatic columns together.</param>
    /// <param name="starShare">The percentage of the table the star columns take.</param>
    /// <param name="offsets">Receives the cell offsets.</param>
    /// <param name="tableWidth">Receives the width of the border box.</param>
    /// <returns>The column widths.</returns>
    private double[] Place(double userWidth, double absoluteWidths, double autoWidths, double starShare, out double[] offsets, out double tableWidth)
    {
        var widths = new double[_user.Length];
        offsets = new double[_user.Length];
        var position = _insets.Leading;
        for (var index = 0; index < widths.Length; index++)
        {
            widths[index] = GetWidth(index, userWidth, absoluteWidths, autoWidths, starShare);
            offsets[index] = position + (_insets.Spacing * HalfSpacing);
            position += widths[index] + _insets.Spacing;
        }

        tableWidth = position + _insets.Trailing;
        return widths;
    }

    /// <summary>Gets the width of one column.</summary>
    /// <param name="index">The column index.</param>
    /// <param name="userWidth">The width of the table without its padding.</param>
    /// <param name="absoluteWidths">The width of the absolute columns together.</param>
    /// <param name="autoWidths">The width of the automatic columns together.</param>
    /// <param name="starShare">The percentage of the table the star columns take.</param>
    /// <returns>The width.</returns>
    private double GetWidth(int index, double userWidth, double absoluteWidths, double autoWidths, double starShare)
    {
        if (_user[index].IsAuto)
        {
            return Distribute(_min[index], _max[index], autoWidths, _autoMin, _autoMax, true);
        }

        if (_user[index].IsStar)
        {
            var share = _totalPercent > 0 ? userWidth * (starShare * _percent[index] / _totalPercent) / FullPercent : 0;
            return _min[index] + Math.Max(0, share - _min[index]);
        }

        return Distribute(_min[index], _max[index], absoluteWidths, _absoluteMin, _absoluteMax, !Close(_absoluteMax, _absoluteMin));
    }
}
