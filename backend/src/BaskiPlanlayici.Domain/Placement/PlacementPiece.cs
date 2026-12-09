namespace BaskiPlanlayici.Domain.Placement;

/// <summary>
/// Yerleştirilecek tek bir fiziksel poster. Bir siparişin adedi kadar parça üretilir;
/// her parça <see cref="OrderNumber"/> ile siparişine bağlıdır.
/// </summary>
/// <param name="PieceId">Plan içinde benzersiz kimlik, ör. "SP-1001#2".</param>
/// <param name="OrderNumber">Parçanın ait olduğu sipariş.</param>
/// <param name="Sequence">CSV'deki sıra (0'dan başlar). Sıralamalarda eşitlik bozucu olarak kullanılır.</param>
/// <param name="WidthMm">Siparişte belirtilen genişlik.</param>
/// <param name="HeightMm">Siparişte belirtilen yükseklik.</param>
/// <param name="AllowRotation">90 derece döndürmeye izin var mı?</param>
public sealed record PlacementPiece(
    string PieceId,
    string OrderNumber,
    int Sequence,
    decimal WidthMm,
    decimal HeightMm,
    bool AllowRotation)
{
    public decimal AreaMm2 => WidthMm * HeightMm;
}
