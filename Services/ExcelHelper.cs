using ClosedXML.Excel;

namespace LeadManagementSystem.Services;

public static class ExcelHelper
{
    public static byte[] ToXlsx(string title, string subtitle, IList<string> columns, IList<List<object?>> rows)
    {
        using var wb = new XLWorkbook();
        var sheetName = new string(title.Where(c => !"[]:*?/\\".Contains(c)).ToArray());
        var ws = wb.Worksheets.Add(sheetName.Length > 31 ? sheetName[..31] : sheetName);

        ws.Cell(1, 1).Value = title;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        ws.Cell(2, 1).Value = subtitle;
        ws.Cell(2, 1).Style.Font.FontColor = XLColor.Gray;

        const int headerRow = 4;
        for (var c = 0; c < columns.Count; c++)
        {
            var cell = ws.Cell(headerRow, c + 1);
            cell.Value = columns[c];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#1F3A5F");
            cell.Style.Font.FontColor = XLColor.White;
        }

        for (var r = 0; r < rows.Count; r++)
        {
            for (var c = 0; c < columns.Count && c < rows[r].Count; c++)
            {
                var cell = ws.Cell(headerRow + 1 + r, c + 1);
                var v = rows[r][c];
                switch (v)
                {
                    case null: break;
                    case DateTime dt:
                        cell.Value = dt;
                        cell.Style.DateFormat.Format = dt.TimeOfDay == TimeSpan.Zero ? "dd-mmm-yyyy" : "dd-mmm-yyyy hh:mm";
                        break;
                    case decimal d:
                        cell.Value = d;
                        cell.Style.NumberFormat.Format = "#,##0.00";
                        break;
                    case int i: cell.Value = i; break;
                    default: cell.Value = v.ToString() ?? ""; break;
                }
            }
        }

        ws.SheetView.FreezeRows(headerRow);
        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public static byte[] LeadTemplate()
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Leads");
        ws.Cell(1, 1).Value = "Lead Name";
        ws.Cell(1, 2).Value = "Mobile";
        ws.Cell(1, 3).Value = "Lead Status";
        ws.Range(1, 1, 1, 3).Style.Font.Bold = true;
        ws.Range(1, 1, 1, 3).Style.Fill.BackgroundColor = XLColor.FromHtml("#DCE6F2");
        ws.Cell(2, 1).Value = "Rahul Sharma";
        ws.Cell(2, 2).Value = "9876543210";
        ws.Cell(2, 3).Value = "Hot";
        ws.Cell(3, 1).Value = "Priya Verma";
        ws.Cell(3, 2).Value = "9123456780";
        ws.Cell(3, 3).Value = "Warm";
        ws.Cell(4, 1).Value = "Amit Singh";
        ws.Cell(4, 2).Value = "9988776655";
        ws.Cell(4, 3).Value = "Cold";
        // Keep mobile numbers as text so Excel does not mangle them.
        ws.Column(2).Style.NumberFormat.Format = "@";
        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }
}
