using Microsoft.EntityFrameworkCore;
using WebApp.CivilRegistration.Infrastructure.Persistence.Rows;

namespace WebApp.CivilRegistration.Infrastructure.Persistence;

internal class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
	: DbContext(options)
{
	public static string Schema { get; } = "WebApp_CivilRegistration";

	public DbSet<PersonRow> People { get; set; }

	public DbSet<EventRow> Events { get; set; }

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.HasDefaultSchema(Schema);
		modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
		base.OnModelCreating(modelBuilder);
	}
}
