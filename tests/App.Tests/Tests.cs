using System.Net;
using App;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class UnitTests
{
    static readonly DateOnly D = new(2026, 12, 1);
    static Rule R(decimal min = 300) => new() { Category = "Продукты", Level = "Все", Percent = 2, MinAmount = min, Multiplier = 1, ActiveFrom = D };

    [Fact] public void RoundsDown() => Assert.Equal(10, Rules.Points(new[] { R() }, "Золото", "Продукты", 549, D));
    [Fact] public void BelowMinimumGivesZero() => Assert.Equal(0, Rules.Points(new[] { R() }, "Золото", "Продукты", 299, D));
    [Fact] public void ParserRejectsZeroAmount() => Assert.NotNull(Rules.Validate("x", true, 0, "Кафе", 0));
    [Fact] public void ParserRejectsOrphan() => Assert.Equal("Участник не найден", Rules.Validate("x", false, 10, "Кафе", 0));
    [Fact] public void ParserRejectsNegativePoints() => Assert.NotNull(Rules.Validate("x", true, 10, "Кафе", -1));
    [Fact] public void SpoofedHeaderIgnored() => Assert.Equal("192.168.4.47", IpFilter.Resolve(IPAddress.Parse("192.168.4.47"), "127.0.0.1", "172.28.0.1"));
    [Fact] public void TrustedProxyHeaderUsed() => Assert.Equal("192.168.4.25", IpFilter.Resolve(IPAddress.Parse("172.28.0.1"), "192.168.4.25", "172.28.0.1"));
    [Fact] public void ExpiredBindingDenied() => Assert.False(IpFilter.Allowed(new Binding { Role = "client", ExpiresUtc = DateTime.UtcNow.AddHours(-1) }, DateTime.UtcNow, false));
    [Fact] public void ClientCannotOpenAdmin() => Assert.False(IpFilter.Allowed(new Binding { Role = "client" }, DateTime.UtcNow, true));
}

public class IntegrationTests
{
    [Fact]
    public void DoubleImportDoesNotChangeBalance()
    {
        var cs = Environment.GetEnvironmentVariable("TEST_DB") ?? "Host=localhost;Database=loyalty_test;Username=postgres;Password=loyalty";
        using var db = new Db(new DbContextOptionsBuilder<Db>().UseNpgsql(cs).Options);
        db.Database.EnsureDeleted();
        db.Database.EnsureCreated();
        ImportRun Import() { using var f = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "loyalty.xlsx")); return Importer.Run(db, f); }
        var first = Import();
        var sum = db.Members.Sum(m => m.Points);
        var second = Import();
        Assert.Equal(28, first.Added);
        Assert.Equal(3, first.Errors);
        Assert.Equal(0, second.Added);
        Assert.Equal(sum, db.Members.Sum(m => m.Points));
    }
}
