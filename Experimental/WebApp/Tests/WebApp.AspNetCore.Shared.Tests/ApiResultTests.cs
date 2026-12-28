using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.DependencyInjection;
using WebApp.Shared.Errors;

namespace WebApp.AspNetCore.Shared.Tests;

public class ApiResultTests
{
	private closed record Inner
	{
		[Status(409)]
		public sealed record Conflict : Inner;

		public sealed record NoStatus : Inner;
	}

	private closed record Outer
	{
		public sealed record Wrapped(Inner Reason) : Outer;

		[Status(404)]
		public sealed record Missing : Outer;
	}

	[Status(400)]
	private sealed record InvalidItems(IReadOnlyDictionary<string, string[]> ItemErrors)
		: IHasItemErrors;

	private static async Task<(int Status, JsonElement Body)> ExecuteAsync<TError>(
		Result<string, TError> result
	)
		where TError : notnull
	{
		using var body = new MemoryStream();
		await using var services = new ServiceCollection().AddLogging().BuildServiceProvider();
		var httpContext = new DefaultHttpContext
		{
			RequestServices = services,
			Response = { Body = body },
		};

		var apiResult = await Task.FromResult(result).ToApiResult();
		await apiResult.ExecuteAsync(httpContext);

		using var json = JsonDocument.Parse(body.ToArray());

		return (httpContext.Response.StatusCode, json.RootElement.Clone());
	}

	private static async Task<(int Status, string? Code)> ExecuteErrorAsync<TError>(TError error)
		where TError : notnull
	{
		var (status, body) = await ExecuteAsync<TError>(error);
		return (status, body.GetProperty(ApiProblemDetails.CodeKey).GetString());
	}

	private static ILookup<int, string> GetCodes<TError>()
		where TError : notnull
	{
		var builder = new RouteEndpointBuilder(null, RoutePatternFactory.Parse("/"), 0);

		ApiResult<string, TError>.PopulateMetadata(((Delegate)(() => { })).Method, builder);

		return builder.Metadata.OfType<ErrorCodesMetadata>().Single().CodesByStatus;
	}

	[Fact]
	public async Task ExecuteAsync_WithValue_Answers200WithTheValue()
	{
		var (status, body) = await ExecuteAsync<NotFound>("value");

		status.Should().Be(200);
		body.GetString().Should().Be("value");
	}

	[Fact]
	public async Task ExecuteAsync_WithItemErrors_AnswersThemByItem()
	{
		var (status, body) = await ExecuteAsync<InvalidItems>(
			new InvalidItems(
				new Dictionary<string, string[]> { ["witnesses[0].name"] = ["Required."] }
			)
		);

		status.Should().Be(400);
		body.GetProperty(ApiProblemDetails.CodeKey).GetString().Should().Be("invalidItems");
		body.GetProperty(ApiProblemDetails.ErrorsKey)
			.GetProperty("witnesses[0].name")[0]
			.GetString()
			.Should()
			.Be("Required.");
	}

	[Fact]
	public async Task ExecuteAsync_WithoutItemErrors_LeavesThemOut()
	{
		var (_, body) = await ExecuteAsync<InvalidItems>(
			new InvalidItems(new Dictionary<string, string[]>())
		);

		body.TryGetProperty(ApiProblemDetails.ErrorsKey, out _).Should().BeFalse();
	}

	[Fact]
	public async Task ExecuteAsync_WithASingleReason_AnswersItsStatusAndCode()
	{
		(await ExecuteErrorAsync(new NotFound())).Should().Be((404, "notFound"));
	}

	[Fact]
	public async Task ExecuteAsync_WithACase_AnswersTheStatusAndCodeOfTheCase()
	{
		(await ExecuteErrorAsync<Outer>(new Outer.Missing())).Should().Be((404, "missing"));
	}

	[Fact]
	public async Task ExecuteAsync_WithAReasonWithoutStatus_Answers422()
	{
		(await ExecuteErrorAsync<Inner>(new Inner.NoStatus())).Should().Be((422, "noStatus"));
	}

	[Fact]
	public async Task ExecuteAsync_WithAWrappedReason_AnswersTheInnerReason()
	{
		(await ExecuteErrorAsync<Outer>(new Outer.Wrapped(new Inner.Conflict())))
			.Should()
			.Be((409, "conflict"));
	}

	[Fact]
	public void PopulateMetadata_WithASingleReason_ListsIt()
	{
		var codes = GetCodes<NotFound>();

		codes.Should().ContainSingle();
		codes[404].Should().Equal("notFound");
	}

	[Fact]
	public void PopulateMetadata_WithCases_ListsEveryReasonByStatus()
	{
		var codes = GetCodes<Outer>();

		codes.Should().HaveCount(3);
		codes[404].Should().Equal("missing");
		codes[409].Should().Equal("conflict");
		codes[422].Should().Equal("noStatus");
	}
}
