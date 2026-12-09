using System.Globalization;
using System.Text;

namespace BaskiPlanlayici.Application.Orders;

/// <summary>
/// Sipariş CSV'sini okur ve satır satır doğrular. Beklenen başlıklar:
/// orderNumber, widthMm, heightMm, quantity, allowRotation (sıra ve büyük/küçük harf önemsiz).
/// Ayraç olarak virgül veya noktalı virgül kabul edilir. Noktalı virgüllü dosyalarda ondalık virgül de kabul edilir.
/// </summary>
public static class OrderCsvParser
{
    public const int MaxQuantityPerLine = 500;
    public const int MaxTotalPieces = 2000;
    public const decimal MaxDimensionMm = 10000m;

    public static readonly string[] RequiredColumns = ["orderNumber", "widthMm", "heightMm", "quantity", "allowRotation"];

    public static string TemplateCsv =>
        "orderNumber,widthMm,heightMm,quantity,allowRotation\n" +
        "ORNEK-001,500,700,2,true\n" +
        "ORNEK-002,300,400,4,false\n";

    public static CsvParseResult Parse(string? content)
    {
        var errors = new List<CsvRowError>();
        var orders = new List<OrderLine>();

        if (string.IsNullOrWhiteSpace(content))
        {
            errors.Add(new CsvRowError(null, null, "CSV dosyası boş."));
            return new CsvParseResult(orders, errors);
        }

        var lines = content.TrimStart('﻿').Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var headerIndex = Array.FindIndex(lines, l => !string.IsNullOrWhiteSpace(l));
        var headerLine = lines[headerIndex];
        var delimiter = headerLine.Contains(';') && !headerLine.Contains(',') ? ';' : ',';
        var header = SplitLine(headerLine, delimiter).Select(h => h.Trim()).ToList();

        var columnIndex = new Dictionary<string, int>();
        foreach (var column in RequiredColumns)
        {
            var idx = header.FindIndex(h => string.Equals(h, column, StringComparison.OrdinalIgnoreCase));
            if (idx < 0)
            {
                errors.Add(new CsvRowError(headerIndex + 1, column, $"Başlık satırında \"{column}\" sütunu bulunamadı."));
            }
            else
            {
                columnIndex[column] = idx;
            }
        }

        if (errors.Count > 0)
        {
            return new CsvParseResult(orders, errors);
        }

        var seenOrders = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = headerIndex + 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i]))
            {
                continue;
            }

            var rowNumber = i + 1;
            var cells = SplitLine(lines[i], delimiter);
            if (cells.Count < header.Count)
            {
                errors.Add(new CsvRowError(rowNumber, null,
                    $"Satırda {header.Count} sütun bekleniyordu, {cells.Count} sütun bulundu."));
                continue;
            }

            string Cell(string column) => cells[columnIndex[column]].Trim();
            var rowErrorCount = errors.Count;

            var orderNumber = Cell("orderNumber");
            if (orderNumber.Length == 0)
            {
                errors.Add(new CsvRowError(rowNumber, "orderNumber", "Sipariş numarası boş olamaz."));
            }
            else if (orderNumber.Length > 64)
            {
                errors.Add(new CsvRowError(rowNumber, "orderNumber", "Sipariş numarası en fazla 64 karakter olabilir."));
            }
            else if (seenOrders.TryGetValue(orderNumber, out var firstRow))
            {
                errors.Add(new CsvRowError(rowNumber, "orderNumber",
                    $"\"{orderNumber}\" sipariş numarası {firstRow}. satırda zaten kullanıldı. Aynı ölçüdeki adetleri tek satırda toplayın."));
            }
            else
            {
                seenOrders[orderNumber] = rowNumber;
            }

            var width = ParseDimension(Cell("widthMm"), delimiter, rowNumber, "widthMm", "Genişlik", errors);
            var height = ParseDimension(Cell("heightMm"), delimiter, rowNumber, "heightMm", "Yükseklik", errors);

            var quantityText = Cell("quantity");
            int quantity = 0;
            if (!int.TryParse(quantityText, NumberStyles.Integer, CultureInfo.InvariantCulture, out quantity))
            {
                errors.Add(new CsvRowError(rowNumber, "quantity", $"Adet tam sayı olmalı (girilen: \"{quantityText}\")."));
            }
            else if (quantity < 1)
            {
                errors.Add(new CsvRowError(rowNumber, "quantity", "Adet en az 1 olmalı."));
            }
            else if (quantity > MaxQuantityPerLine)
            {
                errors.Add(new CsvRowError(rowNumber, "quantity", $"Adet en fazla {MaxQuantityPerLine} olabilir."));
            }

            var rotationText = Cell("allowRotation");
            bool? allowRotation = ParseBool(rotationText);
            if (allowRotation is null)
            {
                errors.Add(new CsvRowError(rowNumber, "allowRotation",
                    $"Döndürme izni true/false (veya evet/hayır, 1/0) olmalı (girilen: \"{rotationText}\")."));
            }

            if (errors.Count == rowErrorCount)
            {
                orders.Add(new OrderLine(rowNumber, orderNumber, width, height, quantity, allowRotation!.Value));
            }
        }

        if (orders.Count == 0 && errors.Count == 0)
        {
            errors.Add(new CsvRowError(null, null, "CSV dosyasında sipariş satırı yok. Başlığın altına en az bir sipariş ekleyin."));
        }

        var total = orders.Sum(o => o.Quantity);
        if (total > MaxTotalPieces)
        {
            errors.Add(new CsvRowError(null, "quantity",
                $"Toplam parça sayısı {total}. Bir planda en fazla {MaxTotalPieces} parça işlenebilir."));
        }

        return new CsvParseResult(orders, errors);
    }

    private static decimal ParseDimension(string text, char delimiter, int row, string column, string label, List<CsvRowError> errors)
    {
        var normalized = delimiter == ';' ? text.Replace(',', '.') : text;
        if (!decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value))
        {
            errors.Add(new CsvRowError(row, column, $"{label} sayı olmalı (girilen: \"{text}\"). Ondalık ayırıcı olarak nokta kullanın."));
            return 0;
        }

        if (value <= 0)
        {
            errors.Add(new CsvRowError(row, column, $"{label} sıfırdan büyük olmalı."));
        }
        else if (value > MaxDimensionMm)
        {
            errors.Add(new CsvRowError(row, column, $"{label} en fazla {MaxDimensionMm} mm olabilir."));
        }

        return value;
    }

    private static bool? ParseBool(string text) =>
        text.Trim().ToLowerInvariant() switch
        {
            "true" or "1" or "evet" or "e" or "yes" or "y" => true,
            "false" or "0" or "hayır" or "hayir" or "h" or "no" or "n" => false,
            _ => null,
        };

    /// <summary>Basit CSV bölme: çift tırnaklı alanları ve "" kaçışını destekler.</summary>
    private static List<string> SplitLine(string line, char delimiter)
    {
        var result = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (inQuotes)
            {
                if (c == '"' && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else if (c == '"')
                {
                    inQuotes = false;
                }
                else
                {
                    current.Append(c);
                }
            }
            else if (c == '"')
            {
                inQuotes = true;
            }
            else if (c == delimiter)
            {
                result.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        result.Add(current.ToString());
        return result;
    }
}
