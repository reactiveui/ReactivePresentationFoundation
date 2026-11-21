// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/Fonts/GlobalSerif.CompositeFont.
namespace System.Windows.Media;

/// <summary>The Global Serif composite font definition in the line format of the system composite font loader.</summary>
internal static partial class SystemCompositeFontData
{
    /// <summary>The Global Serif composite font definition: name, baseline, line spacing, typefaces, then the family maps.</summary>
    internal const string GlobalSerif = """
N Global Serif
B 0.9
L 1.2
T Normal|Normal|Normal|-0.1|0.05|0.3|0.05|0.5|0.3
T Bold|Normal|Normal|-0.1|0.05|0.3|0.05|0.5|0.3
M zh-Hans|1.0
G Microsoft Uighur, Times New Roman
U 0590-06FF, 0750-077F, FB1D-FDCF, FDF0-FDFF, FE70-FEFE
M |1.0
G Times New Roman
U 0000-052F, 0590-06FF, 0750-077F, 1D00-1FFF, FB00-FB0F, FB1D-FDCF, FDF0-FDFF, FE20-FE2F, FE70-FEFE
M |1.0
G Sylfaen
U 0530-058F, 10D0-10FF, FB10-FB1C
M |1.0
G Estrangelo Edessa
U 0700-074F
M |1.0
G MV Boli
U 0780-07BF
M |1.0
G Mangal
U 0900-097F
M |1.0
G Vrinda
U 0980-09FF
M |1.0
G Raavi
U 0A00-0A7F
M |1.0
G Shruti
U 0A80-0AFF
M |1.0
G Kalinga
U 0B00-0B7F
M |1.0
G Latha
U 0B80-0BFF
M |1.0
G Gautami
U 0C00-0C7F
M |1.0
G Tunga
U 0C80-0CFF
M |1.0
G Kartika
U 0D00-0D7F
M |1.0
G Iskoola Pota
U 0D80-0DFF
M |1.4
G Angsana New
U 0E00-0E7F
M |1.0
G DokChampa
U 0E80-0EFF
M |1.0
G Microsoft Himalaya
U 0F00-0FFF
M |1.0
G Batang
U 1100-11FF, 3130-318F, 3200-321F, 3260-327F, AC00-D7AF
M |1.0
G Nyala
U 1200-137F
M |1.0
G Plantagenet Cherokee
U 13A0-13FF
M |1.0
G Euphemia
U 1400-167F
M |1.0
G DaunPenh
U 1780-17FF, 19E0-19FF
M |1.0
G Mongolian Baiti
U 1800-18AF
M |1.0
G Mongolian Baiti
U 202F
M zh-Hans|1.0
G SimSun, MS Mincho, Times New Roman
U 2000-202E, 2030-20CF, 2100-23FF, 2460-27BF, 2980-29FF
M zh-HK|1.0
G MingLiU_HKSCS, MingLiU, MS Mincho, Times New Roman
U 2000-202E, 2030-20CF, 2100-23FF, 2460-27BF, 2980-29FF
M zh-Hant|1.0
G MingLiU, MS Mincho, Times New Roman
U 2000-202E, 2030-20CF, 2100-23FF, 2460-27BF, 2980-29FF
M ja|1.0
G MS Mincho, Times New Roman
U 2000-202E, 2030-20CF, 2100-23FF, 2460-27BF, 2980-29FF
M ko|1.0
G Batang, MS Mincho, Times New Roman
U 2000-202E, 2030-20CF, 2100-23FF, 2460-27BF, 2980-29FF
M |1.0
G Times New Roman, MS Mincho
U 2000-202E, 2030-20CF, 2100-23FF, 2460-27BF, 2980-29FF
M zh-Hans|1.0
G SimSun, MingLiu
U 2E80-2EFF
M |1.0
G MingLiU, SimSun
U 2E80-2EFF
M |1.0
G Meiryo
U 2F00-2FDF
M |1.0
G SimSun
U 2FF0-2FFF
M zh-Hans|1.0
G SimSun, MS Mincho
U 3000-30FF, 31F0-31FF
M zh-HK|1.0
G MingLiU_HKSCS, MingLiU, MS Mincho
U 3000-30FF, 31F0-31FF
M zh-Hant|1.0
G MingLiU, MS Mincho
U 3000-30FF, 31F0-31FF
M ko|1.0
G Batang, MS Mincho, MingLiu
U 3000-30FF, 31F0-31FF
M |1.0
G MS Mincho, MingLiu
U 3000-30FF, 31F0-31FF
M zh-Hans|1.0
G SimSun
U 3100-312F, 31A0-31BF
M |1.0
G MingLiu
U 3100-312F, 31A0-31BF
M |1.0
G MingLiU
U 3190-319F
M |1.0
G MingLiU
U 31C0-31EF
M zh-Hans|1.0
G SimSun, MS Mincho
U 3220-324F
M |1.0
G MS Mincho
U 3220-324F
M |1.0
G MS Mincho
U 3251-325F, 32B1-32CB, 32D0-3376, 337B-337F, 33E0-33FF
M zh-Hans|1.0
G SimSun, MS Mincho
U 3280-32B0
M zh-Hant|1.0
G MingLiU, MS Mincho
U 3280-32B0
M |1.0
G MS Mincho
U 3280-32B0
M zh-Hans|1.0
G SimSun, MS Mincho
U 3380-33DF
M zh-Hant|1.0
G MingLiU, MS Mincho
U 3380-33DF
M ko|1.0
G Batang, MS Mincho
U 3380-33DF
M |1.0
G MS Mincho
U 3380-33DF
M zh-Hans|1.0
G SimSun, MingLiu, SimSun-18030
U 3400-4DBF, 4E00-9FBB
M zh-HK|1.0
G MingLiU_HKSCS, MingLiU, SimSun-18030
U 3400-4DBF, 4E00-9FBB
M ja|1.0
G MS Mincho, MingLiu
U 3400-4DBF, 4E00-9FBB
M ko|1.0
G Batang, MingLiu
U 3400-4DBF, 4E00-9FBB
M |1.0
G MingLiu, SimSun-18030
U 3400-4DBF, 4E00-9FBB
M |1.0
G Microsoft Yi Baiti, SimSun-18030
U A000-A4CF
M zh-Hans|1.0
G SimSun, MingLiU, MS Mincho
U F900-FAFF
M zh-HK|1.0
G MingLiU_HKSCS, MingLiU, MS Mincho
U F900-FAFF
M ja|1.0
G MS Mincho, MingLiu
U F900-FAFF
M ko|1.0
G Batang, MS Mincho
U F900-FAFF
M |1.0
G MingLiU, MS Mincho
U F900-FAFF
M zh-Hans|1.0
G Microsoft YaHei
U FE10-FE1F
M ko|1.0
G Malgun Gothic, Microsoft JhengHei
U FE10-FE1F
M |1.0
G Microsoft JhengHei
U FE10-FE1F
M zh-Hans|1.0
G SimSun
U FE30-FE6F
M |1.0
G MingLiu
U FE30-FE6F
M zh-Hans|1.0
G SimSun, MS Mincho
U FF00-FF60
M zh-HK|1.0
G MingLiU_HKSCS, MingLiU, MS Mincho
U FF00-FF60
M zh-Hant|1.0
G MingLiU, MS Mincho
U FF00-FF60
M ko|1.0
G Batang, MS Mincho
U FF00-FF60
M |1.0
G MS Mincho
U FF00-FF60
M zh-Hans|1.0
G MingLiU
U FF61-FF9F
M zh-Hans|1.0
G MingLiU
U FF61-FF9F
M |1.0
G MS Mincho
U FF61-FF9F
M zh-Hans|1.0
G SimSun, MingLiU, MS Mincho
U FFE0-FFEE
M zh-HK|1.0
G MingLiU_HKSCS, MingLiU, SimSun, MS Mincho
U FFE0-FFEE
M zh-Hant|1.0
G MingLiU, SimSun, MS Mincho
U FFE0-FFEE
M ko|1.0
G Batang, MS Mincho
U FFE0-FFEE
M |1.0
G MS Mincho
U FFE0-FFEE
M |1.0
G Times New Roman
U FFF0-FFFD
M zh-Hans|1.0
G SimSun-ExtB
U 20000-2A6DF
M zh-HK|1.0
G MingLiU_HKSCS-ExtB, MingLiU-ExtB
U 20000-2A6DF
M ja|1.0
G MS Mincho, MingLiU-ExtB
U 20000-2A6DF
M |1.0
G MingLiU-ExtB
U 20000-2A6DF
M zh-Hans|1.0
G SimSun-ExtB
U 2F800-2FA1F
M zh-HK|1.0
G MingLiU_HKSCS-ExtB, MingLiU-ExtB
U 2F800-2FA1F
M zh-Hant|1.0
G MingLiU-ExtB
U 2F800-2FA1F
M |1.0
G Meiryo, MingLiU-ExtB
U 2F800-2FA1F
""";
}
