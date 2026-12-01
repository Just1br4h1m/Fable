using System.Reflection;
using Fable.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Fable.Infrastructure.Contexts;

public class FableContext: DbContext
{
    public DbSet<UserEntity> users { get; set; }
    
    public FableContext(DbContextOptions<FableContext> options)
        : base(options)
    {
        
    }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Automatically applies all configurations found in the current assembly
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }
}