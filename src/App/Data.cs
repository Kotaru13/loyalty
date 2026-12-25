using Microsoft.EntityFrameworkCore;
namespace App;

public class Member { public string Id { get; set; } public string Card { get; set; } public string Name { get; set; } public string Phone { get; set; } public string Level { get; set; } public int Points { get; set; } }
public class Purchase { public int Id { get; set; } public string ExtId { get; set; } public string MemberId { get; set; } public decimal Amount { get; set; } public string Category { get; set; } public DateOnly Date { get; set; } public int Points { get; set; } }
public class Rule { public string Id { get; set; } public string Category { get; set; } public string Level { get; set; } public decimal Percent { get; set; } public decimal MinAmount { get; set; } public decimal Multiplier { get; set; } public DateOnly ActiveFrom { get; set; } }
public class Binding { public int Id { get; set; } public string Ip { get; set; } public string Role { get; set; } public string MemberId { get; set; } public DateTime? ExpiresUtc { get; set; } public DateTime? LastSeenUtc { get; set; } }
public class Audit { public long Id { get; set; } public DateTime TimeUtc { get; set; } public string Ip { get; set; } public string Action { get; set; } public string Result { get; set; } }
public class ImportRun { public int Id { get; set; } public DateTime TimeUtc { get; set; } public int Added { get; set; } public int Duplicates { get; set; } public int Errors { get; set; } public string Report { get; set; } }

public class Db : DbContext
{
    public Db(DbContextOptions<Db> o) : base(o) { }
    public DbSet<Member> Members { get; set; }
    public DbSet<Purchase> Purchases { get; set; }
    public DbSet<Rule> Rules { get; set; }
    public DbSet<Binding> Bindings { get; set; }
    public DbSet<Audit> Audits { get; set; }
    public DbSet<ImportRun> Imports { get; set; }
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Purchase>().HasIndex(x => x.ExtId).IsUnique();   // идемпотентность на уровне БД
        b.Entity<Member>().HasIndex(x => x.Card).IsUnique();
        b.Entity<Binding>().HasIndex(x => x.Ip).IsUnique();
    }
}
