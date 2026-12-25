using Microsoft.AspNetCore.Mvc.RazorPages;
namespace App.Pages.Admin;
public class AccessPage : PageModel
{
    public Db Db { get; }
    public string Message { get; set; }
    public AccessPage(Db db) => Db = db;
    public void OnPostAdd(string ip, string memberId, int hours)
    {
        if (!IpFilter.TryIpv4(ip?.Trim(), out var a) || hours < 1) { Message = "Неверный IP или срок"; return; }
        var b = Db.Bindings.FirstOrDefault(x => x.Ip == a);
        if (b?.Role == "admin") { Message = "Админский IP менять нельзя"; return; }
        if (b == null) { b = new Binding { Ip = a, Role = "client" }; Db.Bindings.Add(b); }
        b.MemberId = memberId;
        b.ExpiresUtc = DateTime.UtcNow.AddHours(hours);
        Db.SaveChanges();
    }
    public void OnPostDelete(int id)
    {
        var b = Db.Bindings.FirstOrDefault(x => x.Id == id && x.Role != "admin");
        if (b != null) { Db.Bindings.Remove(b); Db.SaveChanges(); }
    }
}
