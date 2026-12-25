using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
namespace App.Pages.Admin;
public class RulesPage : PageModel
{
    public Db Db { get; }
    public string Message { get; set; }
    public RulesPage(Db db) => Db = db;
    public void OnPostSave(Rule rule)
    {
        if (!ModelState.IsValid || rule.Percent < 0 || rule.Multiplier < 0) { Message = "Проверьте поля правила"; return; }
        var old = Db.Rules.FirstOrDefault(r => r.Id == rule.Id);
        if (old != null) Db.Rules.Remove(old);
        Db.SaveChanges();
        Db.Rules.Add(rule);
        Db.SaveChanges();
    }
    public void OnPostDelete(string id)
    {
        var r = Db.Rules.FirstOrDefault(x => x.Id == id);
        if (r != null) { Db.Rules.Remove(r); Db.SaveChanges(); }
    }
    public void OnPostBuy(string extId, string card, decimal amount, string category)
    {
        var m = Db.Members.FirstOrDefault(x => x.Card == card);
        Message = Rules.Validate(extId, m != null, amount, category, 0);
        if (Message != null) return;
        if (Db.Purchases.Any(p => p.ExtId == extId)) { Message = "Такая покупка уже учтена"; return; }
        var date = DateOnly.FromDateTime(DateTime.UtcNow);
        var pts = Rules.Points(Db.Rules.ToList(), m.Level, category, amount, date);
        Db.Purchases.Add(new Purchase { ExtId = extId, MemberId = m.Id, Amount = amount, Category = category, Date = date, Points = pts });
        m.Points += pts;
        Db.SaveChanges();   // покупка и баланс сохраняются одной транзакцией
        Message = $"Начислено баллов: {pts}";
    }
}
