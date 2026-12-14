using System.IO.Compression;
using System.Text;
using System.Xml;

namespace Oust.Api.Data.Excel;

/// <summary>
/// كاتب ملف xlsx بالبث الحقيقي: بيكتب XML كل شيت على طول في الـzip على القرص،
/// صف ورا صف، من غير ما يبني الشيت أو الملف في الذاكرة.
///
/// ليه مش OpenXmlWriter: قِسناها، الـOpenXmlWriter كان لسه بيجمّع الشيت في الذاكرة
/// والـOutOfMemory بيرجع عند 163 ألف صف درجات حتى مع سقف ذاكرة 512 ميجا.
/// الكتابة هنا باستخدام ZipArchive + XmlWriter مباشرة، فالذاكرة ثابتة مهما كبر الملف.
/// </summary>
public static class StreamingWorkbookWriter
{
    public sealed class SheetPayload
    {
        public string Name { get; init; } = string.Empty;
        public IReadOnlyList<string> Headers { get; init; } = Array.Empty<string>();
        public IEnumerable<IReadOnlyList<string>> Rows { get; init; } = Enumerable.Empty<IReadOnlyList<string>>();
    }

    private const string MainNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string RelNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private const string PkgRelNs = "http://schemas.openxmlformats.org/package/2006/relationships";
    private const string SheetRelType = "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet";
    private const string SheetContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml";

    public static void Write(string path, IEnumerable<SheetPayload> sheets)
    {
        var list = sheets.ToList();
        using var file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 64 * 1024);
        using var zip = new ZipArchive(file, ZipArchiveMode.Create, leaveOpen: false);

        WriteContentTypes(zip, list.Count);
        WriteRootRels(zip);
        WriteWorkbook(zip, list);
        WriteWorkbookRels(zip, list.Count);

        for (var i = 0; i < list.Count; i++)
            WriteSheet(zip, $"xl/worksheets/sheet{i + 1}.xml", list[i]);
    }

    private static XmlWriter CreateWriter(Stream stream) => XmlWriter.Create(stream, new XmlWriterSettings
    {
        Encoding = new UTF8Encoding(false),
        CloseOutput = false,
        CheckCharacters = false
    });

    private static Stream CreateEntry(ZipArchive zip, string name)
        => zip.CreateEntry(name, CompressionLevel.Fastest).Open();

    private static void WriteContentTypes(ZipArchive zip, int sheetCount)
    {
        using var stream = CreateEntry(zip, "[Content_Types].xml");
        using var xml = CreateWriter(stream);
        xml.WriteStartDocument(true);
        xml.WriteStartElement("Types", "http://schemas.openxmlformats.org/package/2006/content-types");
        xml.WriteStartElement("Default");
        xml.WriteAttributeString("Extension", "rels");
        xml.WriteAttributeString("ContentType", "application/vnd.openxmlformats-package.relationships+xml");
        xml.WriteEndElement();
        xml.WriteStartElement("Default");
        xml.WriteAttributeString("Extension", "xml");
        xml.WriteAttributeString("ContentType", "application/xml");
        xml.WriteEndElement();
        xml.WriteStartElement("Override");
        xml.WriteAttributeString("PartName", "/xl/workbook.xml");
        xml.WriteAttributeString("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml");
        xml.WriteEndElement();
        for (var i = 1; i <= sheetCount; i++)
        {
            xml.WriteStartElement("Override");
            xml.WriteAttributeString("PartName", $"/xl/worksheets/sheet{i}.xml");
            xml.WriteAttributeString("ContentType", SheetContentType);
            xml.WriteEndElement();
        }
        xml.WriteEndElement();
        xml.WriteEndDocument();
    }

    private static void WriteRootRels(ZipArchive zip)
    {
        using var stream = CreateEntry(zip, "_rels/.rels");
        using var xml = CreateWriter(stream);
        xml.WriteStartDocument(true);
        xml.WriteStartElement("Relationships", PkgRelNs);
        xml.WriteStartElement("Relationship");
        xml.WriteAttributeString("Id", "rId1");
        xml.WriteAttributeString("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument");
        xml.WriteAttributeString("Target", "xl/workbook.xml");
        xml.WriteEndElement();
        xml.WriteEndElement();
        xml.WriteEndDocument();
    }

    private static void WriteWorkbook(ZipArchive zip, List<SheetPayload> sheets)
    {
        using var stream = CreateEntry(zip, "xl/workbook.xml");
        using var xml = CreateWriter(stream);
        xml.WriteStartDocument(true);
        xml.WriteStartElement("workbook", MainNs);
        xml.WriteAttributeString("xmlns", "r", null, RelNs);
        xml.WriteStartElement("sheets");
        for (var i = 0; i < sheets.Count; i++)
        {
            xml.WriteStartElement("sheet");
            xml.WriteAttributeString("name", sheets[i].Name);
            xml.WriteAttributeString("sheetId", (i + 1).ToString());
            xml.WriteAttributeString("id", RelNs, $"rId{i + 1}");
            xml.WriteEndElement();
        }
        xml.WriteEndElement();
        xml.WriteEndElement();
        xml.WriteEndDocument();
    }

    private static void WriteWorkbookRels(ZipArchive zip, int sheetCount)
    {
        using var stream = CreateEntry(zip, "xl/_rels/workbook.xml.rels");
        using var xml = CreateWriter(stream);
        xml.WriteStartDocument(true);
        xml.WriteStartElement("Relationships", PkgRelNs);
        for (var i = 1; i <= sheetCount; i++)
        {
            xml.WriteStartElement("Relationship");
            xml.WriteAttributeString("Id", $"rId{i}");
            xml.WriteAttributeString("Type", SheetRelType);
            xml.WriteAttributeString("Target", $"worksheets/sheet{i}.xml");
            xml.WriteEndElement();
        }
        xml.WriteEndElement();
        xml.WriteEndDocument();
    }

    private static void WriteSheet(ZipArchive zip, string entryName, SheetPayload payload)
    {
        using var stream = CreateEntry(zip, entryName);
        using var xml = CreateWriter(stream);
        xml.WriteStartDocument(true);
        xml.WriteStartElement("worksheet", MainNs);
        xml.WriteStartElement("sheetData");

        var rowNumber = 1;
        WriteRow(xml, rowNumber++, payload.Headers);
        foreach (var row in payload.Rows) WriteRow(xml, rowNumber++, row);

        xml.WriteEndElement();
        xml.WriteEndElement();
        xml.WriteEndDocument();
    }

    private static void WriteRow(XmlWriter xml, int rowNumber, IReadOnlyList<string> values)
    {
        xml.WriteStartElement("row");
        xml.WriteAttributeString("r", rowNumber.ToString());
        for (var i = 0; i < values.Count; i++)
        {
            // نص صريح: من غير t="inlineStr" القارئ بيفتكر الخلية رقم ويفشل على "Id".
            xml.WriteStartElement("c");
            xml.WriteAttributeString("r", ColumnName(i + 1) + rowNumber);
            xml.WriteAttributeString("t", "inlineStr");
            xml.WriteStartElement("is");
            xml.WriteStartElement("t");
            xml.WriteAttributeString("xml", "space", null, "preserve");
            xml.WriteString(values[i] ?? string.Empty);
            xml.WriteEndElement();
            xml.WriteEndElement();
            xml.WriteEndElement();
        }
        xml.WriteEndElement();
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
