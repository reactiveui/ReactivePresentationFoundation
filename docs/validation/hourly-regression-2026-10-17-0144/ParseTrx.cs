using System;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

// Read saved TRX only. Prohibit DTD and external resource resolution.
public static class ParseTrx
{
    public static int Main(string[] args)
    {
        int total = 0, passed = 0, failed = 0, skipped = 0, suites = 0;
        Console.WriteLine("suite\ttotal\tpassed\tfailed\tskipped\tresult");
        foreach (string file in Directory.GetFiles(args[0], "*.trx", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal))
        {
            using XmlReader reader = XmlReader.Create(file, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            XDocument doc = XDocument.Load(reader);
            XNamespace ns = "http://microsoft.com/schemas/VisualStudio/TeamTest/2010";
            XElement summary = doc.Root.Element(ns + "ResultSummary");
            XElement counts = summary.Element(ns + "Counters");
            int t = int.Parse(counts.Attribute("total").Value);
            int p = int.Parse(counts.Attribute("passed").Value);
            int f = int.Parse(counts.Attribute("failed").Value);
            int s = int.Parse(counts.Attribute("notExecuted").Value);
            if (t != p + f + s || doc.Descendants(ns + "UnitTestResult").Count() != t) throw new InvalidDataException(file);
            Console.WriteLine($"{Path.GetFileName(Path.GetDirectoryName(file))}\t{t}\t{p}\t{f}\t{s}\t{summary.Attribute("outcome").Value}");
            total += t; passed += p; failed += f; skipped += s; suites++;
        }
        Console.WriteLine($"TOTAL ({suites} suites)\t{total}\t{passed}\t{failed}\t{skipped}");
        return suites == 6 && failed == 0 && skipped == 0 ? 0 : 1;
    }
}
