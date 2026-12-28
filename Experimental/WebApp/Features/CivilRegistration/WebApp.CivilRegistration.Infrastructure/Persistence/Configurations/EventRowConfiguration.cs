using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebApp.CivilRegistration.Domain.Registrations;
using WebApp.CivilRegistration.Infrastructure.Persistence.Rows;

namespace WebApp.CivilRegistration.Infrastructure.Persistence.Configurations;

internal class EventRowConfiguration : IEntityTypeConfiguration<EventRow>
{
	public void Configure(EntityTypeBuilder<EventRow> builder)
	{
		builder.ToTable("Events");

		builder.HasKey(x => x.Sequence);

		builder.Property(x => x.Sequence).UseIdentityAlwaysColumn();

		builder.HasIndex(x => x.CertificateId);

		builder.PrimitiveCollection(x => x.PersonIds);

		builder.HasIndex(x => x.PersonIds).HasMethod("gin");

		builder
			.Property(x => x.Event)
			.HasColumnType("jsonb")
			.HasConversion(
				x => PersistenceJson.Serialize(x),
				x => PersistenceJson.Deserialize<CivilRegistrationEvent>(x)
			);
	}
}
