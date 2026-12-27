namespace WebApp.AspNetCore.Shared;

/// Describes the body of every error response in the OpenAPI document: the parts of
/// <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/> a client relies on.
/// <param name="Code">Why the use case failed. Missing when the request never got to one,
/// such as when it is malformed or there are too many; the status says enough then.</param>
public sealed record ApiProblemDetails(int Status, string? Code)
{
	public const string CodeKey = "code";
}
