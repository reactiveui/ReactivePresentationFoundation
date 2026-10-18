// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Source-extracted context-null subset; see PROVENANCE.txt for retained source
// and exact adaptations. This is NOT a reference to the candidate product.
using MS.Internal;

struct Color
{
    internal struct ScRgb { internal float a, r, g, b; }
    internal struct SRgb { internal byte a, r, g, b; }
    internal ScRgb scRgbColor;
    internal SRgb sRgbColor;
    internal bool isFromScRgb;

    public static Color FromScRgb(float a, float r, float g, float b)
    {
        Color c1 = new Color();

        c1.scRgbColor.r = r;
        c1.scRgbColor.g = g;
        c1.scRgbColor.b = b;
        c1.scRgbColor.a = a;
        if (a < 0.0f)
        {
            a = 0.0f;
        }
        else if (a > 1.0f)
        {
            a = 1.0f;
        }

        c1.sRgbColor.a = (byte)((a * 255.0f) + 0.5f);
        c1.sRgbColor.r = ScRgbTosRgb(c1.scRgbColor.r);
        c1.sRgbColor.g = ScRgbTosRgb(c1.scRgbColor.g);
        c1.sRgbColor.b = ScRgbTosRgb(c1.scRgbColor.b);

        c1.isFromScRgb = true;

        return c1;
    }

    public static Color FromArgb(byte a, byte r, byte g, byte b)
    {
        Color c1 = new Color();

        c1.scRgbColor.a = (float)a / 255.0f;
        c1.scRgbColor.r = sRgbToScRgb(r);
        c1.scRgbColor.g = sRgbToScRgb(g);
        c1.scRgbColor.b = sRgbToScRgb(b);
        c1.sRgbColor.a = a;
        c1.sRgbColor.r = ScRgbTosRgb(c1.scRgbColor.r);
        c1.sRgbColor.g = ScRgbTosRgb(c1.scRgbColor.g);
        c1.sRgbColor.b = ScRgbTosRgb(c1.scRgbColor.b);

        c1.isFromScRgb = false;

        return c1;
    }

    public static bool AreClose(Color color1, Color color2)
    {
        return color1.IsClose(color2);
    }

    private bool IsClose(Color color)
    {
        bool result = true;
        result = result && FloatUtil.AreClose(scRgbColor.r, color.scRgbColor.r);
        result = result && FloatUtil.AreClose(scRgbColor.g, color.scRgbColor.g);
        result = result && FloatUtil.AreClose(scRgbColor.b, color.scRgbColor.b);
        return result && FloatUtil.AreClose(scRgbColor.a, color.scRgbColor.a);
    }

    public void Clamp()
    {
        scRgbColor.r = (scRgbColor.r < 0) ? 0 : (scRgbColor.r > 1.0f) ? 1.0f : scRgbColor.r;
        scRgbColor.g = (scRgbColor.g < 0) ? 0 : (scRgbColor.g > 1.0f) ? 1.0f : scRgbColor.g;
        scRgbColor.b = (scRgbColor.b < 0) ? 0 : (scRgbColor.b > 1.0f) ? 1.0f : scRgbColor.b;
        scRgbColor.a = (scRgbColor.a < 0) ? 0 : (scRgbColor.a > 1.0f) ? 1.0f : scRgbColor.a;
        sRgbColor.a = (byte)(scRgbColor.a * 255f);
        sRgbColor.r = ScRgbTosRgb(scRgbColor.r);
        sRgbColor.g = ScRgbTosRgb(scRgbColor.g);
        sRgbColor.b = ScRgbTosRgb(scRgbColor.b);
    }

    public static Color operator +(Color color1, Color color2)
    {
        Color c1 = FromScRgb(
              color1.scRgbColor.a + color2.scRgbColor.a,
              color1.scRgbColor.r + color2.scRgbColor.r,
              color1.scRgbColor.g + color2.scRgbColor.g,
              color1.scRgbColor.b + color2.scRgbColor.b);
        return c1;
    }

    public static Color Add(Color color1, Color color2)
    {
        return (color1 + color2);
    }

    public static Color operator -(Color color1, Color color2)
    {
        Color c1 = FromScRgb(
            color1.scRgbColor.a - color2.scRgbColor.a,
            color1.scRgbColor.r - color2.scRgbColor.r,
            color1.scRgbColor.g - color2.scRgbColor.g,
            color1.scRgbColor.b - color2.scRgbColor.b
            );
        return c1;
    }

    public static Color Subtract(Color color1, Color color2)
    {
        return (color1 - color2);
    }

    public static Color operator *(Color color, float coefficient)
    {
        Color c1 = FromScRgb(color.scRgbColor.a * coefficient, color.scRgbColor.r * coefficient, color.scRgbColor.g * coefficient, color.scRgbColor.b * coefficient);
        return c1;
    }

    public static Color Multiply(Color color, float coefficient)
    {
        return (color * coefficient);
    }

    public byte A
    {
        get { return sRgbColor.a; }
        set { scRgbColor.a = (float)value / 255.0f; sRgbColor.a = value; }
    }
    public byte R
    {
        get { return sRgbColor.r; }
        set { scRgbColor.r = sRgbToScRgb(value); sRgbColor.r = value; }
    }
    public byte G
    {
        get { return sRgbColor.g; }
        set { scRgbColor.g = sRgbToScRgb(value); sRgbColor.g = value; }
    }
    public byte B
    {
        get { return sRgbColor.b; }
        set { scRgbColor.b = sRgbToScRgb(value); sRgbColor.b = value; }
    }
    public float ScA
    {
        get { return scRgbColor.a; }
        set
        {
            scRgbColor.a = value;
            if (value < 0.0f) { sRgbColor.a = 0; }
            else if (value > 1.0f) { sRgbColor.a = (byte)255; }
            else { sRgbColor.a = (byte)(value * 255f); }
        }
    }
    public float ScR
    {
        get { return scRgbColor.r; }
        set { scRgbColor.r = value; sRgbColor.r = ScRgbTosRgb(value); }
    }
    public float ScG
    {
        get { return scRgbColor.g; }
        set { scRgbColor.g = value; sRgbColor.g = ScRgbTosRgb(value); }
    }
    public float ScB
    {
        get { return scRgbColor.b; }
        set { scRgbColor.b = value; sRgbColor.b = ScRgbTosRgb(value); }
    }

    private static float sRgbToScRgb(byte bval)
    {
        float val = ((float)bval / 255.0f);

        if (!(val > 0.0))
        {
            return (0.0f);
        }
        else if (val <= 0.04045)
        {
            return (val / 12.92f);
        }
        else if (val < 1.0f)
        {
            return (float)Math.Pow(((double)val + 0.055) / 1.055, 2.4);
        }
        else
        {
            return (1.0f);
        }
    }

    private static byte ScRgbTosRgb(float val)
    {
        if (!(val > 0.0))
        {
            return (0);
        }
        else if (val <= 0.0031308)
        {
            return ((byte)((255.0f * val * 12.92f) + 0.5f));
        }
        else if (val < 1.0)
        {
            return ((byte)((255.0f * ((1.055f * (float)Math.Pow((double)val, (1.0 / 2.4))) - 0.055f)) + 0.5f));
        }
        else
        {
            return (255);
        }
    }
}
