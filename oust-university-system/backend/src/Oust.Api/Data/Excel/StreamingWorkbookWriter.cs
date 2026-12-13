using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;

namespace Oust.Api.Data.Excel;

/// <summary>
/// كاتب ملف xlsx بالبث: بيكتب صف ورا صف على القرص من غير ما يبني الملف كله في الذاكرة.
/// ده اللي بيخلي الحفظ ينفع على سيرفر بذاكرة صغيرة، لأن ClosedXML بيحمّل الشغل كله في الـheap.
/// </summary>
public static class StreamingWorkbookWriter
{
    public sealed class SheetPayload
    {
        public string Name { get; init; } = string.Empty;
        public IReadOnlyList<string> Headers { get; init; } = Array.Empty<string>();
        public IEnumerable<IReadOnlyList<string>> Rows { get; init; } = Enumerable.Empty<IReadOnlyList<string>>();
    }

    public static void Write(string path, IEnumerable<SheetPayload> sheets)
    {
        using var document = SpreadsheetDocument.Create(path, SpreadsheetDocumentType.Workbook);
        var workbookPart = document.AddWorkbookPart();
        workbookPart.Workbook = new Workbook();
        var sheetCollection = workbookPart.Workbook.AppendChild(new Sheets());

        uint sheetId = 1;
        foreach (var payload in sheets)
        {
            var worksheetPart = workbookPart.AddNewPart<WorksheetPart>();
            using (var writer = OpenXmlWriter.Create(worksheetPart))
            {
                writer.WriteStartElement(new Worksheet());
                writer.WriteStartElement(new SheetData());
                var rowNumber = 1;
                WriteRow(writer, rowNumber++, payload.Headers);
                foreach (var row in payload.Rows) WriteRow(writer, rowNumber++, row);
                writer.WriteEndElement(); // SheetData
                writer.WriteEndElement(); // Worksheet
            }

            sheetCollection.Append(new Sheet
            {
                Id = workbookPart.GetIdOfPart(worksheetPart),
                SheetId = sheetId++,
                Name = payload.Name
            });
        }

        workbookPart.Workbook.Save();
    }

    private static void WriteRow(OpenXmlWriter writer, int rowNumber, IReadOnlyList<string> values)
    {
        writer.WriteStartElement(new Row { RowIndex = (uint)rowNumber });
        for (var i = 0; i < values.Count; i++)
        {
            var cell = new Cell { CellReference = ColumnName(i + 1) + rowNumber };
            // نص صريح: من غير t="inlineStr" القارئ بيفتكر الخلية رقم ويفشل على "Id".
            cell.SetAttribute(new OpenXmlAttribute("t", string.Empty, "inlineStr"));
            cell.InlineString = new InlineString(new Text(values[i] ?? string.Empty)
            {
                Space = SpaceProcessingModeValues.Preserve
            });
            writer.WriteElement(cell);
        }
        writer.WriteEndElement();
    }

    private static string ColumnName(int index)
    {
        var name = string.Empty;
        while (index > 0)
        {
            var rem = (index - 1) % 26;
            name = (char)('A' + rem) + name;
            index = (index - 1) / 26;
        }
        return name;
    }
}
