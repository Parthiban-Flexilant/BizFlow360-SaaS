using System.Globalization;
using System.Text;

namespace BizFlow360.Application.Tuition;

/// <summary>
/// Lightweight, zero-external-dependency PDF 1.4 document builder for Tuition receipts and reports.
/// Produces valid, printable PDF binary files with standard Helvetica & Helvetica-Bold fonts.
/// </summary>
public static class TuitionPdfBuilder
{
    public static byte[] BuildDocument(string title, IReadOnlyList<(string Text, bool Bold, int Size)> lines)
    {
        // Paginate into A4 pages (595 x 842 pt, ~46 lines per page)
        const int linesPerPage = 44;
        var pages = new List<List<(string Text, bool Bold, int Size)>>();
        for (var i = 0; i < lines.Count; i += linesPerPage)
        {
            pages.Add(lines.Skip(i).Take(linesPerPage).ToList());
        }
        if (pages.Count == 0)
        {
            pages.Add([(title, true, 14)]);
        }

        var objects = new List<string>();
        // 1: Catalog, 2: Pages, 3: Font Regular, 4: Font Bold
        objects.Add("<< /Type /Catalog /Pages 2 0 R >>");
        var pageObjectIds = new List<int>();
        var nextObjId = 5;
        var pageObjects = new List<(int PageId, int ContentId, string ContentStream)>();

        foreach (var pageLines in pages)
        {
            var pageId = nextObjId++;
            var contentId = nextObjId++;
            pageObjectIds.Add(pageId);

            var sb = new StringBuilder();
            sb.AppendLine("BT");
            var y = 800;
            foreach (var (rawText, bold, size) in pageLines)
            {
                var safe = EscapePdfText(rawText);
                var fontName = bold ? "/F2" : "/F1";
                sb.AppendLine(CultureInfo.InvariantCulture, $"{fontName} {size} Tf 44 {y} Td ({safe}) Tj 0 0 Td");
                // Reset text matrix for next absolute line
                sb.AppendLine("ET");
                sb.AppendLine("BT");
                y -= Math.Max(14, size + 5);
            }
            sb.AppendLine("ET");
            pageObjects.Add((pageId, contentId, sb.ToString()));
        }

        var kids = string.Join(" ", pageObjectIds.Select(id => $"{id} 0 R"));
        objects.Add($"<< /Type /Pages /Kids [ {kids} ] /Count {pageObjectIds.Count} >>");
        objects.Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>");
        objects.Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>");

        foreach (var (pageId, contentId, stream) in pageObjects)
        {
            objects.Add($"<< /Type /Page /Parent 2 0 R /MediaBox [ 0 0 595 842 ] /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {contentId} 0 R >>");
            var streamBytes = Encoding.ASCII.GetByteCount(stream);
            objects.Add($"<< /Length {streamBytes} >>\nstream\n{stream}endstream");
        }

        using var ms = new MemoryStream();
        var offsets = new List<long> { 0 };
        WriteAscii(ms, "%PDF-1.4\n");

        for (var idx = 0; idx < objects.Count; idx++)
        {
            offsets.Add(ms.Position);
            WriteAscii(ms, $"{idx + 1} 0 obj\n{objects[idx]}\nendobj\n");
        }

        var xrefStart = ms.Position;
        WriteAscii(ms, $"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n");
        for (var idx = 1; idx <= objects.Count; idx++)
        {
            WriteAscii(ms, $"{offsets[idx]:D10} 00000 n \n");
        }

        WriteAscii(ms, $"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefStart}\n%%EOF\n");
        return ms.ToArray();
    }

    private static string EscapePdfText(string input)
    {
        if (string.IsNullOrEmpty(input)) return string.Empty;
        var ascii = new StringBuilder(input.Length);
        foreach (var ch in input)
        {
            if (ch == '₹')
            {
                ascii.Append("INR ");
                continue;
            }
            var c = ch <= 126 && ch >= 32 ? ch : ' ';
            if (c == '\\' || c == '(' || c == ')')
                ascii.Append('\\').Append(c);
            else
                ascii.Append(c);
        }
        return ascii.ToString();
    }

    private static void WriteAscii(Stream s, string text)
    {
        var bytes = Encoding.ASCII.GetBytes(text);
        s.Write(bytes, 0, bytes.Length);
    }
}
