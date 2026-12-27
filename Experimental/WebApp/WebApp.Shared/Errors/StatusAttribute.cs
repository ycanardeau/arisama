namespace WebApp.Shared.Errors;

/// <summary>
/// The HTTP status of a reason to fail. A reason without it is a 422: the request was
/// understood, but can't be carried out.
/// </summary>
/// <remarks>
/// A reason is a record, and its name is the <c>code</c> of the error response, e.g.
/// <c>SameIndividual</c> is <c>sameIndividual</c>. A use case lists the reasons it can fail for as the
/// cases of its <c>Error</c>.
/// </remarks>
[AttributeUsage(AttributeTargets.Class)]
public sealed class StatusAttribute(int status) : Attribute
{
	public int Status { get; } = status;
}
