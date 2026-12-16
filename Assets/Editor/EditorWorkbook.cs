using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;

namespace FTProject.EditorTools
{
    // Work with the original OOXML package. Only the selected worksheet part is replaced.
    internal sealed class EditorWorkbook
    {
        private static readonly XNamespace X = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private static readonly XNamespace Rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        private readonly byte[] original;
        private readonly string sheet;
        private readonly XDocument xml;
        private readonly string[] strings;
        private readonly Dictionary<string, string> columns = new Dictionary<string, string>();
        private readonly Dictionary<string, string> types = new Dictionary<string, string>();
        internal readonly List<string> Fields = new List<string>();
        internal readonly List<XElement> Rows = new List<XElement>();
        internal readonly string PathName;
        internal string TypeOf(string field) => types[field];

        internal EditorWorkbook(string path, byte[] bytes, bool manifest = false)
        {
            PathName = path;
            original = bytes;
            using (var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read))
            {
                var first = Read(zip, "xl/workbook.xml").Descendants(X + "sheet").First();
                var links = Read(zip, "xl/_rels/workbook.xml.rels").Root.Elements();
                string id = (string)first.Attribute(Rel + "id");
                string target = (string)links.Single(e => (string)e.Attribute("Id") == id).Attribute("Target");
                sheet = new Uri(new Uri("https://xlsx.invalid/xl/workbook.xml"), target).AbsolutePath.TrimStart('/');
                xml = Read(zip, sheet);
                strings = zip.GetEntry("xl/sharedStrings.xml") == null ? Array.Empty<string>() :
                    Read(zip, "xl/sharedStrings.xml").Root.Elements(X + "si").Select(Text).ToArray();
            }

            var all = xml.Root.Element(X + "sheetData").Elements(X + "row").ToList();
            var header = all.First();
            var typeRow = manifest ? null : all.SingleOrDefault(r => Value(r, "A").Trim() == "##type");
            if (!manifest && typeRow == null) throw new InvalidDataException(path + " 缺少 ##type 类型行");
            foreach (var cell in header.Elements(X + "c"))
            {
                string col = Column(cell), field = Content(cell).Trim();
                if (col == "A" || field.Length == 0 || field.StartsWith("#")) continue;
                if (columns.ContainsKey(field)) throw new InvalidDataException(path + " 重复列 " + field);
                Fields.Add(field);
                columns.Add(field, col);
                if (!manifest) types.Add(field, Value(typeRow, col).Trim());
            }
            string key = manifest ? "full_name" : "id";
            if (!columns.ContainsKey(key)) throw new InvalidDataException(path + " 缺少主键 " + key);
            foreach (var row in all.Skip(1))
            {
                if (Value(row, "A").TrimStart().StartsWith("#")) continue;
                if (Get(row, key).Length > 0) Rows.Add(row);
                else if (row.Elements(X + "c").Any(c => Column(c) != "A" && Content(c).Trim().Length != 0))
                    throw new InvalidDataException(path + " 第 " + (string)row.Attribute("r") + " 行缺少主键");
            }
        }

        private static XDocument Read(ZipArchive zip, string part)
        {
            var entry = zip.GetEntry(part) ?? throw new InvalidDataException("缺少工作簿部件 " + part);
            using (var stream = entry.Open()) return XDocument.Load(stream, LoadOptions.PreserveWhitespace);
        }

        private static string Column(XElement c) => ((string)c.Attribute("r")).TrimEnd("0123456789".ToCharArray());
        private static string Text(XElement e) => string.Concat(e.Descendants(X + "t")
            .Where(t => t.Parent.Name != X + "rPh").Select(t => t.Value));
        private string Content(XElement c)
        {
            if (c == null) return "";
            string value = (string)c.Element(X + "v") ?? "";
            if (c.Element(X + "f") != null && c.Element(X + "v") == null)
                throw new InvalidDataException(PathName + " " + (string)c.Attribute("r") + " 公式缺少缓存值");
            switch ((string)c.Attribute("t"))
            {
                case "s": return strings[int.Parse(value, CultureInfo.InvariantCulture)];
                case "inlineStr": return Text(c);
                case "e": throw new InvalidDataException(PathName + " " + (string)c.Attribute("r") + " " + value);
                default: return value;
            }
        }

        private static XElement At(XElement row, string col)
        {
            string address = col + (string)row.Attribute("r");
            return row.Elements(X + "c").FirstOrDefault(c => (string)c.Attribute("r") == address);
        }

        private string Value(XElement row, string col) => Content(At(row, col));
        internal string Get(XElement row, string field) => Value(row, columns[field]);

        internal void Set(XElement row, string field, string value)
        {
            string col = columns[field];
            var cell = At(row, col);
            if (cell == null)
            {
                cell = new XElement(X + "c", new XAttribute("r", col + (string)row.Attribute("r")));
                var next = row.Elements(X + "c").FirstOrDefault(c => Column(c).Length > col.Length ||
                    (Column(c).Length == col.Length && string.CompareOrdinal(Column(c), col) > 0));
                if (next == null) row.Add(cell); else next.AddBeforeSelf(cell);
            }
            if (cell.Element(X + "f") != null)
                throw new InvalidDataException(PathName + " 拒绝覆盖公式 " + (string)cell.Attribute("r"));
            cell.Elements(X + "v").Remove();
            cell.Elements(X + "is").Remove();
            bool number = TypeOf(field) == "int" || TypeOf(field) == "float";
            cell.SetAttributeValue("t", number ? "n" : "inlineStr");
            if (number) cell.AddFirst(new XElement(X + "v", value));
            else
            {
                if (value.Length > 32767) throw new InvalidDataException(PathName + " " + field + " 超过单元格长度上限");
                cell.AddFirst(new XElement(X + "is", new XElement(X + "t",
                    new XAttribute(XNamespace.Xml + "space", "preserve"), value)));
            }
        }

        internal byte[] Save()
        {
            using (var buffer = new MemoryStream())
            {
                buffer.Write(original, 0, original.Length);
                buffer.Position = 0;
                using (var zip = new ZipArchive(buffer, ZipArchiveMode.Update, true))
                {
                    zip.GetEntry(sheet).Delete();
                    using (var stream = zip.CreateEntry(sheet).Open()) xml.Save(stream, SaveOptions.DisableFormatting);
                }
                return buffer.ToArray();
            }
        }
    }
}
