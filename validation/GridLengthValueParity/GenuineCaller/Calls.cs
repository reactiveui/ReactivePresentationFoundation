#nullable disable
using System.Windows;
namespace GridLengthValueParity.Genuine;
public static partial class Calls
{
    public static GridLength Create(double value, GridUnitType mode) => new(value, mode);
    public static GridLength Pixels(double value) => new(value);
    public static GridLength Default() => default;
    public static GridLength Auto() => GridLength.Auto;
    public static (double value, GridUnitType mode, bool absolute, bool auto, bool star, int hash, string text) Describe(GridLength value) => (value.Value, value.GridUnitType, value.IsAbsolute, value.IsAuto, value.IsStar, value.GetHashCode(), value.ToString());
    public static (bool obj, bool typed, bool equal, bool unequal) Compare(GridLength left, GridLength right) => (left.Equals((object)right), left.Equals(right), left == right, left != right);
    public static bool CompareObject(GridLength left, object right) => left.Equals(right);
    public static bool Equatable(GridLength left, GridLength right) => ((IEquatable<GridLength>)left).Equals(right);
}
