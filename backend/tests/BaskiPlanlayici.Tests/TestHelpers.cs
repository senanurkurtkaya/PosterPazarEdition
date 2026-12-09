using BaskiPlanlayici.Domain.Placement;

namespace BaskiPlanlayici.Tests;

internal static class TestHelpers
{
    private static int _seq;

    public static PlacementPiece Piece(decimal w, decimal h, bool rotate = false, string? order = null, int? seq = null)
    {
        var s = seq ?? Interlocked.Increment(ref _seq);
        var o = order ?? $"S{s}";
        return new PlacementPiece($"{o}#{s}", o, s, w, h, rotate);
    }

    public static IEnumerable<PlacedPiece> AllPlacements(this PackingResult r) => r.Sheets.SelectMany(s => s.Placements);

    /// <summary>Tüm geometri kurallarını doğrular: kenar payı, çakışma yok, kesim boşluğu, döndürme izni.</summary>
    public static void AssertValidLayout(PackingResult result)
    {
        var spec = result.Spec;
        foreach (var sheet in result.Sheets)
        {
            var ps = sheet.Placements;
            foreach (var p in ps)
            {
                Assert.True(p.XMm >= spec.MarginMm, $"{p.Piece.PieceId} sol kenar payını ihlal ediyor");
                Assert.True(p.YMm >= spec.MarginMm, $"{p.Piece.PieceId} üst kenar payını ihlal ediyor");
                Assert.True(p.XMm + p.WidthMm <= spec.WidthMm - spec.MarginMm, $"{p.Piece.PieceId} sağ kenar payını ihlal ediyor");
                Assert.True(p.YMm + p.HeightMm <= spec.HeightMm - spec.MarginMm, $"{p.Piece.PieceId} alt kenar payını ihlal ediyor");
                if (!p.Piece.AllowRotation)
                {
                    Assert.False(p.Rotated, $"{p.Piece.PieceId} izinsiz döndürüldü");
                }

                var (ew, eh) = p.Rotated ? (p.Piece.HeightMm, p.Piece.WidthMm) : (p.Piece.WidthMm, p.Piece.HeightMm);
                Assert.Equal(ew, p.WidthMm);
                Assert.Equal(eh, p.HeightMm);
            }

            for (var i = 0; i < ps.Count; i++)
            {
                for (var j = i + 1; j < ps.Count; j++)
                {
                    var a = ps[i];
                    var b = ps[j];
                    var separated =
                        a.XMm + a.WidthMm + spec.GapMm <= b.XMm ||
                        b.XMm + b.WidthMm + spec.GapMm <= a.XMm ||
                        a.YMm + a.HeightMm + spec.GapMm <= b.YMm ||
                        b.YMm + b.HeightMm + spec.GapMm <= a.YMm;
                    Assert.True(separated, $"{a.Piece.PieceId} ile {b.Piece.PieceId} çakışıyor veya kesim boşluğu yetersiz");
                }
            }
        }
    }
}
