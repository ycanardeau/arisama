using Microsoft.EntityFrameworkCore;
using WebApp.CivilRegistration.Domain.Common.Entities;
using WebApp.CivilRegistration.Domain.DeathCertificates.Entities;
using WebApp.CivilRegistration.Domain.DivorceCertificates.Entities;
using WebApp.CivilRegistration.Domain.MarriageCertificates.Entities;
using WebApp.CivilRegistration.Domain.People.Entities;

namespace WebApp.CivilRegistration.Infrastructure.Persistence;

internal class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
	: DbContext(options)
{
	public static string Schema { get; } = "WebApp_CivilRegistration";

	public DbSet<Person> People { get; set; }

	public DbSet<MaritalStateMachine> MaritalStateMachines { get; set; }

	public DbSet<MarriageCertificate> MarriageCertificates { get; set; }

	public DbSet<DivorceCertificate> DivorceCertificates { get; set; }

	public DbSet<DeathCertificate> DeathCertificates { get; set; }

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.HasDefaultSchema(Schema);
		modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
		base.OnModelCreating(modelBuilder);
	}

	// Nothing handles a domain event yet. A handler would be called here, before the save.
	private void ClearDomainEvents()
	{
		foreach (var entry in ChangeTracker.Entries<Entity>())
		{
			entry.Entity.ClearDomainEvents();
		}
	}

	public override Task<int> SaveChangesAsync(
		bool acceptAllChangesOnSuccess,
		CancellationToken cancellationToken = default
	)
	{
		ClearDomainEvents();

		return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
	}
}
