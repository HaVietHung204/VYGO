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

public class ServerUrlTests
{
    [Theory]
    [InlineData("192.168.1.10:5080", "http://192.168.1.10:5080/")] [InlineData(" http://10.0.0.5:5080/ban-hang ", "http://10.0.0.5:5080/")] [InlineData("cho.example.vn", "https://cho.example.vn/")] [InlineData("https://cho.example.vn", "https://cho.example.vn/")]
    [InlineData("http://cho.example.vn", null)] [InlineData("http://8.8.8.8", null)] [InlineData("http://172.32.0.1", null)] [InlineData("http://192.168.1.10@evil.vn", null)] [InlineData("192.168.1.10.evil.vn", "https://192.168.1.10.evil.vn/")] [InlineData("ftp://10.0.0.1", null)] [InlineData("", null)]
    public void Plain_http_only_inside_the_local_network(string typed, string? want) => Assert.Equal(want, ChoThongMinh.Contracts.ServerUrl.Clean(typed));
}
