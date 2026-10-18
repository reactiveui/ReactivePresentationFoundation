// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Source-extracted context-null subset; see PROVENANCE.txt for retained source
// and exact adaptations. This is NOT a reference to the candidate product.
using MS.Internal;

namespace System.Windows.Media
{
public struct Color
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
        internal static Color FromUInt32(uint argb)// internal legacy sRGB interface
        {
            Color c1 = new Color();

            c1.sRgbColor.a = (byte)((argb & 0xff000000) >> 24);
            c1.sRgbColor.r = (byte)((argb & 0x00ff0000) >> 16);
            c1.sRgbColor.g = (byte)((argb & 0x0000ff00) >> 8);
            c1.sRgbColor.b = (byte)(argb & 0x000000ff);
            c1.scRgbColor.a = (float)c1.sRgbColor.a / 255.0f;
            c1.scRgbColor.r = sRgbToScRgb(c1.sRgbColor.r);  // note that context is undefined and thus unloaded
            c1.scRgbColor.g = sRgbToScRgb(c1.sRgbColor.g);
            c1.scRgbColor.b = sRgbToScRgb(c1.sRgbColor.b);

            c1.isFromScRgb = false;

            return c1;
        }

    public byte A => sRgbColor.a;
    public byte R => sRgbColor.r;
    public byte G => sRgbColor.g;
    public byte B => sRgbColor.b;
    public float ScA => scRgbColor.a;
    public float ScR => scRgbColor.r;
    public float ScG => scRgbColor.g;
    public float ScB => scRgbColor.b;

    public string ToString(IFormatProvider provider)
    {
        string format = isFromScRgb ? "R" : null;
        return ConvertToString(format, provider);
    }

    internal string ConvertToString(string format, IFormatProvider provider)
    {
        if (format == null)
        {
            return string.Create(provider, stackalloc char[128], $"#{this.sRgbColor.a:X2}{this.sRgbColor.r:X2}{this.sRgbColor.g:X2}{this.sRgbColor.b:X2}");
        }
        else
        {
            char separator = MS.Internal.TokenizerHelper.GetNumericListSeparator(provider);
            return string.Format(provider,
                $"sc#{{1:{format}}}{{0}} {{2:{format}}}{{0}} {{3:{format}}}{{0}} {{4:{format}}}",
                separator, scRgbColor.a, scRgbColor.r, scRgbColor.g, scRgbColor.b);
        }
    }
}
}
