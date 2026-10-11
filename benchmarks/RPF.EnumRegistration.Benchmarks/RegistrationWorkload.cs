// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using static RPF.EnumRegistration.Benchmarks.Enums;

namespace RPF.EnumRegistration.Benchmarks;

/// <summary>Sixty-four enums registered the way the runtime registration generator registers them.</summary>
internal static class RegistrationWorkload
{
    /// <summary>Registers every enum with the conversion registration the generator wrote before typed value tables.</summary>
    internal static void RegisterConverters()
    {
        RegisterConverters0();
        RegisterConverters1();
        RegisterConverters2();
        RegisterConverters3();
    }

    /// <summary>Registers every enum with the typed value table the generator writes now.</summary>
    internal static void RegisterTables()
    {
        RegisterTables0();
        RegisterTables1();
        RegisterTables2();
        RegisterTables3();
    }

    /// <summary>Registers the conversion of enums 0 to 15.</summary>
    private static void RegisterConverters0()
    {
        RuntimeTypeRegistration<E00>.RegisterConverter();
        RuntimeTypeRegistration<E01>.RegisterConverter();
        RuntimeTypeRegistration<E02>.RegisterConverter();
        RuntimeTypeRegistration<E03>.RegisterConverter();
        RuntimeTypeRegistration<E04>.RegisterConverter();
        RuntimeTypeRegistration<E05>.RegisterConverter();
        RuntimeTypeRegistration<E06>.RegisterConverter();
        RuntimeTypeRegistration<E07>.RegisterConverter();
        RuntimeTypeRegistration<E08>.RegisterConverter();
        RuntimeTypeRegistration<E09>.RegisterConverter();
        RuntimeTypeRegistration<E10>.RegisterConverter();
        RuntimeTypeRegistration<E11>.RegisterConverter();
        RuntimeTypeRegistration<E12>.RegisterConverter();
        RuntimeTypeRegistration<E13>.RegisterConverter();
        RuntimeTypeRegistration<E14>.RegisterConverter();
        RuntimeTypeRegistration<E15>.RegisterConverter();
    }

    /// <summary>Registers the conversion of enums 16 to 31.</summary>
    private static void RegisterConverters1()
    {
        RuntimeTypeRegistration<E16>.RegisterConverter();
        RuntimeTypeRegistration<E17>.RegisterConverter();
        RuntimeTypeRegistration<E18>.RegisterConverter();
        RuntimeTypeRegistration<E19>.RegisterConverter();
        RuntimeTypeRegistration<E20>.RegisterConverter();
        RuntimeTypeRegistration<E21>.RegisterConverter();
        RuntimeTypeRegistration<E22>.RegisterConverter();
        RuntimeTypeRegistration<E23>.RegisterConverter();
        RuntimeTypeRegistration<E24>.RegisterConverter();
        RuntimeTypeRegistration<E25>.RegisterConverter();
        RuntimeTypeRegistration<E26>.RegisterConverter();
        RuntimeTypeRegistration<E27>.RegisterConverter();
        RuntimeTypeRegistration<E28>.RegisterConverter();
        RuntimeTypeRegistration<E29>.RegisterConverter();
        RuntimeTypeRegistration<E30>.RegisterConverter();
        RuntimeTypeRegistration<E31>.RegisterConverter();
    }

    /// <summary>Registers the conversion of enums 32 to 47.</summary>
    private static void RegisterConverters2()
    {
        RuntimeTypeRegistration<E32>.RegisterConverter();
        RuntimeTypeRegistration<E33>.RegisterConverter();
        RuntimeTypeRegistration<E34>.RegisterConverter();
        RuntimeTypeRegistration<E35>.RegisterConverter();
        RuntimeTypeRegistration<E36>.RegisterConverter();
        RuntimeTypeRegistration<E37>.RegisterConverter();
        RuntimeTypeRegistration<E38>.RegisterConverter();
        RuntimeTypeRegistration<E39>.RegisterConverter();
        RuntimeTypeRegistration<E40>.RegisterConverter();
        RuntimeTypeRegistration<E41>.RegisterConverter();
        RuntimeTypeRegistration<E42>.RegisterConverter();
        RuntimeTypeRegistration<E43>.RegisterConverter();
        RuntimeTypeRegistration<E44>.RegisterConverter();
        RuntimeTypeRegistration<E45>.RegisterConverter();
        RuntimeTypeRegistration<E46>.RegisterConverter();
        RuntimeTypeRegistration<E47>.RegisterConverter();
    }

    /// <summary>Registers the conversion of enums 48 to 63.</summary>
    private static void RegisterConverters3()
    {
        RuntimeTypeRegistration<E48>.RegisterConverter();
        RuntimeTypeRegistration<E49>.RegisterConverter();
        RuntimeTypeRegistration<E50>.RegisterConverter();
        RuntimeTypeRegistration<E51>.RegisterConverter();
        RuntimeTypeRegistration<E52>.RegisterConverter();
        RuntimeTypeRegistration<E53>.RegisterConverter();
        RuntimeTypeRegistration<E54>.RegisterConverter();
        RuntimeTypeRegistration<E55>.RegisterConverter();
        RuntimeTypeRegistration<E56>.RegisterConverter();
        RuntimeTypeRegistration<E57>.RegisterConverter();
        RuntimeTypeRegistration<E58>.RegisterConverter();
        RuntimeTypeRegistration<E59>.RegisterConverter();
        RuntimeTypeRegistration<E60>.RegisterConverter();
        RuntimeTypeRegistration<E61>.RegisterConverter();
        RuntimeTypeRegistration<E62>.RegisterConverter();
        RuntimeTypeRegistration<E63>.RegisterConverter();
    }

    /// <summary>Registers the value tables of enums 0 to 15.</summary>
    private static void RegisterTables0()
    {
        RuntimeEnumRegistration<E00>.Register(static () => new E00[] { E00.None, E00.Read, E00.Write, E00.Execute, E00.Delete, E00.Admin });
        RuntimeEnumRegistration<E01>.Register(static () => new E01[] { E01.None, E01.Read, E01.Write, E01.Execute, E01.Delete, E01.Admin });
        RuntimeEnumRegistration<E02>.Register(static () => new E02[] { E02.None, E02.Read, E02.Write, E02.Execute, E02.Delete, E02.Admin });
        RuntimeEnumRegistration<E03>.Register(static () => new E03[] { E03.None, E03.Read, E03.Write, E03.Execute, E03.Delete, E03.Admin });
        RuntimeEnumRegistration<E04>.Register(static () => new E04[] { E04.None, E04.Read, E04.Write, E04.Execute, E04.Delete, E04.Admin });
        RuntimeEnumRegistration<E05>.Register(static () => new E05[] { E05.None, E05.Read, E05.Write, E05.Execute, E05.Delete, E05.Admin });
        RuntimeEnumRegistration<E06>.Register(static () => new E06[] { E06.None, E06.Read, E06.Write, E06.Execute, E06.Delete, E06.Admin });
        RuntimeEnumRegistration<E07>.Register(static () => new E07[] { E07.None, E07.Read, E07.Write, E07.Execute, E07.Delete, E07.Admin });
        RuntimeEnumRegistration<E08>.Register(static () => new E08[] { E08.None, E08.Read, E08.Write, E08.Execute, E08.Delete, E08.Admin });
        RuntimeEnumRegistration<E09>.Register(static () => new E09[] { E09.None, E09.Read, E09.Write, E09.Execute, E09.Delete, E09.Admin });
        RuntimeEnumRegistration<E10>.Register(static () => new E10[] { E10.None, E10.Read, E10.Write, E10.Execute, E10.Delete, E10.Admin });
        RuntimeEnumRegistration<E11>.Register(static () => new E11[] { E11.None, E11.Read, E11.Write, E11.Execute, E11.Delete, E11.Admin });
        RuntimeEnumRegistration<E12>.Register(static () => new E12[] { E12.None, E12.Read, E12.Write, E12.Execute, E12.Delete, E12.Admin });
        RuntimeEnumRegistration<E13>.Register(static () => new E13[] { E13.None, E13.Read, E13.Write, E13.Execute, E13.Delete, E13.Admin });
        RuntimeEnumRegistration<E14>.Register(static () => new E14[] { E14.None, E14.Read, E14.Write, E14.Execute, E14.Delete, E14.Admin });
        RuntimeEnumRegistration<E15>.Register(static () => new E15[] { E15.None, E15.Read, E15.Write, E15.Execute, E15.Delete, E15.Admin });
    }

    /// <summary>Registers the value tables of enums 16 to 31.</summary>
    private static void RegisterTables1()
    {
        RuntimeEnumRegistration<E16>.Register(static () => new E16[] { E16.None, E16.Read, E16.Write, E16.Execute, E16.Delete, E16.Admin });
        RuntimeEnumRegistration<E17>.Register(static () => new E17[] { E17.None, E17.Read, E17.Write, E17.Execute, E17.Delete, E17.Admin });
        RuntimeEnumRegistration<E18>.Register(static () => new E18[] { E18.None, E18.Read, E18.Write, E18.Execute, E18.Delete, E18.Admin });
        RuntimeEnumRegistration<E19>.Register(static () => new E19[] { E19.None, E19.Read, E19.Write, E19.Execute, E19.Delete, E19.Admin });
        RuntimeEnumRegistration<E20>.Register(static () => new E20[] { E20.None, E20.Read, E20.Write, E20.Execute, E20.Delete, E20.Admin });
        RuntimeEnumRegistration<E21>.Register(static () => new E21[] { E21.None, E21.Read, E21.Write, E21.Execute, E21.Delete, E21.Admin });
        RuntimeEnumRegistration<E22>.Register(static () => new E22[] { E22.None, E22.Read, E22.Write, E22.Execute, E22.Delete, E22.Admin });
        RuntimeEnumRegistration<E23>.Register(static () => new E23[] { E23.None, E23.Read, E23.Write, E23.Execute, E23.Delete, E23.Admin });
        RuntimeEnumRegistration<E24>.Register(static () => new E24[] { E24.None, E24.Read, E24.Write, E24.Execute, E24.Delete, E24.Admin });
        RuntimeEnumRegistration<E25>.Register(static () => new E25[] { E25.None, E25.Read, E25.Write, E25.Execute, E25.Delete, E25.Admin });
        RuntimeEnumRegistration<E26>.Register(static () => new E26[] { E26.None, E26.Read, E26.Write, E26.Execute, E26.Delete, E26.Admin });
        RuntimeEnumRegistration<E27>.Register(static () => new E27[] { E27.None, E27.Read, E27.Write, E27.Execute, E27.Delete, E27.Admin });
        RuntimeEnumRegistration<E28>.Register(static () => new E28[] { E28.None, E28.Read, E28.Write, E28.Execute, E28.Delete, E28.Admin });
        RuntimeEnumRegistration<E29>.Register(static () => new E29[] { E29.None, E29.Read, E29.Write, E29.Execute, E29.Delete, E29.Admin });
        RuntimeEnumRegistration<E30>.Register(static () => new E30[] { E30.None, E30.Read, E30.Write, E30.Execute, E30.Delete, E30.Admin });
        RuntimeEnumRegistration<E31>.Register(static () => new E31[] { E31.None, E31.Read, E31.Write, E31.Execute, E31.Delete, E31.Admin });
    }

    /// <summary>Registers the value tables of enums 32 to 47.</summary>
    private static void RegisterTables2()
    {
        RuntimeEnumRegistration<E32>.Register(static () => new E32[] { E32.None, E32.Read, E32.Write, E32.Execute, E32.Delete, E32.Admin });
        RuntimeEnumRegistration<E33>.Register(static () => new E33[] { E33.None, E33.Read, E33.Write, E33.Execute, E33.Delete, E33.Admin });
        RuntimeEnumRegistration<E34>.Register(static () => new E34[] { E34.None, E34.Read, E34.Write, E34.Execute, E34.Delete, E34.Admin });
        RuntimeEnumRegistration<E35>.Register(static () => new E35[] { E35.None, E35.Read, E35.Write, E35.Execute, E35.Delete, E35.Admin });
        RuntimeEnumRegistration<E36>.Register(static () => new E36[] { E36.None, E36.Read, E36.Write, E36.Execute, E36.Delete, E36.Admin });
        RuntimeEnumRegistration<E37>.Register(static () => new E37[] { E37.None, E37.Read, E37.Write, E37.Execute, E37.Delete, E37.Admin });
        RuntimeEnumRegistration<E38>.Register(static () => new E38[] { E38.None, E38.Read, E38.Write, E38.Execute, E38.Delete, E38.Admin });
        RuntimeEnumRegistration<E39>.Register(static () => new E39[] { E39.None, E39.Read, E39.Write, E39.Execute, E39.Delete, E39.Admin });
        RuntimeEnumRegistration<E40>.Register(static () => new E40[] { E40.None, E40.Read, E40.Write, E40.Execute, E40.Delete, E40.Admin });
        RuntimeEnumRegistration<E41>.Register(static () => new E41[] { E41.None, E41.Read, E41.Write, E41.Execute, E41.Delete, E41.Admin });
        RuntimeEnumRegistration<E42>.Register(static () => new E42[] { E42.None, E42.Read, E42.Write, E42.Execute, E42.Delete, E42.Admin });
        RuntimeEnumRegistration<E43>.Register(static () => new E43[] { E43.None, E43.Read, E43.Write, E43.Execute, E43.Delete, E43.Admin });
        RuntimeEnumRegistration<E44>.Register(static () => new E44[] { E44.None, E44.Read, E44.Write, E44.Execute, E44.Delete, E44.Admin });
        RuntimeEnumRegistration<E45>.Register(static () => new E45[] { E45.None, E45.Read, E45.Write, E45.Execute, E45.Delete, E45.Admin });
        RuntimeEnumRegistration<E46>.Register(static () => new E46[] { E46.None, E46.Read, E46.Write, E46.Execute, E46.Delete, E46.Admin });
        RuntimeEnumRegistration<E47>.Register(static () => new E47[] { E47.None, E47.Read, E47.Write, E47.Execute, E47.Delete, E47.Admin });
    }

    /// <summary>Registers the value tables of enums 48 to 63.</summary>
    private static void RegisterTables3()
    {
        RuntimeEnumRegistration<E48>.Register(static () => new E48[] { E48.None, E48.Read, E48.Write, E48.Execute, E48.Delete, E48.Admin });
        RuntimeEnumRegistration<E49>.Register(static () => new E49[] { E49.None, E49.Read, E49.Write, E49.Execute, E49.Delete, E49.Admin });
        RuntimeEnumRegistration<E50>.Register(static () => new E50[] { E50.None, E50.Read, E50.Write, E50.Execute, E50.Delete, E50.Admin });
        RuntimeEnumRegistration<E51>.Register(static () => new E51[] { E51.None, E51.Read, E51.Write, E51.Execute, E51.Delete, E51.Admin });
        RuntimeEnumRegistration<E52>.Register(static () => new E52[] { E52.None, E52.Read, E52.Write, E52.Execute, E52.Delete, E52.Admin });
        RuntimeEnumRegistration<E53>.Register(static () => new E53[] { E53.None, E53.Read, E53.Write, E53.Execute, E53.Delete, E53.Admin });
        RuntimeEnumRegistration<E54>.Register(static () => new E54[] { E54.None, E54.Read, E54.Write, E54.Execute, E54.Delete, E54.Admin });
        RuntimeEnumRegistration<E55>.Register(static () => new E55[] { E55.None, E55.Read, E55.Write, E55.Execute, E55.Delete, E55.Admin });
        RuntimeEnumRegistration<E56>.Register(static () => new E56[] { E56.None, E56.Read, E56.Write, E56.Execute, E56.Delete, E56.Admin });
        RuntimeEnumRegistration<E57>.Register(static () => new E57[] { E57.None, E57.Read, E57.Write, E57.Execute, E57.Delete, E57.Admin });
        RuntimeEnumRegistration<E58>.Register(static () => new E58[] { E58.None, E58.Read, E58.Write, E58.Execute, E58.Delete, E58.Admin });
        RuntimeEnumRegistration<E59>.Register(static () => new E59[] { E59.None, E59.Read, E59.Write, E59.Execute, E59.Delete, E59.Admin });
        RuntimeEnumRegistration<E60>.Register(static () => new E60[] { E60.None, E60.Read, E60.Write, E60.Execute, E60.Delete, E60.Admin });
        RuntimeEnumRegistration<E61>.Register(static () => new E61[] { E61.None, E61.Read, E61.Write, E61.Execute, E61.Delete, E61.Admin });
        RuntimeEnumRegistration<E62>.Register(static () => new E62[] { E62.None, E62.Read, E62.Write, E62.Execute, E62.Delete, E62.Admin });
        RuntimeEnumRegistration<E63>.Register(static () => new E63[] { E63.None, E63.Read, E63.Write, E63.Execute, E63.Delete, E63.Admin });
    }
}
