// PRIVATE source extraction, NOT Windows WPF runtime execution.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Globalization;
using System.Runtime.InteropServices;
class Program
{
    static int Bits(float value) => BitConverter.SingleToInt32Bits(value);
    static float Clamp(float value) => value < 0 ? 0 : value > 1.0f ? 1.0f : value;
    static byte FactoryAlpha(float a)
    {
        if (a < 0.0f) a = 0.0f;
        else if (a > 1.0f) a = 1.0f;
        return (byte)((a * 255.0f) + 0.5f);
    }
    static byte SetterAlpha(float value)
    {
        if (value < 0.0f) return 0;
        else if (value > 1.0f) return 255;
        else return (byte)(value * 255f);
    }
    static void Main()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        Console.Error.WriteLine($"PRIVATE source oracle; {RuntimeInformation.FrameworkDescription}; {RuntimeInformation.OSDescription}; {RuntimeInformation.ProcessArchitecture}");
        Console.WriteLine("# byte rows: D,input,decodedBits,alphaBits,encodedByte; float rows: F,inputBits,encodedByte,factoryAlpha,setterAlpha,clampedBits,clampedRgb,clampedAlpha");
        for (int i = 0; i < 256; i++)
            Console.WriteLine($"D,{i},{Bits(sRgbToScRgb((byte)i))},{Bits((float)i / 255.0f)},{ScRgbTosRgb(sRgbToScRgb((byte)i))}");
        var values = new HashSet<int>();
        void Add(float f) => values.Add(Bits(f));
        foreach (float f in new[] { float.NegativeInfinity, -float.MaxValue, -2f, -1f, -float.Epsilon, -0f, 0f, float.Epsilon, .0031308f, .25f, .5f, .75f, 1f, 2f, float.MaxValue, float.PositiveInfinity, float.NaN, BitConverter.Int32BitsToSingle(0x7fc00001) })
        { Add(f); if (float.IsFinite(f)) { Add(float.BitDecrement(f)); Add(float.BitIncrement(f)); } }
        for (int k = 0; k < 255; k++)
        { float f = (float)((k + .5) / 255.0); Add(f); Add(float.BitDecrement(f)); Add(float.BitIncrement(f)); }
        foreach (int bits in values.Order())
        {
            float f = BitConverter.Int32BitsToSingle(bits), c = Clamp(f);
            Console.WriteLine($"F,{bits},{ScRgbTosRgb(f)},{FactoryAlpha(f)},{SetterAlpha(f)},{Bits(c)},{ScRgbTosRgb(c)},{(byte)(c * 255f)}");
        }
    }
        private static float sRgbToScRgb(byte bval)
        {
            float val = ((float)bval / 255.0f);

            if (!(val > 0.0))       // Handles NaN case too. (Though, NaN isn't actually
                                    // possible in this case.)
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

        ///<summary>
        /// private helper function to set context values from a color value with a set context and ScRgb values
        ///</summary>
        ///
        private static byte ScRgbTosRgb(float val)
        {
            if (!(val > 0.0))       // Handles NaN case too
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
