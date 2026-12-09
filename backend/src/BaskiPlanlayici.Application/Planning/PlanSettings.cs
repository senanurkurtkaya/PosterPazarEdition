namespace BaskiPlanlayici.Application.Planning;

/// <summary>Kullanıcının girdiği tabaka ayarları (mm).</summary>
public sealed record PlanSettings(decimal SheetWidthMm, decimal SheetHeightMm, decimal MarginMm, decimal GapMm)
{
    public IReadOnlyList<FieldError> Validate()
    {
        var errors = new List<FieldError>();
        void CheckSize(string field, string label, decimal value)
        {
            if (value <= 0)
            {
                errors.Add(new FieldError(field, $"{label} sıfırdan büyük olmalı."));
            }
            else if (value > 10000)
            {
                errors.Add(new FieldError(field, $"{label} en fazla 10000 mm olabilir."));
            }
        }

        CheckSize(nameof(SheetWidthMm), "Tabaka genişliği", SheetWidthMm);
        CheckSize(nameof(SheetHeightMm), "Tabaka yüksekliği", SheetHeightMm);
        if (MarginMm < 0)
        {
            errors.Add(new FieldError(nameof(MarginMm), "Kenar payı negatif olamaz."));
        }

        if (GapMm < 0)
        {
            errors.Add(new FieldError(nameof(GapMm), "Kesim boşluğu negatif olamaz."));
        }
        else if (GapMm > 1000)
        {
            errors.Add(new FieldError(nameof(GapMm), "Kesim boşluğu en fazla 1000 mm olabilir."));
        }

        if (errors.Count == 0 && (SheetWidthMm - 2 * MarginMm <= 0 || SheetHeightMm - 2 * MarginMm <= 0))
        {
            errors.Add(new FieldError(nameof(MarginMm),
                "Kenar payı çok büyük: dört kenardan pay düşüldüğünde kullanılabilir alan kalmıyor."));
        }

        return errors;
    }
}

public sealed record FieldError(string Field, string Message);
