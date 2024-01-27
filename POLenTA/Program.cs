using Karambolo.PO;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;

namespace POLenTA
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();

            #region Read and check settings from ini file

            PolentaSettings polentaSettings;
            if (!POLenTA.TryParseSettingsIni("Settings.ini", out polentaSettings))
            {
                Console.WriteLine("Error parsing Settings.ini. Press any key to exit.");
                Console.ReadKey();
                return;
            }

            ITextLengthCalculator LengthCalculator;

            if (polentaSettings.TextLengthCalculatorType == ETextLengthCalculatorType.NumChars)
            {
                LengthCalculator = new NumCharLengthCalculator();
            }
            else if (polentaSettings.TextLengthCalculatorType == ETextLengthCalculatorType.FontBased)
            {
                FontBasedLengthCalculator fontBasedLengthCalculator = new FontBasedLengthCalculator(polentaSettings.DefaultCulture, polentaSettings.DefaultFontData.FilePath);
                if (string.IsNullOrEmpty(fontBasedLengthCalculator.CurrentCulture))
                {
                    Console.WriteLine("TODO problem with fonts");
                    return;
                }

                foreach (var fallbackFontData in polentaSettings.FallbackFontDataList)
                {
                    fontBasedLengthCalculator.AddFallbackFontData(fallbackFontData.FilePath, fallbackFontData.ScalingFactor);
                }

                foreach (var cultureToFontData in polentaSettings.CultureToFontDataMap)
                {
                    fontBasedLengthCalculator.AddCultureFontData(cultureToFontData.Key, cultureToFontData.Value.FilePath, cultureToFontData.Value.ScalingFactor);
                }


                LengthCalculator = fontBasedLengthCalculator;
            }
            else
            {
                throw new Exception("Invalid ELengthCalculatorType");
            }

            #endregion Read and check settings from ini file


            #region The real POLenTA task

            // For each localization context.
            foreach (var locContext in polentaSettings.LocContextsList)
            {
                // Read default culture

                LengthCalculator.CurrentCulture = polentaSettings.DefaultCulture;

                POParser parser = new POParser(new POParserSettings
                {
                    // parser options...
                });

                POCatalog defaultCulturePOCatalog = new POCatalog();
                if (!POLenTA.TryGetPOCatalog(ref parser, polentaSettings.LocalizationFolder, locContext, polentaSettings.DefaultCulture, out defaultCulturePOCatalog))
                {
                    Console.WriteLine("Invalid default PO Catalog");
                    Console.ReadKey();
                    return;
                }

                var polentaCatalog = new Dictionary<string, PolentaEntry>();

                foreach (var key in defaultCulturePOCatalog.Keys)
                {
                    polentaCatalog.Add(key.ContextId, new PolentaEntry(ref LengthCalculator, polentaSettings.DefaultCulture, defaultCulturePOCatalog.GetTranslation(key)));
                }


                // Confront with the other cultures.

                POCatalog poCatalog;

                foreach (var culture in polentaSettings.CompareCulturesList)
                {
                    if (!POLenTA.TryGetPOCatalog(ref parser, polentaSettings.LocalizationFolder, locContext, culture, out poCatalog))
                    {
                        Console.WriteLine(string.Format("Invalid PO Catalog for culture {0} in context {1}, skip to next culture.", culture, locContext));
                        continue;
                    }
                    else
                    {
                        LengthCalculator.CurrentCulture = culture;

                        foreach (POKey key in poCatalog.Keys)
                        {
                            PolentaEntry polentaEntry;
                            if (polentaCatalog.TryGetValue(key.ContextId, out polentaEntry))
                            {
                                string translation = poCatalog.GetTranslation(key);
                                int translationLength;
                                if (!LengthCalculator.TryGetLength(translation, out translationLength)) 
                                    // && (polentaSettings.LengthCalculatorType == ETextLengthCalculatorType.FontBased))
                                {
                                    Console.WriteLine(string.Format("Error: font glyph(s) not found for character(s) in the {0} translation of '{1}'.", 
                                                                    CultureInfo.GetCultureInfo(culture).EnglishName, key.ContextId));
                                    Console.WriteLine();
                                }

                                if (translationLength > polentaEntry.MaxLength)
                                {
                                    polentaEntry.LongestText = translation;
                                    polentaEntry.MaxLength = translationLength;
                                    polentaEntry.CultureId = culture;

                                    // TODO implement stats

                                    polentaCatalog[key.ContextId] = polentaEntry;
                                }
                            }
                            else
                            {
                                // TODO manage exceptions
                            }
                        }
                    }
                }



                // Create output PO file with longest translations.

                POCatalog outputCatalog = defaultCulturePOCatalog;

                // Update comments.
                POTranslatorComment comment = (POTranslatorComment)outputCatalog.HeaderComments[0];
                if (comment != null)
                {
                    comment.Text = string.Format("{0} {1} translation.", locContext, CultureInfo.GetCultureInfo(polentaSettings.OutputCulture).EnglishName);
                }
                outputCatalog.Language = polentaSettings.OutputCulture;

                // Update entries (if needed).
                foreach (POSingularEntry poEntry in outputCatalog.Values)
                {
                    string contextId = poEntry.Key.ContextId;

                    if (polentaCatalog.ContainsKey(contextId) && polentaCatalog[contextId].CultureId != polentaSettings.DefaultCulture)
                    {
                        poEntry.Translation = polentaCatalog[poEntry.Key.ContextId].LongestText;

                        // TODO implement stats
                    }
                    // else keep the default culture's translation.
                }

                var generator = new POGenerator(new POGeneratorSettings
                {
                    IgnoreLongLines = true
                }); ;

                string fileName = string.Format("{0}.po", locContext);

                // Encoding should be UTF-8-BOM
                StreamWriter writer = new StreamWriter(fileName, false, new UTF8Encoding(true));

                generator.Generate(writer, outputCatalog);

                // TODO manage exceptions

                writer.Flush();
                writer.Close();
            }

            #endregion The real POLenTA task


            stopwatch.Stop();

            Console.WriteLine(string.Format("{0}Elapsed time: {1} seconds", Environment.NewLine, stopwatch.Elapsed.ToString(@"ss\.fff")));

            Console.ReadKey(); //pauses for any key
            // Console.ReadLine(); //pauses for enter key
        }
    }
}