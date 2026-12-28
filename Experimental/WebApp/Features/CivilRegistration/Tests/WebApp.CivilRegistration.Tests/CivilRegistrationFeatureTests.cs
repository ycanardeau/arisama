using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using WebApp.AspNetCore.Shared;

namespace WebApp.CivilRegistration.Tests;

public class CivilRegistrationFeatureTests
{
	// Building the endpoints fails if a handler is not registered.
	[Fact]
	public async Task MapFeatures_MapsEverySlice()
	{
		var builder = WebApplication.CreateBuilder();
		builder.AddFeature<CivilRegistrationFeature>();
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
				"POST /civil-registration/people",
				"GET /civil-registration/people",
				"GET /civil-registration/people/{id}",
				"GET /civil-registration/people/{id}/events",
				"GET /civil-registration/people/{id}/marital-status",
				"POST /civil-registration/marriage-certificates",
				"POST /civil-registration/divorce-certificates",
				"POST /civil-registration/death-certificates"
			);
	}
}
