using IniFile;
using Karambolo.PO;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace POLenTA
{
    internal class Program
    {
        static void Main(string[] args)
        {
            // Read and check configuration from ini file.

            // TODO move to a function

            // Load INI data from a file
            // var ini = new Ini("Settings.ini");

            List<string> LocContextList = new List<string>() { "Game" };
            string DefaultCulture = "en";
            string OutputCulture = "aa"; // Afar
            List<string> CultureList = new List<string>() { "it" };
            ILengthCalculator LengthCalculator = new BaseLengthCalculator();

            if (CultureList.Count < 1)
            {
                Console.WriteLine("No culture selected for confront. Press any key to exit.");
                Console.ReadKey();
                return;
            }

            if (CultureList.Contains(OutputCulture))
            {
                Console.WriteLine("Output culture shouldn't be in the list of the cultures selected for confront. Press any key to exit.");
                Console.ReadKey();
                return;
            }

            PolentaEntry.LengthCalculator = LengthCalculator;


            Stopwatch stopwatch = Stopwatch.StartNew();

            // For each localization context

            foreach (var locContext in LocContextList)
            {
                // Read default culture

                string locContextFolderPath = String.Format("C:\\Users\\Mich\\Documents\\Projects\\polenta\\TEST DATA\\{0}\\", locContext);

                string defaultPoFilePath = String.Format(locContextFolderPath + "{0}\\{1}.po", DefaultCulture, locContext);

                POParser parser = new POParser(new POParserSettings
                {
                    // parser options...
                });

                var polentaCatalog = new Dictionary<string, PolentaEntry>();

                if (POLenTA.CreateCultureCatalog(ref parser, defaultPoFilePath, DefaultCulture, ref polentaCatalog))
                {

                }

                foreach (var culture in CultureList)
                {
                    string poFilePath = String.Format(locContextFolderPath + "{0}\\{1}.po", culture, locContext);
                    TextReader reader = File.OpenText(poFilePath);

                    // TODO manage exceptions

                    POParseResult parseResult = parser.Parse(reader);

                    Console.WriteLine(String.Format("Parsed po file with path {0}", poFilePath));
                    Console.WriteLine();

                    if (parseResult.Success)
                    {
                        POCatalog catalog = parseResult.Catalog;


                        foreach (var key in catalog.Keys)
                        {
                            PolentaEntry polentaEntry;
                            if (polentaCatalog.TryGetValue(key.ContextId, out polentaEntry))
                            {
                                string newText = catalog.GetTranslation(key);
                                int newLength = LengthCalculator.GetLength(newText);

                                if (newLength > polentaEntry.MaxLength)
                                {
                                    polentaEntry.LongestText = newText;
                                    polentaEntry.MaxLength = newLength;
                                    polentaEntry.CultureId = culture;

                                    Console.WriteLine("Longer string found for {0}", key.ContextId);

                                    polentaCatalog[key.ContextId] = polentaEntry;
                                }
                            }
                            else
                            {
                                //TODO
                            }
                        }
                    }
                    else
                    {
                        var diagnostics = parseResult.Diagnostics;
                        // examine diagnostics, display an error, etc...

                        Console.WriteLine("Parsed po failed");
                    }
                }



                Console.WriteLine("DEBUG OUTPUT");
                Console.WriteLine();

                foreach (var pair in polentaCatalog)
                {
                    Console.WriteLine(pair.Value.LongestText);
                    Console.WriteLine(pair.Value.CultureId);
                    Console.WriteLine(pair.Value.MaxLength);
                    Console.WriteLine();
                }
            }


            stopwatch.Stop();

            Console.WriteLine(String.Format("{0}Elapsed time: {1} seconds", Environment.NewLine, stopwatch.Elapsed.ToString(@"ss\.fff")));

            //Console.ReadKey(); //pauses for any key
            Console.ReadLine(); //pauses for enter key
        }

    }

}



/*
 
  Console.WriteLine(key.Id);                      //Kill all the enemies
                            Console.WriteLine(key.ContextId);               //StringTable_Challenges,CHL_CONDITION_KILLALL
                            Console.WriteLine(catalog.GetTranslation(key)); //Uccidi tutti i nemici
                            Console.WriteLine(LengthCalculator.GetLength(catalog.GetTranslation(key)));
 */