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

public class EventQueueTests
{
    [Fact]
    public void PopsInDayThenScheduleOrder()
    {
        var q = new EventQueue();
        var rng = new Rng(7);
        for (int i = 0; i < 500; i++) q.Push(rng.Next(100), EventKind.CharacterYearly, i);
        q.Push(5, EventKind.LordThink, 1000);
        q.Push(5, EventKind.LordThink, 1001);
        int lastDay = -1; long lastSeq = -1; int count = 0;
        while (q.TryPopDue(int.MaxValue, out var e))
        {
            Assert.True(e.Day > lastDay || (e.Day == lastDay && e.Seq > lastSeq), $"out of order at {e}");
            lastDay = e.Day; lastSeq = e.Seq; count++;
        }
        Assert.Equal(502, count);
    }

    [Fact]
    public void OnlyDueEventsPop()
    {
        var q = new EventQueue();
        q.Push(10, EventKind.LordThink, 1);
        q.Push(3, EventKind.LordThink, 2);
        Assert.True(q.TryPopDue(5, out var e));
        Assert.Equal(2, e.A);
        Assert.False(q.TryPopDue(5, out _));
        Assert.Equal(1, q.Count);
    }

    [Fact]
    public void SurvivesJsonRoundTrip()
    {
        var q = new EventQueue();
        for (int i = 0; i < 50; i++) q.Push(100 - i, EventKind.CompanyPay, i, i * 2);
        var json = System.Text.Json.JsonSerializer.Serialize(q, Json.Save);
        var back = System.Text.Json.JsonSerializer.Deserialize<EventQueue>(json, Json.Save)!;
        Assert.Equal(q.NextSeq, back.NextSeq);
        while (q.TryPopDue(int.MaxValue, out var a))
        {
            Assert.True(back.TryPopDue(int.MaxValue, out var b));
            Assert.Equal((a.Day, a.Seq, a.Kind, a.A, a.B), (b.Day, b.Seq, b.Kind, b.A, b.B));
        }
    }
}
