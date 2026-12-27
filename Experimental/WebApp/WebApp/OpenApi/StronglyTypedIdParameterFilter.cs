using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace WebApp.OpenApi;

/// <summary>
/// Describes a strongly typed ID in a route or query as the value it wraps. Minimal APIs
/// report every parsable type as a string.
/// </summary>
internal sealed class StronglyTypedIdParameterFilter : IParameterFilter
{
	public void Apply(IOpenApiParameter parameter, ParameterFilterContext context)
	{
		// A property when the parameter comes from an [AsParameters] record.
		var type = context.ParameterInfo?.ParameterType ?? context.PropertyInfo?.PropertyType;

		if (
			parameter is OpenApiParameter openApiParameter
			&& type is not null
			&& StronglyTypedIds.GetValueType(type) is Type valueType
		)
		{
			openApiParameter.Schema = context.SchemaGenerator.GenerateSchema(
				valueType,
				context.SchemaRepository
			);
		}
	}
}
