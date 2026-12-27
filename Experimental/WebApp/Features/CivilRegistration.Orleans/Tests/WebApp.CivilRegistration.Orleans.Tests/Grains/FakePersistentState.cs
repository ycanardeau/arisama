namespace WebApp.CivilRegistration.Orleans.Tests.Grains;

/// <summary>Keeps the state in memory. The grains don't write it yet.</summary>
internal sealed class FakePersistentState<T> : IPersistentState<T>
	where T : new()
{
	public T State { get; set; } = new();

	public string Etag => "";

	public bool RecordExists => false;

	public Task ClearStateAsync() => throw new NotSupportedException();

	public Task ReadStateAsync() => throw new NotSupportedException();

	public Task WriteStateAsync() => throw new NotSupportedException();
}
