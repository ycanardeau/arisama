using Swashbuckle.AspNetCore.SwaggerGen;

namespace WebApp.OpenApi;

/// <summary>
/// Describes a strongly typed ID in a body as the value it wraps, not as an object, so the
/// document matches the JSON. Everything else is left to <paramref name="inner"/>.
/// </summary>
internal sealed class StronglyTypedIdDataContractResolver(ISerializerDataContractResolver inner)
	: ISerializerDataContractResolver
{
	public DataContract GetDataContractForType(Type type)
	{
		return inner.GetDataContractForType(StronglyTypedIds.GetValueType(type) ?? type);
	}

	/// <summary>Wraps the resolver that <c>AddSwaggerGen</c> registered.</summary>
	public static void Decorate(IServiceCollection services)
	{
		var inner = services.Single(x => x.ServiceType == typeof(ISerializerDataContractResolver));

		services.Remove(inner);
		services.AddTransient<ISerializerDataContractResolver>(
			provider => new StronglyTypedIdDataContractResolver(
				(ISerializerDataContractResolver)inner.ImplementationFactory!(provider)
			)
		);
	}
}
