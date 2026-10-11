using System.Windows.Media;

public static class CanonicalFontBinding
{
    public static bool Equal(FontFamily left, FontFamily? right) => left.Equals(right);
}
