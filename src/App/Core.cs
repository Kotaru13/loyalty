using System.Net;
using System.Net.Sockets;
namespace App;

public static class IpFilter
{
    // X-Real-IP учитывается только от доверенного прокси. X-Forwarded-For не читается.
    public static string Resolve(IPAddress remote, string realIp, string trustedProxy)
    {
        var r = Norm(remote);
        if ((trustedProxy == "*" || r == trustedProxy) && TryIpv4(realIp, out var ip)) return ip;
        return r;
    }
    static string Norm(IPAddress a) => a == null ? "" : (a.IsIPv4MappedToIPv6 ? a.MapToIPv4() : a).ToString();
    public static bool TryIpv4(string s, out string ip)
    {
        ip = null;
        if (s == null || s.Split('.').Length != 4 || !IPAddress.TryParse(s, out var a) || a.AddressFamily != AddressFamily.InterNetwork) return false;
        ip = a.ToString();
        return ip == s;
    }
    public static bool Allowed(Binding b, DateTime now, bool adminArea) =>
        b != null && (b.ExpiresUtc == null || b.ExpiresUtc > now) && (b.Role == "admin") == adminArea;
}

public static class Rules
{
    public static readonly string[] Categories = { "Продукты", "Аптека", "Топливо", "Кафе", "Электроника" };
    // Лучшее из подходящих правил, округление вниз до целого.
    public static int Points(IEnumerable<Rule> rules, string level, string category, decimal amount, DateOnly date) =>
        rules.Where(r => r.Category == category && (r.Level == "Все" || r.Level == level) && amount >= r.MinAmount && date >= r.ActiveFrom)
             .Select(r => (int)Math.Floor(amount * r.Percent * r.Multiplier / 100m))
             .DefaultIfEmpty(0).Max();

    public static string Validate(string extId, bool memberExists, decimal? amount, string category, int? points)
    {
        if (string.IsNullOrWhiteSpace(extId)) return "Пустой внешний ID";
        if (amount == null || amount <= 0) return "Сумма должна быть числом > 0";
        if (!memberExists) return "Участник не найден";
        if (!Categories.Contains(category)) return "Неизвестная категория";
        if (points == null || points < 0) return "Баллы должны быть целым числом >= 0";
        return null;
    }
}
