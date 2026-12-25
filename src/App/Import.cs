using System.Globalization;
using ClosedXML.Excel;
namespace App;

public static class Importer
{
    static IEnumerable<string[]> Read(XLWorkbook wb, string sheet, int cols)
    {
        var ws = wb.Worksheet(sheet);
        for (int r = 5; r <= ws.LastRowUsed().RowNumber(); r++)
        {
            var v = new string[cols + 1];
            v[0] = r.ToString();
            for (int c = 1; c <= cols; c++) v[c] = ws.Cell(r, c + 1).GetString().Trim();
            if (v.Skip(1).Count(x => x != "") > 1) yield return v;   // пустые строки и примечания пропускаются
        }
    }
    static decimal? Num(string s) => decimal.TryParse(s.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : null;
    static DateOnly Date(string s) => DateOnly.ParseExact(s.Split(' ')[0], "yyyy-MM-dd", CultureInfo.InvariantCulture);

    // Одна транзакция БД: либо записываются все корректные строки, либо ничего.
    public static ImportRun Run(Db db, Stream file)
    {
        using var wb = new XLWorkbook(file);
        using var tx = db.Database.BeginTransaction();
        var run = new ImportRun { TimeUtc = DateTime.UtcNow };
        var log = new List<string>();
        void Error(string sheet, string row, string msg) { run.Errors++; log.Add($"{sheet}, строка {row}: {msg}"); }

        var members = db.Members.ToDictionary(m => m.Id);
        var fresh = new HashSet<string>();   // их баланс из файла уже включает историю
        foreach (var v in Read(wb, "Участники", 7))
        {
            if (members.ContainsKey(v[1])) continue;
            var p = Num(v[6]);
            if (p == null || p < 0 || p != Math.Floor(p.Value)) { Error("Участники", v[0], "Баллы должны быть целым числом >= 0"); continue; }
            var m = new Member { Id = v[1], Card = v[2], Name = v[3], Phone = v[4], Level = v[5], Points = (int)p };
            db.Members.Add(m); members[m.Id] = m; fresh.Add(m.Id);
        }

        var rules = db.Rules.ToList();
        var ruleIds = rules.Select(r => r.Id).ToHashSet();
        foreach (var v in Read(wb, "Правила", 8))
        {
            if (ruleIds.Contains(v[1])) continue;
            var rule = new Rule { Id = v[1], Category = v[2], Level = v[3], Percent = Num(v[4]) ?? 0, MinAmount = Num(v[5]) ?? 0, Multiplier = Num(v[7]) ?? 1, ActiveFrom = Date(v[8]) };
            db.Rules.Add(rule); rules.Add(rule);
        }

        var known = db.Purchases.Select(x => x.ExtId).ToHashSet();
        var inFile = new HashSet<string>();
        foreach (var v in Read(wb, "Транзакции", 7))
        {
            if (!inFile.Add(v[2])) { Error("Транзакции", v[0], $"Дубль внешнего ID {v[2]} в файле"); continue; }
            if (known.Contains(v[2])) { run.Duplicates++; continue; }
            var amount = Num(v[4]);
            var pts = int.TryParse(v[7], out var n) ? n : (int?)null;
            var err = Rules.Validate(v[2], members.ContainsKey(v[3]), amount, v[5], pts);
            if (err != null) { Error("Транзакции", v[0], err); continue; }
            if (!DateOnly.TryParseExact(v[6], "yyyy-MM-dd", out var date)) { Error("Транзакции", v[0], "Неверная дата (нужна ГГГГ-ММ-ДД)"); continue; }
            var m = members[v[3]];
            db.Purchases.Add(new Purchase { ExtId = v[2], MemberId = m.Id, Amount = amount.Value, Category = v[5], Date = date, Points = pts.Value });
            run.Added++;
            if (!fresh.Contains(m.Id)) m.Points += pts.Value;
            var calc = Rules.Points(rules, m.Level, v[5], amount.Value, date);
            if (calc != pts) log.Add($"Предупреждение, строка {v[0]}: в файле {pts} б., по правилам {calc} б.");
        }

        var ips = db.Bindings.Select(x => x.Ip).ToHashSet();
        var seen = new HashSet<string>();
        foreach (var v in Read(wb, "IP-доступ", 5))
        {
            if (!IpFilter.TryIpv4(v[1], out var ip) || !seen.Add(ip)) { Error("IP-доступ", v[0], "Неверный или повторный IPv4"); continue; }
            if (v[2] != "Клиент" || !ips.Add(ip)) continue;
            db.Bindings.Add(new Binding { Ip = ip, Role = "client", ExpiresUtc = DateTime.UtcNow.AddHours((double)(Num(v[5]) ?? 24)) });
        }

        run.Report = string.Join("\n", log);
        db.Imports.Add(run);
        db.SaveChanges();
        tx.Commit();
        return run;
    }
}
