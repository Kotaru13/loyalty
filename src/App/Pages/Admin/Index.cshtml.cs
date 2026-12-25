using Microsoft.AspNetCore.Mvc.RazorPages;
namespace App.Pages.Admin;
public class AdminImport : PageModel
{
    public Db Db { get; }
    public string Message { get; set; }
    public AdminImport(Db db) => Db = db;
    public void OnPost(IFormFile file)
    {
        try { using var s = file.OpenReadStream(); Importer.Run(Db, s); Message = "Импорт выполнен"; }
        catch (Exception e) { Db.ChangeTracker.Clear(); Message = "Импорт отменён целиком: " + e.Message; }
    }
}
