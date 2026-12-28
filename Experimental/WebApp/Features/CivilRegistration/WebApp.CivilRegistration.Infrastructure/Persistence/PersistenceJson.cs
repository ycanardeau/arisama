using System.Text.Json;
using System.Text.Json.Serialization;
using WebApp.CivilRegistration.Domain.People.ValueObjects;

namespace WebApp.CivilRegistration.Infrastructure.Persistence;

/// <summary>How statuses and events are written in their jsonb columns.</summary>
internal static class PersistenceJson
{
	private sealed class GenderConverter : JsonConverter<Gender>
	{
		public override Gender Read(
			ref Utf8JsonReader reader,
			Type typeToConvert,
			JsonSerializerOptions options
		)
		{
			return GenderCode.Parse(reader.GetString());
		}

		public override void Write(
			Utf8JsonWriter writer,
			Gender value,
			JsonSerializerOptions options
		)
		{
			writer.WriteStringValue(GenderCode.From(value));
		}
	}

	private static readonly JsonSerializerOptions s_options = new()
	{
		// jsonb does not keep the order of the keys, so $type can come after others.
		AllowOutOfOrderMetadataProperties = true,
		RespectNullableAnnotations = true,
		RespectRequiredConstructorParameters = true,
		Converters = { new GenderConverter(), new JsonStringEnumConverter() },
	};

	public static string Serialize<T>(T value)
	{
		return JsonSerializer.Serialize(value, s_options);
	}

	/// <summary>The same JSON as <see cref="Serialize"/>, to be put in another.</summary>
	public static JsonElement SerializeToElement<T>(T value)
	{
		return JsonSerializer.SerializeToElement(value, s_options);
	}

	public static T Deserialize<T>(string json)
		where T : class
	{
		return JsonSerializer.Deserialize<T>(json, s_options)
			?? throw new JsonException($"The {typeof(T).Name} is null.");
	}
}
