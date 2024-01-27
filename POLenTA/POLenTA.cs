using IniFile;
using Karambolo.PO;
using System.Globalization;
using System.IO;
using System.Text;

namespace POLenTA
{
    public struct PolentaEntry
    {
        public string CultureId { get; set; }
        public string LongestText { get; set; }
        public int MaxLength { get; set; }

        public PolentaEntry(ref ITextLengthCalculator lengthCalculator, string cultureId = "en", string text = "")
        {
            CultureId = cultureId;
            LongestText = text;

            int defaultCultureLength;
            lengthCalculator.TryGetLength(LongestText, out defaultCultureLength);
            MaxLength = defaultCultureLength;
        }
    }

    public struct PolentaFontData
    {
        public string FilePath { get; set; }
        public float ScalingFactor { get; set; } = 1.0f;

        public PolentaFontData(string path, float scalingFactor = 1.0f)
        {
            FilePath = path;
            ScalingFactor = scalingFactor;
        }
    }

    public struct PolentaSettings
    {
        public string LocalizationFolder { get; set; }
        public List<string> LocContextsList { get; set; }
        public string DefaultCulture { get; set; }
        public string OutputCulture { get; set; }
        public List<string> CompareCulturesList { get; set; }
        public ETextLengthCalculatorType TextLengthCalculatorType { get; set; }
        public PolentaFontData DefaultFontData { get; set; }
        public List<PolentaFontData> FallbackFontDataList { get; set; }
        public Dictionary<string, PolentaFontData> CultureToFontDataMap { get; set; }
    }

    internal class POLenTA
    {
        static public bool TryParseSettingsIni(string iniFilePath, out PolentaSettings polentaSettings)
        {
            bool bIsParseOk = true;

            polentaSettings = new PolentaSettings();
            polentaSettings.FallbackFontDataList = new List<PolentaFontData>();
            polentaSettings.CultureToFontDataMap = new Dictionary<string, PolentaFontData>();

            var ini = new Ini(iniFilePath);

            #region Project section

            Section ProjectSection = ini["Project"];

            polentaSettings.LocalizationFolder = ProjectSection["LocalizationFolder"].ToString();
            if (string.IsNullOrEmpty(polentaSettings.LocalizationFolder))
            {
                bIsParseOk = false;
            }

            string LocContextsListStr = ProjectSection["LocalizationContexts"].ToString();
            if (string.IsNullOrEmpty(LocContextsListStr))
            {
                bIsParseOk = false;
            }
            polentaSettings.LocContextsList = POLenTA.ExtractStringListFromIniString(LocContextsListStr, ',');
            if (polentaSettings.LocContextsList.Count == 0)
            {
                bIsParseOk = false;
            }

            #endregion Project section


            #region Cultures section

            Section CulturesSection = ini["Cultures"];

            polentaSettings.DefaultCulture = CulturesSection["DefaultCulture"].ToString();
            if (string.IsNullOrEmpty(polentaSettings.DefaultCulture))
            {
                bIsParseOk = false;
            }

            polentaSettings.OutputCulture = CulturesSection["OutputCulture"].ToString();
            if (string.IsNullOrEmpty(polentaSettings.OutputCulture))
            {
                bIsParseOk = false;
            }

            string CompareCulturesListStr = CulturesSection["CompareCultures"].ToString();
            if (string.IsNullOrEmpty(CompareCulturesListStr))
            {
                bIsParseOk = false;
            }
            polentaSettings.CompareCulturesList = POLenTA.ExtractStringListFromIniString(CompareCulturesListStr, ',');
            if (polentaSettings.CompareCulturesList.Count < 1)
            {
                bIsParseOk = false;
                Console.WriteLine("No culture selected for compare.");
            }
            if (polentaSettings.CompareCulturesList.Contains(polentaSettings.OutputCulture))
            {
                bIsParseOk = false;
                Console.WriteLine("Output culture shouldn't be in the list of the cultures selected for compare.");
            }

            #endregion Cultures section


            #region POLenTA section

            Section POLenTASection = ini["POLenTA"];
            polentaSettings.TextLengthCalculatorType = POLenTASection["TextLengthCalculatorType"].AsEnum<ETextLengthCalculatorType>();

            bool bIsFontBased = polentaSettings.TextLengthCalculatorType == ETextLengthCalculatorType.FontBased;
            if (bIsFontBased)
            {
                string fontDataString = POLenTASection["DefaultFont"];

                PolentaFontData defaultFontData;
                if (!TryGetPolentaFontDataFromString(fontDataString, out defaultFontData))
                {
                    bIsParseOk = false;
                    Console.WriteLine("Can't parse default font.");
                }

                polentaSettings.DefaultFontData = defaultFontData;
            }

            #endregion POLenTA section

            if (bIsFontBased)
            {
                #region Fallback Fonts section

                Section FallbackFontsSection = ini["FallbackFonts"];
                if (FallbackFontsSection != null)
                {
                    for (int i = 0; i < (FallbackFontsSection.Count() - 1); ++i)
                    {
                        string fontDataString = FallbackFontsSection[i].Value;

                        PolentaFontData polentaFontData;
                        if (!TryGetPolentaFontDataFromString(fontDataString, out polentaFontData))
                        {
                            bIsParseOk = false;
                            Console.WriteLine(string.Format("Can't parse fallback font at index '{0}'.", i));
                            continue;
                        }

                        polentaSettings.FallbackFontDataList.Add(polentaFontData);
                    }
                }

                #endregion Fallback Fonts section


                #region Culture Specific Fonts section

                Section CultureSpecificFontsSection = ini["CultureSpecificFonts"];
                if (CultureSpecificFontsSection != null)
                {
                    for (int i = 0; i < (CultureSpecificFontsSection.Count() - 1); ++i)
                    {
                        string cultureCode = CultureSpecificFontsSection[i].Name;
                        string fontDataString = CultureSpecificFontsSection[i].Value;

                        PolentaFontData polentaFontData;
                        if (!TryGetPolentaFontDataFromString(fontDataString, out polentaFontData))
                        {
                            bIsParseOk = false;
                            Console.WriteLine(string.Format("Can't parse specific font for culture '{0}'.", cultureCode));
                            continue;
                        }

                        polentaSettings.CultureToFontDataMap.Add(cultureCode, polentaFontData);
                    }
                }

                #endregion Culture Specific Fonts section
            }

            return bIsParseOk;
        }

        // Convert a list of strings to a single string with divider between elements.
        static public string StringListToIniString(ref List<string> list, char separator)
        {
            var builder = new StringBuilder();

            for (int i = 0; i < (list.Count - 1); i++)
            {
                builder.Append(list[i]).Append(separator);
            }
            builder.Append(list.Last());

            return builder.ToString();
        }

        static public List<string> ExtractStringListFromIniString(string IniString, char separator)
        {
            return new List<string>(IniString.Split(separator, StringSplitOptions.TrimEntries));
        }

        static public bool TryGetPolentaFontDataFromString(string fontDataString, out PolentaFontData fontData)
        {
            List<string> fontStringParams = POLenTA.ExtractStringListFromIniString(fontDataString, ',');

            int stringParamsNum = fontStringParams.Count();
            if (stringParamsNum >= 1)
            {
                string filePath = fontStringParams[0];
                float scalingFactor = (stringParamsNum == 1) ? 1.0f : float.Parse(fontStringParams[1], CultureInfo.InvariantCulture);

                // Parameters after the second aren't supported and will be ignored.

                fontData = new PolentaFontData(filePath, scalingFactor);
                return true;
            }

            fontData = new PolentaFontData("invalid");
            return false;
        }

        static public bool TryGetPOCatalog(ref POParser parser, string baseFolderPath, string locContext, string culture, out POCatalog poCatalog)
        {
            string poFilePath = string.Format(baseFolderPath + "\\{0}\\{1}\\{0}.po", locContext, culture);
            TextReader reader = File.OpenText(poFilePath);

            // TODO manage exceptions

            POParseResult parseResult = parser.Parse(reader);
            reader.Close();

            Console.WriteLine(string.Format("Parsed po file with path {0}", poFilePath));
            Console.WriteLine();

            if (parseResult.Success)
            {
                poCatalog = parseResult.Catalog;
                return true;
            }

            poCatalog = new POCatalog();
            return false;
        }
    }
}
