// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;

namespace System.Windows.Documents;

/// <summary>Reads and writes bounded RTF flow fragments.</summary>
internal static partial class RichRtfCodec
{
    /// <summary>Maps RTF character sets and header control words to Windows code pages.</summary>
    private static class RtfCodePages
    {
        /// <summary>The code page of the Macintosh header control word.</summary>
        private const int MacintoshCodePage = 10_000;

        /// <summary>The code page of the IBM PC header control word.</summary>
        private const int Ibm437CodePage = 437;

        /// <summary>The code page of the IBM PC multilingual header control word.</summary>
        private const int Ibm850CodePage = 850;

        /// <summary>The code page of Shift JIS.</summary>
        private const int ShiftJisCodePage = 932;

        /// <summary>The code page of Hangul.</summary>
        private const int HangulCodePage = 949;

        /// <summary>The code page of Johab.</summary>
        private const int JohabCodePage = 1_361;

        /// <summary>The code page of simplified Chinese.</summary>
        private const int Gb2312CodePage = 936;

        /// <summary>The code page of traditional Chinese.</summary>
        private const int Big5CodePage = 950;

        /// <summary>The code page of Greek.</summary>
        private const int GreekCodePage = 1_253;

        /// <summary>The code page of Turkish.</summary>
        private const int TurkishCodePage = 1_254;

        /// <summary>The code page of Vietnamese.</summary>
        private const int VietnameseCodePage = 1_258;

        /// <summary>The code page of Hebrew.</summary>
        private const int HebrewCodePage = 1_255;

        /// <summary>The code page of Arabic.</summary>
        private const int ArabicCodePage = 1_256;

        /// <summary>The code page of Baltic.</summary>
        private const int BalticCodePage = 1_257;

        /// <summary>The code page of Cyrillic.</summary>
        private const int CyrillicCodePage = 1_251;

        /// <summary>The code page of Thai.</summary>
        private const int ThaiCodePage = 874;

        /// <summary>The code page of Eastern European.</summary>
        private const int EasternEuropeanCodePage = 1_250;

        /// <summary>The charset for the Macintosh script.</summary>
        private const int MacCharset = 77;

        /// <summary>The charset for Shift JIS.</summary>
        private const int ShiftJisCharset = 128;

        /// <summary>The charset for Hangul.</summary>
        private const int HangulCharset = 129;

        /// <summary>The charset for Johab.</summary>
        private const int JohabCharset = 130;

        /// <summary>The charset for simplified Chinese.</summary>
        private const int Gb2312Charset = 134;

        /// <summary>The charset for traditional Chinese.</summary>
        private const int Big5Charset = 136;

        /// <summary>The charset for Greek.</summary>
        private const int GreekCharset = 161;

        /// <summary>The charset for Turkish.</summary>
        private const int TurkishCharset = 162;

        /// <summary>The charset for Vietnamese.</summary>
        private const int VietnameseCharset = 163;

        /// <summary>The charset for Hebrew.</summary>
        private const int HebrewCharset = 177;

        /// <summary>The charset for Arabic.</summary>
        private const int ArabicCharset = 178;

        /// <summary>The charset for Baltic.</summary>
        private const int BalticCharset = 186;

        /// <summary>The charset for Cyrillic.</summary>
        private const int CyrillicCharset = 204;

        /// <summary>The charset for Thai.</summary>
        private const int ThaiCharset = 222;

        /// <summary>The charset for Eastern European.</summary>
        private const int EasternEuropeanCharset = 238;

        /// <summary>The charset for the IBM PC 437 set.</summary>
        private const int Pc437Charset = 254;

        /// <summary>Resolves the code page implied by a header control word.</summary>
        /// <param name="name">The control word.</param>
        /// <param name="codePage">Receives the code page.</param>
        /// <returns>Whether the control word selects a code page.</returns>
        internal static bool TryGetHeaderCodePage(string name, out int codePage)
        {
            codePage = name switch
            {
                "mac" => MacintoshCodePage,
                "pc" => Ibm437CodePage,
                "pca" => Ibm850CodePage,
                _ => 0,
            };
            return codePage != 0;
        }

        /// <summary>Resolves the code page of a font character set.</summary>
        /// <param name="charset">The <c>\fcharset</c> value.</param>
        /// <param name="codePage">Receives the code page.</param>
        /// <returns>Whether the character set selects a code page other than the document default.</returns>
        internal static bool TryGetCharsetCodePage(int charset, out int codePage)
        {
            codePage = charset switch
            {
                MacCharset => MacintoshCodePage,
                ShiftJisCharset => ShiftJisCodePage,
                HangulCharset => HangulCodePage,
                JohabCharset => JohabCodePage,
                Gb2312Charset => Gb2312CodePage,
                Big5Charset => Big5CodePage,
                GreekCharset => GreekCodePage,
                TurkishCharset => TurkishCodePage,
                VietnameseCharset => VietnameseCodePage,
                HebrewCharset => HebrewCodePage,
                ArabicCharset => ArabicCodePage,
                BalticCharset => BalticCodePage,
                CyrillicCharset => CyrillicCodePage,
                ThaiCharset => ThaiCodePage,
                EasternEuropeanCharset => EasternEuropeanCodePage,
                Pc437Charset => Ibm437CodePage,
                _ => 0,
            };
            return codePage != 0;
        }

        /// <summary>Finds the encoding of a code page through the shared code page provider.</summary>
        /// <param name="codePage">The Windows code page.</param>
        /// <returns>The encoding, or null when the code page is unknown.</returns>
        internal static Encoding? GetEncoding(int codePage)
        {
            if (codePage == Encoding.UTF8.CodePage)
            {
                return Encoding.UTF8;
            }

            try
            {
                return CodePagesEncodingProvider.Instance.GetEncoding(codePage);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }
}
