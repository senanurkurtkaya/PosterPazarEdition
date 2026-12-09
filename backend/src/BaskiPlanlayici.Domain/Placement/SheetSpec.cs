namespace BaskiPlanlayici.Domain.Placement;

/// <summary>
/// Tek bir planlamada kullanılan kâğıt tabakası ve kurallar. Tüm değerler milimetredir.
/// </summary>
/// <param name="WidthMm">Tabaka genişliği.</param>
/// <param name="HeightMm">Tabaka yüksekliği.</param>
/// <param name="MarginMm">Tabakanın dört kenarında boş bırakılan pay.</param>
/// <param name="GapMm">İki poster arasında bırakılacak minimum kesim boşluğu.</param>
public sealed record SheetSpec(decimal WidthMm, decimal HeightMm, decimal MarginMm, decimal GapMm)
{
    /// <summary>Kenar payları düşüldükten sonra posterlerin yerleşebileceği genişlik.</summary>
    public decimal UsableWidthMm => WidthMm - 2 * MarginMm;

    /// <summary>Kenar payları düşüldükten sonra posterlerin yerleşebileceği yükseklik.</summary>
    public decimal UsableHeightMm => HeightMm - 2 * MarginMm;

    public decimal AreaMm2 => WidthMm * HeightMm;

    public bool HasUsableArea => UsableWidthMm > 0 && UsableHeightMm > 0 && GapMm >= 0 && MarginMm >= 0;
}
