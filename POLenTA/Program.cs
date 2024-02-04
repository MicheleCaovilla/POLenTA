using Karambolo.PO;
using NLog;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace POLenTA
{
    internal class Program
    {
        private static readonly NLog.Logger Logger = NLog.LogManager.GetCurrentClassLogger();

        [DllImport("kernel32.dll")]
        static extern IntPtr GetConsoleWindow();

        [DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        static void Main(string[] args)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();

            string argHideWindow = "-hidewindow";
            string argNoLogFile = "-nologfile";

            bool bWriteLogFile = true;

            for (int i = 0; i < args.Length; ++i)
            {
                string arg = args[i].ToLower();

                if (arg == argHideWindow)
                {
                    // Hide console window.
                    IntPtr hWnd = GetConsoleWindow();
                    if (hWnd != IntPtr.Zero)
                    {
                        ShowWindow(hWnd, 0);
                    }

                    continue;
                }

                if (arg == argNoLogFile)
                {
                    // Don't write the .log file.
                    bWriteLogFile = false;

                    continue;
                }
            }

            if (bWriteLogFile)
            {
                Console.WriteLine("POLenTA started. Check the log file for more details." + Environment.NewLine);
            }
            else
            {
                Console.WriteLine("POLenTA started." + Environment.NewLine);
            }


            #region Log setup

            var config = new NLog.Config.LoggingConfiguration();

            // Targets where to log to.
            var logFile = new NLog.Targets.FileTarget("logFile")
            {
                // Create a new file with date time at every execution.
                FileName = "${cached:cached=true:Inner=${basedir}/Logs/POLenTA_${date:format=yyyy-MM-dd_HH.mm.ss}}.log",
                Layout = @"${date} ${level}: ${message}"
            };
            var logConsole = new NLog.Targets.ConsoleTarget("logConsole")
            {
                Layout = @"${time} ${level}: ${message}"
            };

            // Rules for mapping loggers to targets.
            if (bWriteLogFile)
            {
                config.AddRule(LogLevel.Info, LogLevel.Fatal, logFile);
            }
            config.AddRule(LogLevel.Info, LogLevel.Fatal, logConsole);

            // Apply config.
            NLog.LogManager.Configuration = config;

            #endregion Log setup


            #region Read and check settings from ini file

            PolentaSettings polentaSettings;
            if (!POLenTA.TryParseSettingsIni("Settings.ini", out polentaSettings))
            {
                Logger.Error("Invalid Settings.ini. Operation aborted.");
                return;
            }

            ITextLengthCalculator LengthCalculator;

            if (polentaSettings.TextLengthCalculatorType == ETextLengthCalculatorType.NumChars)
            {
                LengthCalculator = new NumCharLengthCalculator();
                Logger.Info("Text length calculator type is NumChars.");
            }
            else if (polentaSettings.TextLengthCalculatorType == ETextLengthCalculatorType.FontBased)
            {
                Logger.Info("Text length calculator type is FontBased.");

                FontBasedLengthCalculator fontBasedLengthCalculator = new FontBasedLengthCalculator(polentaSettings.DefaultCulture, polentaSettings.DefaultFontData.FilePath);
                if (string.IsNullOrEmpty(fontBasedLengthCalculator.CurrentCulture))
                {
                    Logger.Error("Text length calculator type is FontBased but the default font or the default culture is invalid. Please check your Settings.ini. Operation aborted.");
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
                Logger.Error("The program can't handle a '{0}' text length calculator.", polentaSettings.TextLengthCalculatorType.ToString());
                Logger.Error("Ask to a programmer to fix. Operation aborted.");
                return;
            }

            #endregion Read and check settings from ini file

            bool bTaskSuccessful = true;

            #region The real POLenTA task

            // For each localization context.
            foreach (var locContext in polentaSettings.LocContextsList)
            {
                Logger.Info(Environment.NewLine);
                Logger.Info("Working on context '{0}'.", locContext);

                // Read default culture

                LengthCalculator.CurrentCulture = polentaSettings.DefaultCulture;

                POParser parser = new POParser(new POParserSettings { });

                POCatalog defaultCulturePOCatalog = new POCatalog();
                if (!POLenTA.TryGetPOCatalog(ref parser, polentaSettings.LocalizationFolder, locContext, polentaSettings.DefaultCulture, out defaultCulturePOCatalog))
                {
                    Logger.Error("Invalid default PO Catalog for default culture '{0}' in context {1}. Operation aborted.", polentaSettings.DefaultCulture, locContext);
                    return;
                }

                var polentaCatalog = new Dictionary<string, PolentaEntry>();

                foreach (var key in defaultCulturePOCatalog.Keys)
                {
                    polentaCatalog.Add(key.ContextId, new PolentaEntry(ref LengthCalculator, key.ContextId, polentaSettings.DefaultCulture, defaultCulturePOCatalog.GetTranslation(key)));
                }


                // Confront with the other cultures.

                POCatalog poCatalog;

                foreach (var culture in polentaSettings.CompareCulturesList)
                {
                    if (!POLenTA.TryGetPOCatalog(ref parser, polentaSettings.LocalizationFolder, locContext, culture, out poCatalog))
                    {
                        Logger.Error("Invalid PO Catalog for culture {0} in context {1}, skip to next culture.", culture, locContext);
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
                                    Logger.Error("Font glyph(s) not found for character(s) in the {0} translation of '{1}'.",
                                       CultureInfo.GetCultureInfo(culture).EnglishName, key.ContextId);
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
                                Logger.Error("'{0}' is missing in the {1} catalog of '{2}' localization context. Skipped.",
                                    key.ContextId, CultureInfo.GetCultureInfo(culture).EnglishName, key.ContextId);
                            }
                        }
                    }
                }

                // Create output PO file with longest translations.

                POCatalog outputCatalog = defaultCulturePOCatalog;

                // Update header comments.
                POTranslatorComment comment = (POTranslatorComment)outputCatalog.HeaderComments[0];
                if (comment != null)
                {
                    comment.Text = string.Format("{0} {1} translation, created with POLenTA.", locContext, CultureInfo.GetCultureInfo(polentaSettings.OutputCulture).EnglishName);
                }
                outputCatalog.Language = polentaSettings.OutputCulture;

                int Stats_EntriesNum = outputCatalog.Values.Count();
                var Stats_CultureToCounterMap = new Dictionary<string, int>
                {
                    { polentaSettings.DefaultCulture, 0 }
                };

                // Update entries (if needed).
                foreach (POSingularEntry poEntry in outputCatalog.Values)
                {
                    string contextId = poEntry.Key.ContextId;
                    string cultureCode = polentaCatalog[contextId].CultureId;

                    if (polentaCatalog.ContainsKey(contextId) && (cultureCode != polentaSettings.DefaultCulture))
                    {
                        poEntry.Translation = polentaCatalog[poEntry.Key.ContextId].LongestText;

                        if (Stats_CultureToCounterMap.ContainsKey(cultureCode))
                        {
                            Stats_CultureToCounterMap[cultureCode]++;
                        }
                        else
                        {
                            Stats_CultureToCounterMap.Add(cultureCode, 1);
                        }
                    }
                    else
                    {
                        // Keep the default culture's translation.
                        Stats_CultureToCounterMap[polentaSettings.DefaultCulture]++;
                    }
                }

                var generator = new POGenerator(new POGeneratorSettings
                {
                    IgnoreLongLines = true
                });

                string outPoFolderPath = string.Format(polentaSettings.LocalizationFolder + "\\{0}\\{1}", locContext, polentaSettings.OutputCulture);

                if (!Directory.Exists(outPoFolderPath))
                {
                    // Create the folder if it doesn't exist.
                    try
                    {
                        Directory.CreateDirectory(outPoFolderPath);
                    }
                    catch (Exception ex)
                    {
                        Logger.Error("Can't create output folder at path context '{0}'. Skipped.", outPoFolderPath);
                        Logger.Error("Exception: {0}.", ex);

                        bTaskSuccessful = false;
                        continue;
                    }
                }

                string outPoFilePath = string.Format(outPoFolderPath + "\\{0}.po", locContext);

                // Encoding should be UTF-8-BOM
                StreamWriter writer;
                try
                {
                    writer = new StreamWriter(outPoFilePath, false, new UTF8Encoding(true));
                }
                catch (Exception ex)
                {
                    Logger.Error("Can't write output PO file generated for context '{0}'. Skipped.", locContext);
                    Logger.Error("Exception: {0}.", ex);

                    bTaskSuccessful = false;
                    continue;
                }

                generator.Generate(writer, outputCatalog);

                writer.Flush();
                writer.Close();

                Logger.Info("Output PO file generated for context '{0}'." + Environment.NewLine, locContext);

                // Statistics.
                Logger.Info("Total number of entries for context '{0}': {1}.", locContext, Stats_EntriesNum);

                if (Stats_CultureToCounterMap[polentaSettings.DefaultCulture] == 0)
                {
                    Stats_CultureToCounterMap.Remove(polentaSettings.DefaultCulture);
                }

                var Stats_OrderedCultureToCounterMap = Stats_CultureToCounterMap.OrderByDescending(cultureCounter => cultureCounter.Value);
                foreach (var cultureCounter in Stats_OrderedCultureToCounterMap)
                {
                    float percentage = 100.0f * cultureCounter.Value / Stats_EntriesNum;
                    Logger.Info("{0}: {1} ({2:0.##}%)", CultureInfo.GetCultureInfo(cultureCounter.Key).EnglishName, cultureCounter.Value, percentage);
                }
            }

            #endregion The real POLenTA task

            Logger.Info(Environment.NewLine);

            stopwatch.Stop();

            if (bTaskSuccessful)
            {
                Logger.Info("Operation successfully completed in {0} seconds.", stopwatch.Elapsed.ToString(@"ss\.fff"));

                if (bWriteLogFile)
                {
                    Console.WriteLine("");
                }
                else
                {
                    Console.WriteLine("POLenTA successfully completed." + Environment.NewLine);
                }
            }
            else
            {
                Logger.Info("Operation completed with errors in {0} seconds.", stopwatch.Elapsed.ToString(@"ss\.fff"));

                if (bWriteLogFile)
                {
                    Console.WriteLine("");
                }
                else
                {
                    Console.WriteLine("POLenTA completed with errors." + Environment.NewLine);
                }
            }

            NLog.LogManager.Shutdown();

            if (polentaSettings.bDoExitCountdown)
            {
                Console.WriteLine("Auto-close in 3");
                Thread.Sleep(1000);
                Console.WriteLine("2");
                Thread.Sleep(1000);
                Console.WriteLine("1");
                Thread.Sleep(1000);
            }
        }
    }
}