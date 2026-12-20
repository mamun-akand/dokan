using ClosedXML.Excel;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Shared.Exceptions;

namespace ECommerceSaaS.Infrastructure.Files;

public sealed class ClosedXmlSpreadsheet : ISpreadsheet
{
    public IReadOnlyList<SheetRow> Read(Stream file)
    {
        XLWorkbook workbook;

        try
        {
            workbook = new XLWorkbook(file);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            throw new ValidationException("file", "This is not an Excel (.xlsx) file the shop can read");
        }

        using (workbook)
        {
            var sheet = workbook.Worksheets.FirstOrDefault() ?? throw new ValidationException("file", "The workbook has no sheet");
            var used = sheet.RangeUsed();

            if (used is null)
            {
                return [];
            }

            var headerRow = used.FirstRow();
            var headers = headerRow.Cells().Select(c => c.GetString().Trim().ToLowerInvariant()).ToList();
            var rows = new List<SheetRow>();

            foreach (var row in used.RowsUsed().Skip(1))
            {
                var cells = new Dictionary<string, string>();

                for (var i = 0; i < headers.Count; i++)
                {
                    if (string.IsNullOrEmpty(headers[i]))
                    {
                        continue;
                    }

                    var cell = row.Cell(i + 1);
                    var text = cell.DataType == XLDataType.Number ? cell.GetDouble().ToString(System.Globalization.CultureInfo.InvariantCulture) : cell.GetString();
                    cells[headers[i]] = text.Trim();
                }

                if (cells.Values.All(string.IsNullOrWhiteSpace))
                {
                    continue;
                }

                rows.Add(new SheetRow(row.RowNumber(), cells));
            }

            return rows;
        }
    }

    public byte[] Write(IReadOnlyList<SheetData> sheets)
    {
        using var workbook = new XLWorkbook();

        foreach (var data in sheets)
        {
            var sheet = workbook.Worksheets.Add(data.Name);

            for (var c = 0; c < data.Headers.Count; c++)
            {
                var cell = sheet.Cell(1, c + 1);
                cell.Value = data.Headers[c];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#E8F1E4");
            }

            for (var r = 0; r < data.Rows.Count; r++)
            {
                for (var c = 0; c < data.Rows[r].Count; c++)
                {
                    var value = data.Rows[r][c];
                    var cell = sheet.Cell(r + 2, c + 1);

                    switch (value)
                    {
                        case null: break;
                        case decimal d: cell.Value = d; break;
                        case int i: cell.Value = i; break;
                        case double dd: cell.Value = dd; break;
                        default: cell.Value = value.ToString(); break;
                    }
                }
            }

            sheet.SheetView.FreezeRows(1);
            sheet.Columns().AdjustToContents(1, 60);
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        return stream.ToArray();
    }
}
