using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;

namespace WebApp.AspNetCore.Shared;

/// <summary>
/// What the host knows about a feature, and all it knows.
/// A feature registers its own services, database and endpoints.
/// </summary>
public interface IFeature
{
	static abstract void AddServices(IHostApplicationBuilder builder);

	static abstract void MapEndpoints(IEndpointRouteBuilder endpoints);
}
