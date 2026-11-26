using AKÇALMASİS.Models;
using Microsoft.EntityFrameworkCore;

namespace AKÇALMASİS.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Desk> Desks => Set<Desk>();
}