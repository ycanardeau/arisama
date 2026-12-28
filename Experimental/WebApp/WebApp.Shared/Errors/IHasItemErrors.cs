namespace WebApp.Shared.Errors;

/// <summary>
/// A reason to fail that can be about items of the request. The error response then says what is
/// wrong with each, so a form can show it at the field.
/// </summary>
public interface IHasItemErrors
{
	/// <summary>
	/// By the item's path in the JSON, e.g. <c>witnesses[0].name</c>. Empty when the reason is
	/// not about an item.
	/// </summary>
	IReadOnlyDictionary<string, string[]> ItemErrors { get; }
}
