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

    internal class POLenTA
    {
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
