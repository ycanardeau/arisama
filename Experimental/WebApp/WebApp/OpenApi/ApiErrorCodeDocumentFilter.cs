using System.Text.Json.Nodes;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using WebApp.AspNetCore.Shared;

namespace WebApp.OpenApi;

/// <summary>
/// Lists the codes of every endpoint as one enum, so a generated client knows every one.
/// </summary>
internal sealed class ApiErrorCodeDocumentFilter : IDocumentFilter
{
	private const string SchemaId = "WebApp.AspNetCore.Shared.ApiErrorCode";

	public void Apply(OpenApiDocument document, DocumentFilterContext context)
	{
		var codes = context
			.ApiDescriptions.SelectMany(x =>
				x.ActionDescriptor.EndpointMetadata.OfType<ErrorCodesMetadata>()
			)
			.SelectMany(x => x.CodesByStatus)
			.SelectMany(x => x)
			.Distinct()
			.Order(StringComparer.Ordinal);

		var schemas = context.SchemaRepository.Schemas;

		schemas[SchemaId] = new OpenApiSchema
		{
			Type = JsonSchemaType.String,
			Enum = [.. codes.Select(x => (JsonNode)x)],
		};

		var problem = schemas[typeof(ApiProblemDetails).ToString()];
		problem.Properties![ApiProblemDetails.CodeKey] = new OpenApiSchemaReference(
			SchemaId,
			document
		);
	}
}
