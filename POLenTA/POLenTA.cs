using IniFile;
using Karambolo.PO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace POLenTA
{
    public struct PolentaEntry
    {
        public string CultureId { get; set; }
        public string LongestText { get; set; }
        public int MaxLength { get; set; }

        public PolentaEntry(ref ILengthCalculator lengthCalculator, string cultureId = "en", string text = "")
        {
            CultureId = cultureId;
            LongestText = text;
            MaxLength = lengthCalculator.GetLength(LongestText);
        }
    }

    public struct PolentaSettings
    {
        public string LocalizationFolder { get; set; }
        public List<string> LocContextsList { get; set; }
        public string DefaultCulture { get; set; }
        public string OutputCulture { get; set; }
        public List<string> CompareCulturesList { get; set; }
        public ELengthCalculatorType LengthCalculatorType { get; set; }
    }

    internal class POLenTA
    {
        static public bool ParseSettingsIni(string iniFilePath, ref PolentaSettings polentaSettings)
        {
            bool bIsParseOk = true;

            var ini = new Ini(iniFilePath);

            // Project section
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
            polentaSettings.LocContextsList = POLenTA.ExtractStringListFromIniString(ref LocContextsListStr, ',');
            if (polentaSettings.LocContextsList.Count == 0)
            {
                bIsParseOk = false;
            }


            // Cultures section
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
            polentaSettings.CompareCulturesList = POLenTA.ExtractStringListFromIniString(ref CompareCulturesListStr, ',');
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


            // POLenTA section
            Section POLenTASection = ini["POLenTA"];
            polentaSettings.LengthCalculatorType = POLenTASection["LengthCalculatorType"].AsEnum<ELengthCalculatorType>();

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

        static public List<string> ExtractStringListFromIniString(ref string IniString, char separator)
        {
            return new List<string>(IniString.Split(separator, StringSplitOptions.TrimEntries));
        }

        static public bool GetPOCatalog(ref POParser parser, string baseFolderPath, string locContext, string culture, ref POCatalog OutPOCatalog)
        {
            string poFilePath = String.Format(baseFolderPath + "\\{0}\\{1}\\{0}.po", locContext, culture);
            TextReader reader = File.OpenText(poFilePath);

            // TODO manage exceptions

            POParseResult parseResult = parser.Parse(reader);
            reader.Close();

            Console.WriteLine(String.Format("Parsed po file with path {0}", poFilePath));
            Console.WriteLine();

            if (parseResult.Success)
            {
                OutPOCatalog = parseResult.Catalog;
                return true;
            }

            return false;
        }
    }
}
