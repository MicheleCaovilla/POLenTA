using IniFile;
using Karambolo.PO;
using NLog;
using System.Globalization;
using System.IO;
using System.Text;

namespace POLenTA
{
    public struct PolentaEntry
    {
        private static readonly NLog.Logger Logger = NLog.LogManager.GetCurrentClassLogger();

        public string CultureId { get; set; }
        public string LongestText { get; set; }
        public int MaxLength { get; set; }

        public PolentaEntry(ref ITextLengthCalculator lengthCalculator, string TextId, string cultureId = "en", string text = "")
        {
            CultureId = cultureId;
            LongestText = text;

            int defaultCultureLength;
            if (!lengthCalculator.TryGetLength(LongestText, out defaultCultureLength))
            {
                Logger.Error("Font glyph(s) not found for character(s) in the {0} translation of '{1}'.",
                   CultureInfo.GetCultureInfo(cultureId).EnglishName, TextId);
            }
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
        public List<string> LocTargetsList { get; set; }
        public string DefaultCulture { get; set; }
        public string OutputCulture { get; set; }
        public List<string> CompareCulturesList { get; set; }
        public bool bDoExitCountdown { get; set; }
        public ETextLengthCalculatorType TextLengthCalculatorType { get; set; }
        public PolentaFontData DefaultFontData { get; set; }
        public List<PolentaFontData> FallbackFontDataList { get; set; }
        public Dictionary<string, PolentaFontData> CultureToFontDataMap { get; set; }
    }

    internal class POLenTA
    {
        private static readonly NLog.Logger Logger = NLog.LogManager.GetCurrentClassLogger();

        static public bool TryParseSettingsIni(string iniFilePath, out PolentaSettings polentaSettings)
        {
            Logger.Info("Start parsing Setting.ini.");

            bool bIsParseOk = true;

            polentaSettings = new PolentaSettings();
            polentaSettings.FallbackFontDataList = new List<PolentaFontData>();
            polentaSettings.CultureToFontDataMap = new Dictionary<string, PolentaFontData>();

            var ini = new Ini(iniFilePath);

            #region Project section

            Section ProjectSection = ini["Project"];
            if (ProjectSection == null)
            {
                Logger.Error("Missing 'Project' section.");
                bIsParseOk = false;
            }
            else
            {
                polentaSettings.LocalizationFolder = ProjectSection["LocalizationFolder"].ToString();
                if (string.IsNullOrEmpty(polentaSettings.LocalizationFolder))
                {
                    Logger.Error("Invalid 'LocalizationFolder' in section 'Project'.");
                    bIsParseOk = false;
                }

                string LocTargetsListStr = ProjectSection["LocalizationTargets"].ToString();
                if (string.IsNullOrEmpty(LocTargetsListStr))
                {
                    Logger.Error("Invalid 'LocalizationTargets' in section 'Project'.");
                    bIsParseOk = false;
                }

                polentaSettings.LocTargetsList = POLenTA.ExtractStringListFromIniString(LocTargetsListStr, ',');
                if (polentaSettings.LocTargetsList.Count == 0)
                {
                    Logger.Error("No localization target declared. Please check 'LocalizationTargets' in section 'Project'.");
                    bIsParseOk = false;
                }
            }
            #endregion Project section


            #region Cultures section

            Section CulturesSection = ini["Cultures"];
            if (CulturesSection == null)
            {
                Logger.Error("Missing 'Cultures' section.");
                bIsParseOk = false;
            }
            else
            {
                polentaSettings.DefaultCulture = CulturesSection["DefaultCulture"].ToString();
                if (string.IsNullOrEmpty(polentaSettings.DefaultCulture))
                {
                    Logger.Error("Invalid 'DefaultCulture' in section 'Cultures'.");
                    bIsParseOk = false;
                }

                polentaSettings.OutputCulture = CulturesSection["OutputCulture"].ToString();
                if (string.IsNullOrEmpty(polentaSettings.OutputCulture))
                {
                    Logger.Error("Invalid 'OutputCulture' in section 'Cultures'.");
                    bIsParseOk = false;
                }

                string CompareCulturesListStr = CulturesSection["CompareCultures"].ToString();
                if (string.IsNullOrEmpty(CompareCulturesListStr))
                {
                    Logger.Error("Invalid 'CompareCultures' in section 'Cultures'.");
                    bIsParseOk = false;
                }
                polentaSettings.CompareCulturesList = POLenTA.ExtractStringListFromIniString(CompareCulturesListStr, ',');
                if (polentaSettings.CompareCulturesList.Count == 0)
                {
                    Logger.Error("No culture selected for compare. Please check 'CompareCultures' in section 'Cultures'.");
                    bIsParseOk = false;
                }
                else
                {
                    if (polentaSettings.CompareCulturesList.Contains(polentaSettings.DefaultCulture))
                    {
                        Logger.Error("Default culture shouldn't be in the list of the cultures selected for compare. Please check 'CompareCultures' in section 'Cultures'.");
                        bIsParseOk = false;
                    }
                    if (polentaSettings.CompareCulturesList.Contains(polentaSettings.OutputCulture))
                    {
                        Logger.Error("Output culture shouldn't be in the list of the cultures selected for compare. Please check 'CompareCultures' in section 'Cultures'.");
                        bIsParseOk = false;
                    }
                }
            }

            #endregion Cultures section


            #region POLenTA section

            bool bIsFontBased = false;

            Section POLenTASection = ini["POLenTA"];
            if (POLenTASection == null)
            {
                Logger.Error("Missing 'POLenTA' section.");
                bIsParseOk = false;
            }
            else
            {
                polentaSettings.bDoExitCountdown = true;
                PropertyValue prop = POLenTASection["DoExitCountdown"];
                if (!prop.IsEmpty())
                {
                    polentaSettings.bDoExitCountdown = (bool)prop;
                }

                PropertyValue calculatorType = POLenTASection["TextLengthCalculatorType"];
                try
                {
                    polentaSettings.TextLengthCalculatorType = calculatorType.AsEnum<ETextLengthCalculatorType>();
                }
                catch
                {
                    Logger.Error("Invalid 'TextLengthCalculatorType' in section 'POLenTA'.");
                    bIsParseOk = false;
                }

                bIsFontBased = polentaSettings.TextLengthCalculatorType == ETextLengthCalculatorType.FontBased;
                if (bIsFontBased)
                {
                    string fontDataString = POLenTASection["DefaultFont"];

                    PolentaFontData defaultFontData;
                    if (!TryGetPolentaFontDataFromString(fontDataString, out defaultFontData))
                    {
                        Logger.Error("Invalid 'DefaultFont' in section 'POLenTA'.");
                        bIsParseOk = false;
                    }

                    polentaSettings.DefaultFontData = defaultFontData;
                }
            }

            #endregion POLenTA section


            if (bIsFontBased)
            {
                #region Fallback Fonts section

                Section FallbackFontsSection = ini["FallbackFonts"];
                if (FallbackFontsSection == null)
                {
                    Logger.Warn("Missing 'FallbackFonts' optional section.");
                }
                else
                {
                    int fallbackFontsNum = FallbackFontsSection.Count();
                    if (fallbackFontsNum == 0)
                    {
                        Logger.Warn("No font specified in 'FallbackFonts' optional section.");
                    }
                    else
                    {
                        for (int i = 0; i < fallbackFontsNum; ++i)
                        {
                            string fontDataString = FallbackFontsSection[i].Value;

                            PolentaFontData polentaFontData;
                            if (!TryGetPolentaFontDataFromString(fontDataString, out polentaFontData))
                            {
                                Logger.Error("Invalid fallback font number {0}' in section 'FallbackFonts'.", i + 1);
                                bIsParseOk = false;
                                continue;
                            }

                            polentaSettings.FallbackFontDataList.Add(polentaFontData);
                        }
                    }
                }

                #endregion Fallback Fonts section


                #region Culture Specific Fonts section

                Section CultureSpecificFontsSection = ini["CultureSpecificFonts"];
                if (CultureSpecificFontsSection == null)
                {
                    Logger.Warn("Missing 'CultureSpecificFonts' optional section.");
                }
                else
                {
                    int cultureSpecificFontsNum = CultureSpecificFontsSection.Count();
                    if (cultureSpecificFontsNum == 0)
                    {
                        Logger.Warn("No font specified in 'CultureSpecificFonts' optional section.");
                    }
                    else
                    {
                        for (int i = 0; i < cultureSpecificFontsNum; ++i)
                        {
                            string cultureCode = CultureSpecificFontsSection[i].Name;
                            string fontDataString = CultureSpecificFontsSection[i].Value;

                            PolentaFontData polentaFontData;
                            if (!TryGetPolentaFontDataFromString(fontDataString, out polentaFontData))
                            {
                                Logger.Error("Can't parse specific font path for culture '{0}' in section 'CultureSpecificFonts'. Skipped.", cultureCode);
                                bIsParseOk = false;
                                continue;
                            }

                            polentaSettings.CultureToFontDataMap.Add(cultureCode, polentaFontData);
                        }
                    }
                }

                #endregion Culture Specific Fonts section
            }

            Logger.Info("End parsing Setting.ini." + Environment.NewLine);
            return bIsParseOk;
        }

        // Convert a list of strings to a single string with divider between elements.
        static public string StringListToIniString(ref List<string> list, char separator)
        {
            var builder = new StringBuilder();

            for (int i = 0; i < (list.Count - 1); ++i)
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

            Logger.Error("Can't parse font info from '{0}'.", fontDataString);

            fontData = new PolentaFontData("invalid");
            return false;
        }

        static public bool TryGetPOCatalog(ref POParser parser, string baseFolderPath, string locTarget, string culture, out POCatalog poCatalog)
        {
            string poFilePath = string.Format(baseFolderPath + "\\{0}\\{1}\\{0}.po", locTarget, culture);

            TextReader reader;
            try
            {
                reader = File.OpenText(poFilePath);
            }
            catch (Exception ex)
            {
                Logger.Error("Can't read PO file '{0}'. Exception: {1}.", poFilePath, ex);

                poCatalog = new POCatalog();
                return false;
            }

            POParseResult parseResult = parser.Parse(reader);
            reader.Close();

            Logger.Info("Parsing PO file '{0}'.", poFilePath);

            if (parseResult.Success)
            {
                poCatalog = parseResult.Catalog;
                return true;
            }

            Logger.Error("Invalid PO file.");

            poCatalog = new POCatalog();
            return false;
        }
    }
}