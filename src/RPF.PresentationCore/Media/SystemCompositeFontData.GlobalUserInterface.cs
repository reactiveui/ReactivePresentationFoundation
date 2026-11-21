// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/Fonts/GlobalUserInterface.CompositeFont.
namespace System.Windows.Media;

/// <summary>The Global User Interface composite font definition in the line format of the system composite font loader.</summary>
internal static partial class SystemCompositeFontData
{
    /// <summary>The Global User Interface composite font definition: name, baseline, line spacing, typefaces, then the family maps.</summary>
    internal const string GlobalUserInterface = """
N Global User Interface
B 0.9
L 1.2
T Normal|Normal|Normal|-0.1|0.05|0.3|0.05|0.5|0.3
T Bold|Normal|Normal|-0.1|0.05|0.3|0.05|0.5|0.3
M |1.0
G Segoe UI, Segoe UI Symbol, Ebrima
U 0000-052F, 0590-05FF, 1AB0-1AFF, 1C80-1C8F, 1D00-1FFF, 2C60-2C7F, 2DE0-2DFF, A640-A69F, A720-A7FF, AB30-AB6F
U FB00-FB0F, FB1D-FBFF, FE20-FE2E
M |1.0
G Segoe UI
U 0530-058F, FB10-FB1C
M |1.0
G Segoe UI, Simplified Arabic
U 0600-06FF, 0750-077F, 08A0-08FF, FB50-FDCF, FDF0-FDFF, FE70-FEFE
M |1.0
G Segoe UI Historic
U 0700-074F, 0860-086F
M |1.0
G MV Boli
U 0780-07BF
M |1.0
G Ebrima
U 07C0-07FF
M |1.0
G Nirmala UI
U 0900-0DFF, A8E0-A8FF
M |1.0
G Leelawadee UI
U 0E00-0EFF
M |1.0
G Microsoft Himalaya
U 0F00-0FFF
M |1.0
G Myanmar Text
U 1000-109F, A9E0-A9FF, AA60-AA7F
M |1.0
G Segoe UI, Calibri
U 10A0-10FF, 1C90-1CFB, 2D00-2D2F, FB10-FB1C
M |1.0
G Malgun Gothic, Gulim
U 1100-11FF, 3130-318F, 3200-321F, 3260-327F, A960-A97F, AC00-D7FF, D7B0-D7FF
M |1.0
G Ebrima
U 1200-139F, 2D80-2DDF, AB00-AB2F
M |1.0
G Gadugi
U 13A0-167F, 18B0-18FF, AB70-ABBF
M |1.0
G Segoe UI Historic, Segoe UI Symbol
U 1680-16FF
M |1.0
G Leelawadee UI, Khmer UI, DaunPenh
U 1780-17FF, 19E0-19FF
M |1.0
G Mongolian Baiti
U 1800-18AF, 11660-1167F
M |1.0
G Microsoft Tai Le
U 1950-197F
M |1.0
G Microsoft New Tai Lue
U 1980-19DF
M |1.0
G Leelawadee UI
U 1A00-1A1F
M |1.0
G Nirmala UI
U 1C50-1C7F
M |1.0
G Nirmala UI
U 1CD0-1CFF
M |1.0
G Mongolian Baiti
U 202F
M zh-Hans|1.0
G Microsoft YaHei UI, Microsoft YaHei, Yu Gothic UI, Meiryo UI, Meiryo, Segoe UI, Segoe UI Symbol, SimSun
G MS Gothic, MingLiU, Tahoma
U 2000-202E, 2030-20CF, 2150-22FF, 2460-25FF, 1F780-1F7FF
M zh-Hant|1.0
G Microsoft JhengHei UI, Microsoft JhengHei, Yu Gothic UI, Meiryo UI, Meiryo, Segoe UI, Segoe UI Symbol
G Microsoft YaHei UI, Microsoft YaHei, MingLiU, MS Gothic, Tahoma
U 2000-202E, 2030-20CF, 2150-22FF, 2460-25FF, 1F780-1F7FF
M ja|1.0
G Yu Gothic UI, Meiryo UI, Meiryo, Segoe UI, Segoe UI Symbol, Microsoft JhengHei UI, Microsoft JhengHei
G Microsoft YaHei UI, Microsoft YaHei, Malgun Gothic, MS Gothic, MingLiU, Tahoma
U 2000-202E, 2030-20CF, 2150-22FF, 2460-25FF, 1F780-1F7FF
M ko|1.0
G Malgun Gothic, Segoe UI, Segoe UI Symbol, Yu Gothic UI, Meiryo UI, Meiryo, Microsoft JhengHei UI
G Microsoft JhengHei, Microsoft YaHei UI, Microsoft YaHei, Gulim, MS Gothic, MingLiU, Tahoma
U 2000-202E, 2030-20CF, 2150-22FF, 2460-25FF, 1F780-1F7FF
M |1.0
G Segoe UI, Segoe UI Symbol, Yu Gothic UI, Meiryo UI, Meiryo, Microsoft JhengHei UI, Microsoft JhengHei
G Microsoft YaHei UI, Microsoft YaHei, Malgun Gothic, Tahoma, MS Gothic, MingLiU, MingLiU
U 2000-202E, 2030-20CF, 2150-22FF, 2460-25FF, 1F780-1F7FF
M |1.0
G Segoe UI Symbol
U 20D0-20FF
M zh-Hans|1.0
G Segoe UI Emoji, Microsoft YaHei UI, Microsoft YaHei, Yu Gothic UI, Meiryo UI, Meiryo, Segoe UI
G Segoe UI Symbol, SimSun, MS Gothic, MingLiU
U 2100-214F, 2300-23FF, 2600-27BF
M zh-Hant|1.0
G Segoe UI Emoji, Microsoft JhengHei UI, Microsoft JhengHei, Yu Gothic UI, Meiryo UI, Meiryo, Segoe UI
G Segoe UI Symbol, Microsoft YaHei UI, Microsoft YaHei, MingLiU, MS Gothic
U 2100-214F, 2300-23FF, 2600-27BF
M ja|1.0
G Segoe UI Emoji, Yu Gothic UI, Meiryo UI, Meiryo, Segoe UI, Segoe UI Symbol, Microsoft JhengHei UI
G Microsoft JhengHei, Microsoft YaHei UI, Microsoft YaHei, Malgun Gothic, MS Gothic, MingLiU
U 2100-214F, 2300-23FF, 2600-27BF
M ko|1.0
G Segoe UI Emoji, Malgun Gothic, Segoe UI, Segoe UI Symbol, Yu Gothic UI, Meiryo UI, Meiryo
G Microsoft JhengHei UI, Microsoft JhengHei, Microsoft YaHei UI, Microsoft YaHei, Gulim, MS Gothic, MingLiU
U 2100-214F, 2300-23FF, 2600-27BF
M |1.0
G Segoe UI Emoji, Segoe UI, Segoe UI Symbol, Yu Gothic UI, Meiryo UI, Meiryo, Microsoft JhengHei UI
G Microsoft JhengHei, Microsoft YaHei UI, Microsoft YaHei, Malgun Gothic, MS Gothic, MingLiU, MingLiU
U 2100-214F, 2300-23FF, 2600-27BF
M |1.0
G Segoe UI Symbol
U 2400-245F
M |1.0
G Segoe UI Symbol, Cambria Math, MS Gothic
U 27C0-2BFF, 1F800-1F8FF
M |1.0
G Segoe UI Historic, Segoe UI Symbol
U 2C00-2C5F
M |1.0
G Segoe UI Historic, Segoe UI Symbol
U 2C80-2CFF
M |1.0
G Ebrima
U 2D30-2D7F
M |1.0
G Segoe UI, Segoe UI Symbol, Tahoma
U 2E00-2E7F
M zh-Hans|1.0
G Microsoft YaHei UI, Microsoft YaHei, SimSun, Yu Gothic UI, Meiryo UI, Meiryo, MingLiu
U 2E80-2EFF
M zh-Hant|1.0
G Microsoft JhengHei UI, Microsoft YaHei UI, Microsoft YaHei, MingLiU, Yu Gothic UI, Meiryo UI, Meiryo, SimSun
U 2E80-2EFF
M ja|1.0
G Yu Gothic UI, Meiryo UI, Meiryo, Microsoft YaHei UI, Microsoft YaHei, MingLiU, SimSun
U 2E80-2EFF
M ko|1.0
G Yu Gothic UI, Meiryo UI, Meiryo, Microsoft YaHei UI, Microsoft YaHei, MingLiU, SimSun
U 2E80-2EFF
M |1.0
G Yu Gothic UI, Meiryo UI, Meiryo, Microsoft YaHei UI, Microsoft YaHei, MingLiU, SimSun
U 2E80-2EFF
M |1.0
G Yu Gothic UI, Meiryo UI, Meiryo
U 2F00-2FDF
M |1.0
G Microsoft YaHei UI, SimSun
U 2FF0-2FFF
M zh-Hans|1.0
G Microsoft YaHei UI, Microsoft YaHei, SimSun, MS Gothic
U 3000-30FF, 31F0-31FF
M zh-Hant|1.0
G Microsoft JhengHei UI, Microsoft JhengHei, MingLiu, MS Gothic
U 3000-30FF, 31F0-31FF
M ko|1.0
G Malgun Gothic, Yu Gothic UI, Meiryo UI, Meiryo, Microsoft YaHei UI, Microsoft YaHei, Gulim, MS Gothic, MingLiu
U 3000-30FF, 31F0-31FF
M ja|1.0
G Yu Gothic UI, Meiryo UI, Meiryo, Microsoft YaHei UI, Microsoft YaHei, MS Gothic, MingLiu
U 3000-30FF, 31F0-31FF
M |1.0
G Yu Gothic UI, Meiryo UI, Meiryo, Microsoft YaHei UI, Microsoft YaHei, MS Gothic, MingLiu
U 3000-30FF, 31F0-31FF
M zh-Hans|1.0
G Microsoft YaHei UI, Microsoft YaHei, SimSun
U 3100-312F, 31A0-31BF
M zh-Hant|1.0
G Microsoft JhengHei UI, Microsoft JhengHei, MingLiU
U 3100-312F, 31A0-31BF
M ja|1.0
G Microsoft JhengHei UI, Microsoft JhengHei, MingLiu
U 3100-312F, 31A0-31BF
M ko|1.0
G Microsoft JhengHei UI, Microsoft JhengHei, MingLiU
U 3100-312F, 31A0-31BF
M |1.0
G Microsoft JhengHei UI, Microsoft JhengHei, MingLiu
U 3100-312F, 31A0-31BF
M zh-Hans|1.0
G Microsoft YaHei UI, Microsoft YaHei, MingLiU
U 3190-319F
M zh-Hant|1.0
G Microsoft JhengHei UI, Microsoft JhengHei, MingLiU
U 3190-319F
M ja|1.0
G Yu Gothic UI, Meiryo UI, Meiryo, Microsoft JhengHei UI, Microsoft JhengHei, MingLiU
U 3190-319F
M ko|1.0
G Yu Gothic UI, Meiryo UI, Meiryo, Microsoft JhengHei UI, Microsoft JhengHei, MingLiU
U 3190-319F
M |1.0
G Yu Gothic UI, Meiryo UI, Meiryo, Microsoft JhengHei UI, Microsoft JhengHei, MingLiU
U 3190-319F
M |1.0
G Microsoft JhengHei UI, MingLiU
U 31C0-31EF
M zh-Hans|1.0
G Microsoft YaHei UI, Microsoft YaHei, Yu Gothic UI, Meiryo UI, Meiryo, Segoe UI Symbol, SimSun, MS Gothic
U 3220-324F, 3251-325F, 3280-32CB, 32D0-3376, 337B-337F, 33E0-33FF
M zh-Hant|1.0
G Microsoft JhengHei UI, Microsoft JhengHei, Yu Gothic UI, Meiryo UI, Meiryo, Segoe UI Symbol, MingLiU
G MS Gothic
U 3220-324F, 3251-325F, 3280-32CB, 32D0-3376, 337B-337F, 33E0-33FF
M ja|1.0
G Yu Gothic UI, Meiryo UI, Meiryo, Segoe UI Symbol, MS Gothic
U 3220-324F, 3251-325F, 3280-32CB, 32D0-3376, 337B-337F, 33E0-33FF
M ko|1.0
G Segoe UI Symbol, Yu Gothic UI, Meiryo UI, Meiryo, MS Gothic
U 3220-324F, 3251-325F, 3280-32CB, 32D0-3376, 337B-337F, 33E0-33FF
M |1.0
G Segoe UI Symbol, Yu Gothic UI, Meiryo UI, Meiryo, MS Gothic
U 3220-324F, 3251-325F, 3280-32CB, 32D0-3376, 337B-337F, 33E0-33FF
M |1.0
G Yu Gothic UI, Meiryo UI
U 3250, 32CC-32CF, 3377-337A
M zh-Hans|1.0
G Microsoft YaHei UI, Microsoft YaHei, Microsoft JhengHei UI, Microsoft JhengHei, Yu Gothic UI, Meiryo UI
G Meiryo, Malgun Gothic, Segoe UI Symbol, SimSun, MS Gothic
U 3380-33DF
M zh-Hant|1.0
G Microsoft JhengHei UI, Microsoft JhengHei, Yu Gothic UI, Meiryo UI, Meiryo, Malgun Gothic, Segoe UI Symbol
G PMingLiU, MS Gothic
U 3380-33DF
M ko|1.0
G Malgun Gothic, Yu Gothic UI, Meiryo UI, Meiryo, Segoe UI Symbol, Gulim, MS Gothic
U 3380-33DF
M ja|1.0
G Yu Gothic UI, Meiryo UI, Meiryo, Segoe UI Symbol, MS Gothic
U 3380-33DF
M |1.0
G Segoe UI Symbol, Yu Gothic UI, Meiryo UI, Meiryo, MS Gothic
U 3380-33DF
M zh-Hans|1.0
G Microsoft YaHei UI, Microsoft YaHei, SimSun, SimSun-18030, SimSun-ExtB, MingLiU
U 3400-4DBF, 4E00-9FFF
M zh-HK|1.0
G Microsoft JhengHei UI, Microsoft JhengHei, Microsoft YaHei UI, Microsoft YaHei, MingLiU_HKSCS, MingLiU
G SimSun-18030, SimSun-ExtB, SimSun
U 3400-4DBF, 4E00-9FFF
M zh-Hant|1.0
G Microsoft JhengHei UI, Microsoft JhengHei, Microsoft YaHei UI, Microsoft YaHei, MingLiU, SimSun-18030
G SimSun-ExtB, SimSun
U 3400-4DBF, 4E00-9FFF
M ja|1.0
G Yu Gothic UI, Meiryo UI, Meiryo, MS Gothic, Microsoft JhengHei UI, Microsoft JhengHei, Microsoft YaHei UI
G Microsoft YaHei, MingLiU
U 3400-4DBF, 4E00-9FFF
M ko|1.0
G Malgun Gothic, Gulim, Microsoft JhengHei UI, Microsoft JhengHei, Microsoft YaHei UI, Microsoft YaHei
G MS Gothic, MingLiU, Simsun
U 3400-4DBF, 4E00-9FFF
M |1.0
G Yu Gothic UI, Meiryo UI, Meiryo, Microsoft JhengHei UI, Microsoft JhengHei, Microsoft YaHei UI
G Microsoft YaHei, MS Gothic, MingLiU, Simsun
U 3400-4DBF, 4E00-9FFF
M |1.0
G Segoe UI Symbol
U 4DC0-4DFF
M |1.0
G Microsoft Yi Baiti
U A000-A4CF
M |1.0
G Segoe UI
U A4D0-A4FF
M |1.0
G Ebrima
U A500-A63F
M |1.0
G Segoe UI
U A700-A71F
M |1.0
G Nirmala UI
U A830-A83F
M |1.0
G Microsoft PhagsPa
U A840-A87F
M |1.0
G Javanese Text
U A980-A9DF
M zh-CN|1.0
G Microsoft YaHei UI, Microsoft YaHei, SimSun
U E76C, E78D-E796, E7C7-E7C8, E7E7-E7F3, E815-E864
M zh-Hans|1.0
G Microsoft YaHei UI, Microsoft YaHei, SimSun
U E76C, E78D-E796, E7C7-E7C8, E7E7-E7F3, E815-E864
M zh-HK|1.0
G MingLiU_HKSCS
U E000-EEB7, F303-F34B, F3A0-F5F1, F634-F848
M zh-Hans|1.0
G Microsoft YaHei UI, Microsoft YaHei, Microsoft JhengHei UI, Microsoft JhengHei, Yu Gothic UI, Meiryo UI
G Meiryo, SimSun, PMingLiU, MS Gothic
U F900-FAFF
M zh-Hant|1.0
G Microsoft JhengHei UI, Microsoft JhengHei, Yu Gothic UI, Meiryo UI, Meiryo, PMingLiU, MS Mincho
U F900-FAFF
M ko|1.0
G Malgun Gothic, Gulim, Yu Gothic UI, Meiryo UI, Meiryo, Microsoft JhengHei UI, Microsoft JhengHei, MS Gothic
G PMingLiU, SimSun
U F900-FAFF
M ja|1.0
G Yu Gothic UI, Meiryo UI, Meiryo, Microsoft JhengHei UI, Microsoft JhengHei, MS Gothic, PMingLiU, SimSun, Gulim
U F900-FAFF
M |1.0
G Yu Gothic UI, Meiryo UI, Meiryo, Microsoft JhengHei UI, Microsoft JhengHei, MS Gothic, PMingLiU, SimSun, Gulim
U F900-FAFF
M zh-Hans|1.0
G Microsoft YaHei UI, Microsoft YaHei
U FE10-FE1F
M zh-Hant|1.0
G Microsoft JhengHei UI, Microsoft JhengHei
U FE10-FE1F
M ko|1.0
G Malgun Gothic, Microsoft JhengHei UI, Microsoft JhengHei
U FE10-FE1F
M ja|1.0
G Microsoft JhengHei UI, Microsoft JhengHei
U FE10-FE1F
M |1.0
G Microsoft JhengHei UI, Microsoft JhengHei
U FE10-FE1F
M zh-Hans|1.0
G Microsoft YaHei UI, Microsoft YaHei, SimSun
U FE30-FE6F
M zh-Hant|1.0
G Microsoft JhengHei UI, Microsoft JhengHei, MingLiU
U FE30-FE6F
M ja|1.0
G Yu Gothic UI, Meiryo UI, Meiryo, Microsoft JhengHei UI, Microsoft JhengHei, MingLiu
U FE30-FE6F
M ko|1.0
G Malgun Gothic, Microsoft JhengHei UI, Microsoft JhengHei, MingLiu
U FE30-FE6F
M |1.0
G Microsoft JhengHei UI, Microsoft JhengHei, MingLiu
U FE30-FE6F
M |1.0
G Segoe UI
U FEFF
M zh-Hans|1.0
G Microsoft YaHei UI, Microsoft YaHei, MS Gothic
U FF00-FF60
M zh-Hant|1.0
G Microsoft JhengHei UI, Microsoft JhengHei, MS Gothic
U FF00-FF60
M ko|1.0
G Malgun Gothic, Yu Gothic UI, Meiryo UI, Meiryo, Gulim, MS Gothic
U FF00-FF60
M ja|1.0
G Yu Gothic UI, Meiryo UI, Meiryo, MS Gothic
U FF00-FF60
M |1.0
G Yu Gothic UI, Meiryo UI, Meiryo, MS Gothic
U FF00-FF60
M zh-Hans|1.0
G Microsoft YaHei UI, Microsoft YaHei, MingLiU
U FF61-FF9F
M zh-Hant|1.0
G Microsoft JhengHei UI, Microsoft JhengHei, MingLiU
U FF61-FF9F
M ja|1.0
G Yu Gothic UI, Meiryo UI, Meiryo, MS Gothic
U FF61-FF9F
M ko|1.0
G Yu Gothic UI, Meiryo UI, Meiryo, MS Gothic
U FF61-FF9F
M |1.0
G Yu Gothic UI, Meiryo UI, Meiryo, MS Gothic
U FF61-FF9F
M zh-Hans|1.0
G Microsoft YaHei UI, Microsoft YaHei, Microsoft JhengHei UI, Microsoft JhengHei
U FFA0-FFDF
M zh-Hant|1.0
G Microsoft JhengHei UI, Microsoft JhengHei
U FFA0-FFDF
M ja|1.0
G Microsoft JhengHei UI, Microsoft JhengHei
U FFA0-FFDF
M ko|1.0
G Malgun Gothic, Microsoft JhengHei UI, Microsoft JhengHei
U FFA0-FFDF
M |1.0
G Microsoft JhengHei UI, Microsoft JhengHei
U FFA0-FFDF
M zh-Hans|1.0
G Microsoft YaHei UI, Microsoft YaHei, MS Gothic, Gulim
U FFE0-FFEF
M zh-Hant|1.0
G Microsoft JhengHei UI, Microsoft JhengHei, MS Gothic, Gulim
U FFE0-FFEF
M ja|1.0
G Yu Gothic UI, Meiryo UI, Meiryo, MS Gothic, Gulim
U FFE0-FFEF
M ko|1.0
G Malgun Gothic, Yu Gothic UI, Meiryo UI, Meiryo, Microsoft JhengHei UI, Microsoft JhengHei, Gulim, MS Gothic
U FFE0-FFEF
M |1.0
G Yu Gothic UI, Meiryo UI, Meiryo, MS Gothic, Gulim
U FFE0-FFEF
M |1.0
G Segoe UI
U FFF0-FFFD
M |1.0
G Segoe UI Historic
U 10280-102DF
M |1.0
G Segoe UI Historic, Segoe UI Symbol
U 10300-1034F
M |1.0
G Segoe UI Historic
U 10380-103DF
M |1.0
G Segoe UI Symbol
U 10400-1044F
M |1.0
G Segoe UI Historic
U 10450-1047F
M |1.0
G Ebrima
U 10480-104AF
M |1.0
G Gadugi
U 104B0-104FF
M |1.0
G Segoe UI Historic
U 10800-1083F, 10840-1085F
M |1.0
G Segoe UI Historic
U 10900-1093F
M |1.0
G Segoe UI Historic, Segoe UI Symbol
U 109A0-109FF
M |1.0
G Segoe UI Historic
U 10A00-10A7F
M |1.0
G Segoe UI Historic
U 10B40-10B7F
M |1.0
G Segoe UI Historic, Segoe UI Symbol
U 10C00-10C4F
M |1.0
G Segoe UI Historic
U 11000-1107F
M |1.0
G Nirmala UI
U 110D0-110FF
M |1.0
G Nirmala UI
U 111E0-111FF
M |1.0
G Segoe UI Historic
U 12000-1247F
M |1.0
G Segoe UI Historic
U 13000-1342F
M |1.0
G Yu Gothic UI, Meiryo UI
U 1B000-1B12F
M |1.0
G Segoe UI Symbol
U 1D100-1D1FF
M |1.0
G Segoe UI Symbol
U 1D300-1D35F
M |1.0
G Segoe UI Symbol, Cambria Math
U 1D400-1D7FF
M |1.0
G Segoe UI Emoji, Segoe UI Symbol
U 1F000-1F6FF, 1F900-1F9FF
M |1.0
G Segoe UI Symbol
U 1F700-1F77F
M zh-Hans|1.0
G SimSun-ExtB
U 20000-2A6DF
M zh-Hant|1.0
G MingLiU-ExtB
U 20000-2A6DF
M zh-HK|1.0
G MingLiU_HKSCS-ExtB, MingLiU-ExtB
U 20000-2A6DF
M ja|1.0
G Yu Gothic UI, Meiryo UI, Meiryo, MS Gothic, MingLiU-ExtB
U 20000-2A6DF
M ko|1.0
G MingLiU-ExtB
U 20000-2A6DF
M |1.0
G MingLiU-ExtB, Yu Gothic UI, Microsoft YaHei UI, Simsun-ExtB, MingLiU_HKSCS-ExtB
U 20000-2A6DF
M zh-HK|1.0
G MingLiU_HKSCS-ExtB, MingLiU-ExtB
U 2A700-2B81F
M zh-Hans|1.0
G MingLiU-ExtB
U 2A700-2B81F
M zh-Hant|1.0
G MingLiU-ExtB
U 2A700-2B81F
M ja|1.0
G MingLiU-ExtB
U 2A700-2B81F
M ko|1.0
G MingLiU-ExtB
U 2A700-2B81F
M |1.0
G MingLiU-ExtB, Yu Gothic UI, Microsoft YaHei UI, Simsun-ExtB, MingLiU_HKSCS-ExtB
U 2A700-2B81F
M |1.0
G SimSun-ExtB, Yu Gothic UI, Yu Gothic, Microsoft YaHei UI, Microsoft YaHei
U 2B820-2EBEF
M |1.0
G SimSun-ExtG
U 2EBF0-2EE5F
M zh-Hans|1.0
G SimSun-ExtB, MingLiU-ExtB, Yu Gothic UI, Meiryo UI, Meiryo
U 2F800-2FA1F
M zh-HK|1.0
G MingLiU_HKSCS-ExtB, MingLiU-ExtB, Yu Gothic UI, Meiryo UI, Meiryo
U 2F800-2FA1F
M zh-Hant|1.0
G MingLiU-ExtB, Yu Gothic UI, Meiryo UI, Meiryo
U 2F800-2FA1F
M ja|1.0
G Yu Gothic UI, Meiryo UI, Meiryo, MingLiU-ExtB
U 2F800-2FA1F
M ko|1.0
G Yu Gothic UI, Meiryo UI, Meiryo, MingLiU-ExtB
U 2F800-2FA1F
M |1.0
G Yu Gothic UI, Meiryo UI, Meiryo, MingLiU-ExtB, MingLiU_MSCS-ExtB
U 2F800-2FA1F
M |1.0
G SimSun-ExtG
U 30000-323AF
""";
}
