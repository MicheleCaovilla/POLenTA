using System.Windows.Media;

namespace POLenTA
{
    public enum ETextLengthCalculatorType
    {
        NumChars,
        FontBased
    }
    public interface ITextLengthCalculator
    {
        public bool TryGetLength(string text, out int length);
        string? CurrentCulture { get; set; }
    }

    class NumCharLengthCalculator : ITextLengthCalculator
    {
        string? ITextLengthCalculator.CurrentCulture { get => null; set { } }

        public bool TryGetLength(string text, out int length)
        {
            length = text.Length;
            return true;
        }
    }
    class FontBasedLengthCalculator : ITextLengthCalculator
    {
        private struct FontData
        {
            public GlyphTypeface GlyphTF;
            public float ScalingFactor = 1.0f;

            public FontData(ref GlyphTypeface glyphTF, float scalingFactor = 1.0f)
            {
                GlyphTF = glyphTF;
                ScalingFactor = scalingFactor;
            }
        }

        private string? DefaultCulture;

        private string? _CurrentCulture;
        public string? CurrentCulture
        {
            get => _CurrentCulture;
            set
            {
                if (value != null)
                {
                    _CurrentCulture = CultureToFontDataMap.ContainsKey(value) ? value : DefaultCulture;
                }
            }
        }


        private Dictionary<string, FontData> CultureToFontDataMap = new();
        private List<FontData> FallbackFontDataList = new();

        public FontBasedLengthCalculator(string defaultCulture, string defaultFontPath)
        {
            CurrentCulture = null;
            if (!AddCultureFontData(defaultCulture, defaultFontPath))
            {
                return;
            }

            DefaultCulture = defaultCulture;
            CurrentCulture = defaultCulture;
        }

        public bool AddCultureFontData(string cultureCode, string fontPath, float scalingFactor = 1.0f)
        {
            if (string.IsNullOrEmpty(cultureCode) || string.IsNullOrEmpty(fontPath) || scalingFactor <= 0.0f)
            {
                return false;
            }

            GlyphTypeface glyphTF = new GlyphTypeface();

            if (LoadFontFromPath(fontPath, ref glyphTF))
            {
                if (!CultureToFontDataMap.ContainsKey(cultureCode))
                {
                    CultureToFontDataMap.Add(cultureCode, new FontData(ref glyphTF, scalingFactor));
                    return true;
                }
            }

            // TODO log
            return false;
        }

        public bool AddFallbackFontData(string fontPath, float scalingFactor = 1.0f)
        {
            if (string.IsNullOrEmpty(fontPath) || scalingFactor <= 0.0f)
            {
                return false;
            }

            GlyphTypeface glyphTF = new GlyphTypeface();

            if (LoadFontFromPath(fontPath, ref glyphTF))
            {
                FallbackFontDataList.Add(new FontData(ref glyphTF, scalingFactor));
                return true;
            }

            Console.WriteLine("Problem loading fallback font");

            // TODO log
            return false;
        }

        private bool LoadFontFromPath(string fontPath, ref GlyphTypeface glyphTypeface)
        {
            var fontFamilies = Fonts.GetFontFamilies(fontPath);

            // Fonts with multiple families aren't supported, only the first is used.
            if (fontFamilies.Count >= 1)
            {
                // Typefaces examples: normal, bold, oblique, etc. Generally, the first one should be the normal.
                var typefaces = fontFamilies.First().GetTypefaces();

                if (typefaces.First().TryGetGlyphTypeface(out GlyphTypeface gtf))
                {
                    glyphTypeface = gtf;
                    return true;
                }
            }

            Console.WriteLine(string.Format("Problem loading font from path \"{0}\"", fontPath));
            return false;
        }

        public bool TryGetLength(string text, out int length)
        {
            length = 0;

            bool bAllCharsFound = true;

            if (!string.IsNullOrEmpty(CurrentCulture) && CultureToFontDataMap.ContainsKey(CurrentCulture))
            {
                FontData fontData = CultureToFontDataMap[CurrentCulture];

                foreach (char c in text)
                {
                    int glyphLength;
                    if (GetGlyphLength(ref fontData, c, out glyphLength))
                    {
                        length += glyphLength;
                    }
                    else
                    {
                        bool bFound = false;

                        for (int i = 0; !bFound && i < FallbackFontDataList.Count; i++)
                        {
                            FontData fallbackFontData = FallbackFontDataList[i];
                            if (GetGlyphLength(ref fallbackFontData, c, out glyphLength))
                            {
                                length += glyphLength;
                                bFound = true;
                            }
                        }

                        if (!bFound)
                        {
                            Console.WriteLine(string.Format("Can't find char '{0}' in any font.", c));
                        }

                        bAllCharsFound &= bFound;
                    }
                }
            }

            return bAllCharsFound;


            // Internal function
            bool GetGlyphLength(ref FontData fontData, char c, out int glyphLength)
            {
                if (fontData.GlyphTF.CharacterToGlyphMap.TryGetValue(c, out ushort glyphIndex))
                {
                    glyphLength = (int)Math.Round(fontData.GlyphTF.AdvanceWidths[glyphIndex] * 1000d * fontData.ScalingFactor);
                    return true;
                }

                glyphLength = 0;
                return false;
            }
        }
    }
}