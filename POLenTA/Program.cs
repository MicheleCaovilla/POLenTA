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

            Stopwatch stopwatch = Stopwatch.StartNew();

            // For each localization context

            foreach (var locContext in LocContextList)
            {
                // Read default culture

                string baseFolderPath = "C:\\Users\\Mich\\Documents\\Projects\\polenta\\TEST DATA";

                POParser parser = new POParser(new POParserSettings
                {
                    // parser options...
                });

                POCatalog defaultCulturePOCatalog = new POCatalog();
                if (!POLenTA.GetPOCatalog(ref parser, baseFolderPath, locContext, DefaultCulture, ref defaultCulturePOCatalog))
                {
                    Console.WriteLine("Invalid default PO Catalog");
                    Console.ReadKey();
                    return;
                }

                var polentaCatalog = new Dictionary<string, PolentaEntry>();

                foreach (var key in defaultCulturePOCatalog.Keys)
                {
                    polentaCatalog.Add(key.ContextId, new PolentaEntry(ref LengthCalculator, DefaultCulture, defaultCulturePOCatalog.GetTranslation(key)));
                }


                // Confront with the other cultures.

                POCatalog poCatalog = new POCatalog();
                foreach (var culture in CultureList)
                {
                    if (!POLenTA.GetPOCatalog(ref parser, baseFolderPath, locContext, culture, ref poCatalog))
                    {
                        Console.WriteLine(String.Format("Invalid PO Catalog for culture {0} in context {1}", culture, locContext));
                        continue;
                    }
                    else
                    {
                        foreach (POKey key in poCatalog.Keys)
                        {
                            PolentaEntry polentaEntry;
                            if (polentaCatalog.TryGetValue(key.ContextId, out polentaEntry))
                            {
                                string newText = poCatalog.GetTranslation(key);
                                int newLength = LengthCalculator.GetLength(newText);

                                if (newLength > polentaEntry.MaxLength)
                                {
                                    polentaEntry.LongestText = newText;
                                    polentaEntry.MaxLength = newLength;
                                    polentaEntry.CultureId = culture;

                                    //Console.WriteLine("Longer string found for {0}", key.ContextId);

                                    polentaCatalog[key.ContextId] = polentaEntry;
                                }
                            }
                            else
                            {
                                //TODO
                            }
                        }
                    }


                }


                // Create output PO file.


                //Console.WriteLine("DEBUG OUTPUT");
                //Console.WriteLine();

                //foreach (var pair in polentaCatalog)
                //{
                //    Console.WriteLine(pair.Value.LongestText);
                //    Console.WriteLine(pair.Value.CultureId);
                //    Console.WriteLine(pair.Value.MaxLength);
                //    Console.WriteLine();
                //}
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