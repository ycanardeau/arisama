using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace WebApp.AspNetCore.Shared;

public static class FeatureExtensions
{
	private sealed record FeatureRegistration(Action<IEndpointRouteBuilder> MapEndpoints);

	public static IHostApplicationBuilder AddFeature<TFeature>(this IHostApplicationBuilder builder)
		where TFeature : IFeature
	{
		TFeature.AddServices(builder);
		builder.Services.AddSingleton(new FeatureRegistration(TFeature.MapEndpoints));
		return builder;
	}

	public static IEndpointRouteBuilder MapFeatures(this IEndpointRouteBuilder endpoints)
	{
		foreach (var feature in endpoints.ServiceProvider.GetServices<FeatureRegistration>())
		{
			feature.MapEndpoints(endpoints);
		}

		return endpoints;
	}
}
