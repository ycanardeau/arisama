using System.Collections.Immutable;
using WebApp.CivilRegistration.Domain.MarriageCertificates.Errors;
using WebApp.CivilRegistration.Domain.People.Entities;
using WebApp.CivilRegistration.Domain.People.ValueObjects;

namespace WebApp.CivilRegistration;

/// <param name="Item">Its path in the JSON of the request.</param>
internal sealed record InvalidItem(string Item, string Message);

internal static class ItemErrors
{
	public static readonly IReadOnlyDictionary<string, string[]> None = ImmutableDictionary<
		string,
		string[]
	>.Empty;

	public static IReadOnlyDictionary<string, string[]> From(params IEnumerable<InvalidItem> items)
	{
		return items
			.GroupBy(x => x.Item)
			.ToDictionary(x => x.Key, x => x.Select(y => y.Message).ToArray());
	}

	public static IReadOnlyDictionary<string, string[]> NotEnoughWitnesses(int required)
	{
		return From(new InvalidItem("witnessIds", $"At least {required} witnesses are required."));
	}

	public static IReadOnlyDictionary<string, string[]> IneligibleWitnesses(
		IEnumerable<IneligibleWitness> witnesses
	)
	{
		return From(
			witnesses.Select(x => new InvalidItem(
				$"witnessIds[{x.Index}]",
				x.Problem.Match(
					OneOfTheCouple: () => "One of the couple cannot be a witness.",
					AlreadyAWitness: () => "Already a witness.",
					Deceased: () => "A deceased person cannot be a witness.",
					Minor: () => $"A witness must be {Person.AdultAge.Value} or older."
				)
			))
		);
	}
}

/// <summary>
/// Reads the items of a request into what a command takes, where nothing can be missing. It goes
/// on after the first problem, so a form can show them all at once; the values read are only
/// used, by <see cref="ToResult"/>, when there was none.
/// </summary>
internal sealed class RequestItems
{
	public const int MaxTextLength = 200;

	private readonly List<InvalidItem> _invalidItems = [];

	private T Fail<T>(string item, string message)
	{
		_invalidItems.Add(new InvalidItem(item, message));
		return default!;
	}

	public T Required<T>(string item, T? value)
		where T : struct
	{
		return value ?? Fail<T>(item, "Required.");
	}

	public string Text(string item, string? value)
	{
		return value?.Trim() switch
		{
			null or "" => Fail<string>(item, "Required."),
			{ Length: > MaxTextLength } => Fail<string>(
				item,
				$"Must be at most {MaxTextLength} characters."
			),
			var text => text,
		};
	}

	public Age Age(string item, Age? value)
	{
		return value?.Value < 0 ? Fail<Age>(item, "Cannot be negative.") : Required(item, value);
	}

	/// <summary>Null after a problem. JSON can also hold a number that is none of them.</summary>
	public T? Choice<T>(string item, T? value)
		where T : struct, Enum
	{
		return value is null ? Fail<T?>(item, "Required.")
			: !Enum.IsDefined(value.Value) ? Fail<T?>(item, "Not one of the choices.")
			: value;
	}

	public ImmutableArray<T> RequiredEach<T>(string item, T?[]? values)
		where T : struct
	{
		return values is null
			? Fail<ImmutableArray<T>>(item, "Required.")
			: [.. values.Select((x, i) => Required($"{item}[{i}]", x))];
	}

	public void Absent(string item, object? value, string message)
	{
		if (value is not null)
		{
			Fail<object>(item, message);
		}
	}

	public void Unique<T>(IEnumerable<T> values, Func<T, string> getItem)
	{
		foreach (var group in values.GroupBy(getItem).Where(x => x.Count() > 1))
		{
			Fail<T>(group.Key, "Given more than once.");
		}
	}

	public Result<T, TError> ToResult<T, TError>(
		Func<T> create,
		Func<ImmutableArray<InvalidItem>, TError> toError
	)
	{
		return _invalidItems.Count == 0 ? create() : toError([.. _invalidItems]);
	}
}
