using BaskiPlanlayici.Application.Orders;

namespace BaskiPlanlayici.Tests;

public class CsvParserTests
{
    [Fact]
    public void Parses_valid_csv_and_expands_quantities_into_linked_pieces()
    {
        var result = OrderCsvParser.Parse("orderNumber,widthMm,heightMm,quantity,allowRotation\nA-1,210.5,297,3,true\nA-2,100,100,1,hayır\n");
        Assert.True(result.IsValid);
        Assert.Equal(4, result.TotalPieces);
        Assert.Equal(210.5m, result.Orders[0].WidthMm);
        Assert.Equal(2, result.Orders[0].RowNumber);
        Assert.False(result.Orders[1].AllowRotation);

        var pieces = PieceExpander.Expand(result.Orders);
        Assert.Equal(new[] { "A-1#1", "A-1#2", "A-1#3", "A-2#1" }, pieces.Select(p => p.PieceId));
        Assert.All(pieces.Take(3), p => Assert.Equal("A-1", p.OrderNumber));
        Assert.Equal(new[] { 0, 1, 2, 3 }, pieces.Select(p => p.Sequence));
    }

    [Fact]
    public void Reports_row_numbers_and_turkish_messages_for_invalid_rows()
    {
        var csv = string.Join('\n',
            "orderNumber,widthMm,heightMm,quantity,allowRotation",
            "A-1,210,297,1,true",
            ",210,297,1,true",
            "A-3,abc,297,1,true",
            "A-4,210,-5,0,belki",
            "A-1,100,100,1,true",
            "A-6,100");

        var result = OrderCsvParser.Parse(csv);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.RowNumber == 3 && e.Message.Contains("Sipariş numarası boş"));
        Assert.Contains(result.Errors, e => e.RowNumber == 4 && e.Column == "widthMm");
        Assert.Contains(result.Errors, e => e.RowNumber == 5 && e.Column == "heightMm");
        Assert.Contains(result.Errors, e => e.RowNumber == 5 && e.Column == "quantity");
        Assert.Contains(result.Errors, e => e.RowNumber == 5 && e.Column == "allowRotation");
        Assert.Contains(result.Errors, e => e.RowNumber == 6 && e.Message.Contains("2. satırda zaten"));
        Assert.Contains(result.Errors, e => e.RowNumber == 7 && e.Message.Contains("sütun"));
        Assert.Single(result.Orders);
    }

    [Fact]
    public void Reports_missing_columns_and_empty_file()
    {
        Assert.Contains(OrderCsvParser.Parse("orderNumber,widthMm\nA,1").Errors, e => e.Column == "heightMm");
        Assert.Equal("CSV dosyası boş.", Assert.Single(OrderCsvParser.Parse("  ").Errors).Message);
        Assert.Contains("sipariş satırı yok", Assert.Single(OrderCsvParser.Parse("orderNumber,widthMm,heightMm,quantity,allowRotation\n").Errors).Message);
    }

    [Fact]
    public void Accepts_semicolon_delimiter_with_decimal_comma_and_quoted_cells()
    {
        var result = OrderCsvParser.Parse("﻿allowRotation;quantity;heightMm;widthMm;orderNumber\r\nevet;2;297,5;210;\"Z;1\"\r\n");
        var order = Assert.Single(result.Orders);
        Assert.Equal("Z;1", order.OrderNumber);
        Assert.Equal(297.5m, order.HeightMm);
        Assert.True(order.AllowRotation);
    }
}
