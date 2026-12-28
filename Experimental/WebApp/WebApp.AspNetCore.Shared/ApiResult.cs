using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Http.Metadata;
using WebApp.Shared.Errors;

namespace WebApp.AspNetCore.Shared;

/// Answers with a use case's response, or with the status and code of the reason it failed.
/// The types say which those can be, so they are also in the OpenAPI document.
public sealed class ApiResult<T, TError>(Result<T, TError> result)
	: IResult,
		IEndpointMetadataProvider
	where TError : notnull
{
	private static ProblemHttpResult Problem(TError error)
	{
		var reason = Reasons.GetReason(error);
		var extensions = new Dictionary<string, object?>
		{
			[ApiProblemDetails.CodeKey] = Reasons.GetCode(reason),
		};

		if (error is IHasItemErrors { ItemErrors: { Count: > 0 } itemErrors })
		{
			extensions[ApiProblemDetails.ErrorsKey] = itemErrors;
		}

		return TypedResults.Problem(statusCode: Reasons.GetStatus(reason), extensions: extensions);
	}

	public Task ExecuteAsync(HttpContext httpContext)
	{
		return result
			.Fold(onOk: value => (IResult)TypedResults.Ok(value), onError: error => Problem(error))
			.ExecuteAsync(httpContext);
	}

	public static void PopulateMetadata(MethodInfo method, EndpointBuilder builder)
	{
		builder.Metadata.Add(
			new ProducesResponseTypeMetadata(
				StatusCodes.Status200OK,
				typeof(T),
				["application/json"]
			)
		);
		builder.Metadata.Add(
			new ErrorCodesMetadata(
				Reasons.GetAll(typeof(TError)).ToLookup(Reasons.GetStatus, Reasons.GetCode)
			)
		);
	}
}

public static class ApiResultExtensions
{
	public static async Task<ApiResult<T, TError>> ToApiResult<T, TError>(
		this Task<Result<T, TError>> result
	)
		where TError : notnull
	{
		return new(await result);
	}
}
