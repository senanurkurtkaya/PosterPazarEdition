namespace BaskiPlanlayici.Api;

public sealed record SampleInfo(string Id, string Title, string Description, string FileName);

/// <summary>Sentetik demo verileri. Gerçek işletme veya müşteri verisi içermez.</summary>
public static class SampleCatalog
{
    public static readonly IReadOnlyList<SampleInfo> All =
    [
        new("siralama-farki",
            "Demo 1 · Sıralama farkı",
            "Sentetik veri. Küçük işler CSV'de önce geldiği için karşılaştırma yöntemi daha fazla tabaka açar; önerilen yöntem büyükleri önce yerleştirir. Ayrıca döndürme izni olmadığı için sığmayan bir sipariş içerir.",
            "demo-siralama-farki.csv"),
        new("ayni-sonuc",
            "Demo 2 · Aynı sonuç",
            "Sentetik veri. Siparişler CSV'de zaten büyükten küçüğe sıralı olduğu için iki yöntem aynı yerleşimi üretir.",
            "demo-ayni-sonuc.csv"),
    ];

    public static string PathFor(SampleInfo sample) =>
        Path.Combine(AppContext.BaseDirectory, "samples", sample.FileName);
}
