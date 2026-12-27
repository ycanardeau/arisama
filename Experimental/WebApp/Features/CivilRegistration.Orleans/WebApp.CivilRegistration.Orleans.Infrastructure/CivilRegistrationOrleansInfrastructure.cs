using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WebApp.CivilRegistration.Orleans.Infrastructure.Persistence;

namespace WebApp.CivilRegistration.Orleans.Infrastructure;

/// What the use cases stand on: the database and the grains.
internal static class CivilRegistrationOrleansInfrastructure
{
	public static void AddInfrastructure(IHostApplicationBuilder builder)
	{
		builder.Services.AddDbContext<ApplicationDbContext>(options =>
		{
			options.UseNpgsql(
				builder.Configuration.GetConnectionString("DefaultConnection"),
				sqlOptions =>
				{
					sqlOptions
						// https://learn.microsoft.com/en-us/samples/dotnet/aspire-samples/aspire-efcore-migrations/
						.MigrationsAssembly("WebApp.CivilRegistration.Orleans.MigrationService")
						// https://www.milanjovanovic.tech/blog/using-multiple-ef-core-dbcontext-in-single-application
						.MigrationsHistoryTable(
							tableName: HistoryRepository.DefaultTableName,
							schema: ApplicationDbContext.Schema
						);
				}
			);
		});

		builder.UseOrleans(static siloBuilder =>
		{
			siloBuilder.UseLocalhostClustering();
			siloBuilder.AddMemoryGrainStorage("people");
			siloBuilder.AddMemoryGrainStorage("maritalStateMachines");
			siloBuilder.AddMemoryGrainStorage("marriageCertificates");
		});
	}
}
