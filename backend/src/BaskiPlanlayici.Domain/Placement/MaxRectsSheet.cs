namespace BaskiPlanlayici.Domain.Placement;

/// <summary>
/// Tek bir tabakanın boş alanlarını "MaximalRectangles" yöntemiyle izler.
///
/// Kesim boşluğu "şişirilmiş dikdörtgen" tekniğiyle uygulanır: her parça (g + boşluk) × (y + boşluk)
/// büyüklüğünde bir kutu olarak, (kullanılabilir genişlik + boşluk) × (kullanılabilir yükseklik + boşluk)
/// büyüklüğünde bir kutuya yerleştirilir. Şişirilmiş kutular çakışmadığı sürece gerçek posterler arasında
/// en az "boşluk" kadar mesafe kalır; son satır/sütundaki fazladan boşluk da kutunun büyütülmesiyle dengelenir,
/// böylece poster hiçbir zaman kenar payının içine taşmaz.
/// </summary>
internal sealed class MaxRectsSheet
{
    private readonly List<Rect> _free = new();

    public MaxRectsSheet(decimal binWidth, decimal binHeight)
    {
        _free.Add(new Rect(0, 0, binWidth, binHeight));
    }

    /// <summary>
    /// Verilen (şişirilmiş) ölçüler için en iyi konumu bulur: önce en küçük Y, sonra en küçük X (Bottom-Left
    /// kuralının ekran koordinatlarındaki karşılığı: "en üst-en sol").
    /// </summary>
    public Rect? FindPosition(decimal width, decimal height)
    {
        Rect? best = null;
        foreach (var free in _free)
        {
            if (width > free.Width || height > free.Height)
            {
                continue;
            }

            if (best is null || free.Y < best.Value.Y || (free.Y == best.Value.Y && free.X < best.Value.X))
            {
                best = new Rect(free.X, free.Y, width, height);
            }
        }

        return best;
    }

    public void Occupy(Rect used)
    {
        var next = new List<Rect>(_free.Count + 4);
        foreach (var free in _free)
        {
            if (!free.Intersects(used))
            {
                next.Add(free);
                continue;
            }

            // Kesişen boş alanı, yerleştirilen kutunun dört tarafında kalan maksimal dikdörtgenlere böl.
            if (used.X > free.X)
            {
                next.Add(new Rect(free.X, free.Y, used.X - free.X, free.Height));
            }

            if (used.Right < free.Right)
            {
                next.Add(new Rect(used.Right, free.Y, free.Right - used.Right, free.Height));
            }

            if (used.Y > free.Y)
            {
                next.Add(new Rect(free.X, free.Y, free.Width, used.Y - free.Y));
            }

            if (used.Bottom < free.Bottom)
            {
                next.Add(new Rect(free.X, used.Bottom, free.Width, free.Bottom - used.Bottom));
            }
        }

        _free.Clear();
        _free.AddRange(Prune(next));
    }

    /// <summary>Başka bir boş alanın içinde kalan (veya onunla aynı olan) boş alanları atar. Sıra korunur.</summary>
    private static IEnumerable<Rect> Prune(List<Rect> rects)
    {
        var removed = new bool[rects.Count];
        for (var i = 0; i < rects.Count; i++)
        {
            if (removed[i])
            {
                continue;
            }

            for (var j = i + 1; j < rects.Count; j++)
            {
                if (removed[j])
                {
                    continue;
                }

                if (rects[j].Contains(rects[i]))
                {
                    removed[i] = true;
                    break;
                }

                if (rects[i].Contains(rects[j]))
                {
                    removed[j] = true;
                }
            }
        }

        for (var i = 0; i < rects.Count; i++)
        {
            if (!removed[i])
            {
                yield return rects[i];
            }
        }
    }
}

internal readonly record struct Rect(decimal X, decimal Y, decimal Width, decimal Height)
{
    public decimal Right => X + Width;

    public decimal Bottom => Y + Height;

    public bool Intersects(Rect other) =>
        X < other.Right && other.X < Right && Y < other.Bottom && other.Y < Bottom;

    public bool Contains(Rect other) =>
        other.X >= X && other.Y >= Y && other.Right <= Right && other.Bottom <= Bottom;
}
