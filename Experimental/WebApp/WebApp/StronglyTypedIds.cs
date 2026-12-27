using System.CodeDom.Compiler;
using System.Reflection;

namespace WebApp;

internal static class StronglyTypedIds
{
	/// <summary>
	/// The type a strongly typed ID wraps, which is also how it is written in JSON and in a URL,
	/// or null when <paramref name="type"/> is not one. A nullable ID counts as the ID.
	/// </summary>
	public static Type? GetValueType(Type type)
	{
		type = Nullable.GetUnderlyingType(type) ?? type;

		return type.GetCustomAttribute<GeneratedCodeAttribute>()?.Tool == "StronglyTypedId"
			? type.GetProperty("Value")?.PropertyType
			: null;
	}
}
