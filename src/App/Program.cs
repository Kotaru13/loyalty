using App;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages();
builder.Services.AddDbContext<Db>(o => o.UseNpgsql(builder.Configuration.GetConnectionString("Db")));
var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<Db>();
    db.Database.EnsureCreated();
    if (!db.Bindings.Any(b => b.Ip == "127.0.0.1")) { db.Bindings.Add(new Binding { Ip = "127.0.0.1", Role = "admin" }); db.SaveChanges(); }
    if (!db.Imports.Any() && File.Exists("/data/loyalty.xlsx"))
    {
        using var f = File.OpenRead("/data/loyalty.xlsx");
        Importer.Run(db, f);
    }
}

app.Use(async (ctx, next) =>
{
    var db = ctx.RequestServices.GetRequiredService<Db>();
    var ip = IpFilter.Resolve(ctx.Connection.RemoteIpAddress, ctx.Request.Headers["X-Real-IP"].ToString(), app.Configuration["TrustedProxy"]);
    var path = ctx.Request.Path.Value ?? "/";
    var admin = path.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase);
    var b = db.Bindings.FirstOrDefault(x => x.Ip == ip);
    var result = "ошибка";
    try
    {
        if (b != null && b.Role == "admin" && path == "/") { ctx.Response.Redirect("/Admin"); result = "302"; return; }
        if (!IpFilter.Allowed(b, DateTime.UtcNow, admin))
        {
            ctx.Response.StatusCode = 403;
            ctx.Response.ContentType = "text/plain; charset=utf-8";
            await ctx.Response.WriteAsync($"403: доступ запрещён для {ip}");
            result = "отказ 403";
            return;
        }
        ctx.Items["binding"] = b;
        await next();
        result = ctx.Items["result"] as string ?? ctx.Response.StatusCode.ToString();
    }
    finally
    {
        db.ChangeTracker.Clear();
        if (b != null && ctx.Items.ContainsKey("binding")) db.Bindings.Where(x => x.Id == b.Id).ExecuteUpdate(s => s.SetProperty(x => x.LastSeenUtc, DateTime.UtcNow));
        db.Audits.Add(new Audit { TimeUtc = DateTime.UtcNow, Ip = ip, Action = $"{ctx.Request.Method} {path}{ctx.Request.QueryString}", Result = result });
        db.SaveChanges();
    }
});
app.MapRazorPages();
app.Run();

public partial class Program { }
