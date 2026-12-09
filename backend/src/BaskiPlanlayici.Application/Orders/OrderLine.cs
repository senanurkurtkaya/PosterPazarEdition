namespace BaskiPlanlayici.Application.Orders;

/// <summary>CSV'den okunmuş, doğrulanmış tek bir sipariş satırı.</summary>
/// <param name="RowNumber">Dosyadaki satır numarası (başlık satırı 1'dir).</param>
public sealed record OrderLine(
    int RowNumber,
    string OrderNumber,
    decimal WidthMm,
    decimal HeightMm,
    int Quantity,
    bool AllowRotation);

/// <summary>CSV doğrulama hatası. <see cref="RowNumber"/> null ise hata tüm dosyayla ilgilidir.</summary>
public sealed record CsvRowError(int? RowNumber, string? Column, string Message);

public sealed record CsvParseResult(IReadOnlyList<OrderLine> Orders, IReadOnlyList<CsvRowError> Errors)
{
    public bool IsValid => Errors.Count == 0 && Orders.Count > 0;

    public int TotalPieces => Orders.Sum(o => o.Quantity);
}
