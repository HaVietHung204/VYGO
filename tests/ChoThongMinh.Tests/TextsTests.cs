using ChoThongMinh.Contracts;

namespace ChoThongMinh.Tests;

public class TextsTests
{
    [Theory]
    [InlineData("0912345678", "0912345678")]
    [InlineData("+84 912 345 678", "0912345678")]
    [InlineData("091.234.5678", "0912345678")]
    [InlineData("0212345678", null)]
    [InlineData("091234567", null)]
    [InlineData("0912345678a", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Phone(string? input, string? expected) => Assert.Equal(expected, Texts.NormalizePhone(input));

    [Fact] public void Search() => Assert.Equal("dau hu duong den", Texts.Searchable("  Đậu hũ   ĐƯỜNG đen "));
    [Fact] public void Money() { Assert.Equal("1.250.000 đ", Texts.Money(1250000)); Assert.Equal("0 đ", Texts.Money(0)); Assert.Equal("1,25", Texts.Number(1.25m)); }
}
