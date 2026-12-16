using Sim;

namespace Sim.Tests;

public class DateTests
{
    [Fact]
    public void ParsesAndFormats()
    {
        var d = Date.Parse("1337.1.1");
        Assert.Equal(1337, d.Year);
        Assert.Equal(1, d.Month);
        Assert.Equal(1, d.Day);
        Assert.True(d.IsFirstOfYear);
        Assert.Equal("1 January 1337", d.ToString());
    }

    [Fact]
    public void AddsDaysAcrossMonthsAndYears()
    {
        var d = Date.Of(1337, 12, 31).AddDays(1);
        Assert.Equal(Date.Of(1338, 1, 1), d);
        Assert.Equal(3, Date.Of(1337, 2, 28).AddDays(1).Month);
        Assert.Equal(365, Date.Of(1338, 1, 1).Days - Date.Of(1337, 1, 1).Days);
    }
}

public class PngTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(4)]
    public void RoundTrips(int channels)
    {
        var rng = new Rng(5);
        int w = 37, h = 23;
        var px = new byte[w * h * channels];
        for (int i = 0; i < px.Length; i++) px[i] = (byte)(i % 7 == 0 ? rng.Next(256) : (i / 50) % 256);
        var decoded = Png.Decode(Png.Encode(w, h, channels, px));
        Assert.Equal(w, decoded.Width);
        Assert.Equal(h, decoded.Height);
        Assert.Equal(channels, decoded.Channels);
        Assert.Equal(px, decoded.Pixels);
    }
}

public class RngTests
{
    [Fact]
    public void SameSeedSameSequence()
    {
        var a = new Rng(42);
        var b = new Rng(42);
        for (int i = 0; i < 100; i++) Assert.Equal(a.NextU64(), b.NextU64());
    }
}
