using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using WebApp.Shared.Errors;

namespace WebApp.AspNetCore.Shared;

/// Reads the reasons to fail out of a use case's error type: either a single reason, or a
/// closed record with a case for each. A case can also hold another closed record, whose
/// reasons then count as its own, e.g. <c>Marriage(MarriageError Reason)</c>.
internal static class Reasons
{
	public static int GetStatus(Type reason)
	{
		return reason.GetCustomAttribute<StatusAttribute>()?.Status
			?? StatusCodes.Status422UnprocessableEntity;
	}

	public static string GetCode(Type reason)
	{
		return JsonNamingPolicy.CamelCase.ConvertName(reason.Name);
	}

	private static IEnumerable<Type> GetCases(Type error)
	{
		return error.GetNestedTypes().Where(x => x.IsSubclassOf(error));
	}

	private static PropertyInfo? GetInnerError(Type error)
	{
		return error
			.GetProperties()
			.SingleOrDefault(x => x.PropertyType.IsAbstract && GetCases(x.PropertyType).Any());
	}

	/// Every reason an error of this type can hold.
	public static IEnumerable<Type> GetAll(Type error)
	{
		return error.IsAbstract ? GetCases(error).SelectMany(GetAll)
			: GetInnerError(error) is { } inner ? GetAll(inner.PropertyType)
			: [error];
	}

	/// The type of the reason an error holds.
	public static Type GetReason(object error)
	{
		var type = error.GetType();

		return GetInnerError(type)?.GetValue(error) is { } inner ? GetReason(inner) : type;
	}
}
