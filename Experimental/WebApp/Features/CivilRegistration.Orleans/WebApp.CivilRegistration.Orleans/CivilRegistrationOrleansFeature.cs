using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WebApp.AspNetCore.Shared;
using WebApp.CivilRegistration.Orleans.Infrastructure;

namespace WebApp.CivilRegistration.Orleans;

public sealed partial class CivilRegistrationOrleansFeature : IFeature
{
	// Registers every slice's handler; written by WebApp.SourceGenerators.EndpointListGenerator.
	private static partial void AddHandlers(IServiceCollection services);

	public static void AddServices(IHostApplicationBuilder builder)
	{
		CivilRegistrationOrleansInfrastructure.AddInfrastructure(builder);

		// Last, so a registration of the feature's own (such as a typed HttpClient) wins.
		AddHandlers(builder.Services);
	}

	// Calls every slice's endpoint; written by WebApp.SourceGenerators.EndpointListGenerator.
	public static partial void MapEndpoints(IEndpointRouteBuilder endpoints);
}
