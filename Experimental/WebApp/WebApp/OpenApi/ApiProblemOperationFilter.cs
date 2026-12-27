using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using WebApp.AspNetCore.Shared;

namespace WebApp.OpenApi;

/// <summary>
/// Documents every operation's error responses: each status its use case can fail with and the
/// codes that go with it, then <see cref="ApiProblemDetails"/> for the errors any request can
/// get, such as for being malformed.
/// </summary>
internal sealed class ApiProblemOperationFilter : IOperationFilter
{
	private static OpenApiResponse CreateResponse(
		string description,
		OperationFilterContext context
	)
	{
		return new OpenApiResponse
		{
			Description = description,
			Content = new Dictionary<string, OpenApiMediaType>
			{
				["application/problem+json"] = new OpenApiMediaType()
				{
					Schema = context.SchemaGenerator.GenerateSchema(
						typeof(ApiProblemDetails),
						context.SchemaRepository
					),
				},
			},
		};
	}

	public void Apply(OpenApiOperation operation, OperationFilterContext context)
	{
		operation.Responses ??= [];

		foreach (
			var codes in context
				.ApiDescription.ActionDescriptor.EndpointMetadata.OfType<ErrorCodesMetadata>()
				.SelectMany(x => x.CodesByStatus)
				.OrderBy(x => x.Key)
		)
		{
			operation.Responses[$"{codes.Key}"] = CreateResponse(string.Join(", ", codes), context);
		}

		operation.Responses["default"] = CreateResponse("Error", context);
	}
}
