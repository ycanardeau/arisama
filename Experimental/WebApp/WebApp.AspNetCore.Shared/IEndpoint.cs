using Microsoft.AspNetCore.Routing;

namespace WebApp.AspNetCore.Shared;

/// <summary>
/// A slice that maps its own route. <c>WebApp.SourceGenerators.EndpointListGenerator</c> finds
/// every implementation and calls its <see cref="Map"/>.
/// </summary>
public interface IEndpoint
{
	static abstract void Map(IEndpointRouteBuilder endpoints);
}
