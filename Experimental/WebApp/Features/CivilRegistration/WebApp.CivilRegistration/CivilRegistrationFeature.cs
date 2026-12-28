using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using WebApp.AspNetCore.Shared;
using WebApp.CivilRegistration.Infrastructure;

namespace WebApp.CivilRegistration;

public sealed partial class CivilRegistrationFeature : IFeature
{
	// Registers every slice's handler; written by WebApp.SourceGenerators.EndpointListGenerator.
	private static partial void AddHandlers(IServiceCollection services);

	public static void AddServices(IHostApplicationBuilder builder)
	{
		CivilRegistrationInfrastructure.AddInfrastructure(builder);

		builder.Services.TryAddSingleton(TimeProvider.System);

		// Last, so a registration of the feature's own (such as a typed HttpClient) wins.
		AddHandlers(builder.Services);
	}

	// Calls every slice's endpoint; written by WebApp.SourceGenerators.EndpointListGenerator.
	public static partial void MapEndpoints(IEndpointRouteBuilder endpoints);
}
