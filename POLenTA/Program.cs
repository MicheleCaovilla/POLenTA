using IniFile;
using Karambolo.PO;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace POLenTA
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();

            PolentaSettings polentaSettings = new PolentaSettings();

            // Read and check settings from ini file.
            bool bIsParseOk = POLenTA.ParseSettingsIni("Settings.ini", ref polentaSettings);
            if (!bIsParseOk)
            {
                Console.WriteLine("Error parsing Settings.ini. Press any key to exit.");
                Console.ReadKey();
                return;
            }

            ILengthCalculator LengthCalculator;

            switch (polentaSettings.LengthCalculatorType)
            {
                case ELengthCalculatorType.NumChar:
                    LengthCalculator = new NumCharLengthCalculator();
                    break;
                case ELengthCalculatorType.FontBased:
                    LengthCalculator = new FontBasedLengthCalculator();
                    break;
                default:
                    throw new Exception("Invalid ELengthCalculatorType");
            }

            // For each localization context
            foreach (var locContext in polentaSettings.LocContextsList)
            {
                // Read default culture

                POParser parser = new POParser(new POParserSettings
                {
                    // parser options...
                });

                POCatalog defaultCulturePOCatalog = new POCatalog();
                if (!POLenTA.GetPOCatalog(ref parser, polentaSettings.LocalizationFolder, locContext, polentaSettings.DefaultCulture, ref defaultCulturePOCatalog))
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

                POCatalog poCatalog = new POCatalog();

                foreach (var culture in polentaSettings.CompareCulturesList)
                {
                    if (!POLenTA.GetPOCatalog(ref parser, polentaSettings.LocalizationFolder, locContext, culture, ref poCatalog))
                    {
                        Console.WriteLine(String.Format("Invalid PO Catalog for culture {0} in context {1}, skip to next culture.", culture, locContext));
                        continue;
                    }
                    else
                    {
                        foreach (POKey key in poCatalog.Keys)
                        {
                            PolentaEntry polentaEntry;
                            if (polentaCatalog.TryGetValue(key.ContextId, out polentaEntry))
                            {
                                string translation = poCatalog.GetTranslation(key);
                                int translationLength = LengthCalculator.GetLength(translation);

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
                    comment.Text = String.Format("{0} {1} translation.", locContext, CultureInfo.GetCultureInfo(polentaSettings.OutputCulture).EnglishName);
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

                string fileName = String.Format("{0}.po", locContext);

                // Encoding should be UTF-8-BOM
                StreamWriter writer = new StreamWriter(fileName, false, new UTF8Encoding(true));

                generator.Generate(writer, outputCatalog);

                // TODO manage exceptions

                writer.Flush();
                writer.Close();
            }


            stopwatch.Stop();

            Console.WriteLine(String.Format("{0}Elapsed time: {1} seconds", Environment.NewLine, stopwatch.Elapsed.ToString(@"ss\.fff")));

            Console.ReadKey(); //pauses for any key
            // Console.ReadLine(); //pauses for enter key
        }
    }
}