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
        public string ContextId { get; }
        public string CultureId { get; set; }
        public string LongestText { get; set; }
        public int MaxLength { get; set; }

        public static ILengthCalculator LengthCalculator = new BaseLengthCalculator();

        public override int GetHashCode()
        {
            return ContextId.GetHashCode();
        }

        public PolentaEntry(string contextId, string cultureId = "en", string text = "")
        {
            if (contextId == null)
            {
                throw new ArgumentNullException("contextId");
            }

            ContextId = contextId;
            CultureId = cultureId;
            LongestText = text;
            MaxLength = LengthCalculator.GetLength(LongestText);
        }

        public bool ConfrontAndUpdate(PolentaEntry InPolentaEntry)
        {
            if (ContextId == InPolentaEntry.ContextId)
            {
                if (InPolentaEntry.MaxLength > MaxLength)
                {
                    LongestText = InPolentaEntry.LongestText;
                    MaxLength = InPolentaEntry.MaxLength;
                    return true;
                }
            }

            return false;
        }
    }

    internal class POLenTA
    {
        static public bool CreateCultureCatalog(ref POParser parser, string poFilePath, string culture, ref Dictionary<string, PolentaEntry> OutCatalog)
        {
            TextReader reader = File.OpenText(poFilePath);

            // TODO manage exceptions

            POParseResult parseResult = parser.Parse(reader);

            Console.WriteLine(String.Format("Parsed po file with path {0}", poFilePath));
            Console.WriteLine();

            if (parseResult.Success)
            {
                POCatalog catalog = parseResult.Catalog;
                // process the parsed data...

                OutCatalog.Clear();

                foreach (var key in catalog.Keys)
                {
                    OutCatalog.Add(key.ContextId, new PolentaEntry(key.ContextId, culture, catalog.GetTranslation(key)));
                }

                return true;
            }
            else
            {
                var diagnostics = parseResult.Diagnostics;
                // examine diagnostics, display an error, etc...

                Console.WriteLine("Parsed po failed");
            }


            return false;
        }
    }
}
