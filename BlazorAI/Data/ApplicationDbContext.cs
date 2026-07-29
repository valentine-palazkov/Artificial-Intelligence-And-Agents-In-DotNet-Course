using BlazorAI.Entities;
using Microsoft.EntityFrameworkCore;

namespace BlazorAI.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    protected ApplicationDbContext()
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        modelBuilder.Entity<Person>().HasData(
            new Person { Id = 1, Name = "John Doe", Email = "john.doe@example.com", Salary = 50000, IsActive = true },
            new Person { Id = 2, Name = "Jane Smith", Email = "jane.smith@example.com", Salary = 60000, IsActive = true },
            new Person { Id = 3, Name = "Alice Johnson", Email = "alice.johnson@example.com", Salary = 55000, IsActive = false },
            new Person { Id = 4, Name = "Bob Brown", Email = "bob.brown@example.com", Salary = 70000, IsActive = true }
            );
    }

    public DbSet<Person> People { get; set; } = null!;
}