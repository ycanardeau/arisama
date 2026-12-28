using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.People.ValueObjects;
using WebApp.CivilRegistration.Infrastructure.Persistence.Rows;

namespace WebApp.CivilRegistration.Infrastructure.Persistence.Configurations;

internal class PersonRowConfiguration : IEntityTypeConfiguration<PersonRow>
{
	public void Configure(EntityTypeBuilder<PersonRow> builder)
	{
		builder.ToTable("People");

		builder.HasKey(x => x.Id);

		builder
			.Property(x => x.Id)
			.HasConversion(x => x.Value, x => new PersonId(x))
			.ValueGeneratedNever();

		builder.Property(x => x.Age).HasConversion(x => x.Value, x => new Age(x));

		builder
			.Property(x => x.Gender)
			.HasMaxLength(255)
			.HasConversion(x => GenderCode.From(x), x => GenderCode.Parse(x));

		builder
			.Property(x => x.ParentsMarriageCertificateId)
			.HasConversion(x => x!.Value.Value, x => new MarriageCertificateId(x));

		builder.HasIndex(x => x.ParentsMarriageCertificateId);

		builder
			.Property(x => x.MaritalStatus)
			.HasColumnType("jsonb")
			.HasConversion(
				x => PersistenceJson.Serialize(x),
				x => PersistenceJson.Deserialize<MaritalStatus>(x)
			);

		builder.Property(x => x.Version).IsConcurrencyToken();
	}
}
