namespace WebApp.AspNetCore.Shared;

/// Describes the body of every error response in the OpenAPI document: the parts of
/// <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/> a client relies on.
/// <param name="Code">Why the use case failed. Missing when the request never got to one,
/// such as when it is malformed or there are too many; the status says enough then.</param>
/// <param name="Errors">What is wrong with which item of the request, by its path in the JSON,
/// e.g. <c>witnesses[0].name</c>. Missing when the reason is not about an item.</param>
public sealed record ApiProblemDetails(
	int Status,
	string? Code,
	IReadOnlyDictionary<string, string[]>? Errors
)
{
	public const string CodeKey = "code";

	public const string ErrorsKey = "errors";
}
