using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using WebApp.AspNetCore.Shared;

namespace WebApp.CivilRegistration.Orleans.Tests;

public class CivilRegistrationOrleansFeatureTests
{
	// Building the endpoints fails if a handler is not registered.
	[Fact]
	public async Task MapFeatures_MapsEverySlice()
	{
		var builder = WebApplication.CreateBuilder();
		builder.AddFeature<CivilRegistrationOrleansFeature>();
		await using var app = builder.Build();

		app.MapFeatures();

		((IEndpointRouteBuilder)app)
			.DataSources.SelectMany(x => x.Endpoints)
			.OfType<RouteEndpoint>()
			.Select(x =>
				$"{x.Metadata.GetRequiredMetadata<HttpMethodMetadata>().HttpMethods.Single()} {x.RoutePattern.RawText}"
			)
			.Should()
			.BeEquivalentTo(
				"POST /orleans/civil-registration/people",
				"GET /orleans/civil-registration/people",
				"GET /orleans/civil-registration/people/{id}",
				"GET /orleans/civil-registration/people/{id}/marital-status",
				"POST /orleans/civil-registration/marriage-certificates"
			);
	}
}
