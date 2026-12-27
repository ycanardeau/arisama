using System.Text.Json;
using System.Text.Json.Serialization;
using WebApp.AspNetCore.Shared;
using WebApp.CivilRegistration;
using WebApp.CivilRegistration.Orleans;
using WebApp.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.ConfigureHttpJsonOptions(options =>
{
	options.SerializerOptions.Converters.Add(
		new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)
	);
});

// Swashbuckle reads these options instead, to describe the enums as the strings above.
builder.Services.Configure<Microsoft.AspNetCore.Mvc.JsonOptions>(options =>
{
	options.JsonSerializerOptions.Converters.Add(
		new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)
	);
});

builder.Services.AddProblemDetails();

// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
	// https://github.com/domaindrivendev/Swashbuckle.AspNetCore/issues/1607#issuecomment-607170559
	// Nested types render with a '+' separator (e.g. NotebookEventDto+NoteCopiedEventDto),
	// which is invalid in an OpenAPI schema name; replace it with '.'.
	options.CustomSchemaIds(type => type.ToString().Replace('+', '.'));

	// https://github.com/domaindrivendev/Swashbuckle.AspNetCore/issues/2343#issuecomment-1061233608
	options.DescribeAllParametersInCamelCase();

	// https://github.com/domaindrivendev/Swashbuckle.AspNetCore/issues/2036
	options.SupportNonNullableReferenceTypes();
	options.NonNullableReferenceTypesAsRequired();

	// https://github.com/kimbell/Kiota.Testing/blob/c52a2bf282eae50da36b221f263cd239f8f9dbf7/Bob.Kiota.Web/Program.cs#L15
	options.UseAllOfForInheritance();
	options.UseOneOfForPolymorphism();

	options.ParameterFilter<StronglyTypedIdParameterFilter>();
	options.OperationFilter<ApiProblemOperationFilter>();
	options.DocumentFilter<ApiErrorCodeDocumentFilter>();

	options.SelectDiscriminatorNameUsing(type =>
	{
		// see if the code has been annotated
		var attribute = type.GetCustomAttributes(true)
			.OfType<JsonPolymorphicAttribute>()
			.FirstOrDefault();

		// if nothing has been found, use default name. This is the same for both STJ and Newtonsoft
		return attribute?.TypeDiscriminatorPropertyName ?? "$type";
	});
	options.SelectDiscriminatorValueUsing(type =>
	{
		// figures out the value of the discriminator
		if (type.BaseType is null)
		{
			return null;
		}

		var attribute = type
			.BaseType.GetCustomAttributes(true)
			.OfType<JsonDerivedTypeAttribute>()
			.FirstOrDefault(x => x.DerivedType == type);

		return attribute?.TypeDiscriminator?.ToString();
	});
});

StronglyTypedIdDataContractResolver.Decorate(builder.Services);

builder.AddFeature<CivilRegistrationFeature>();
builder.AddFeature<CivilRegistrationOrleansFeature>();

var app = builder.Build();

app.MapDefaultEndpoints();

// Gives a body to errors that only set a status, such as 404 for an unknown path.
app.UseStatusCodePages();

app.UseHttpsRedirection();

if (app.Environment.IsDevelopment())
{
	app.UseSwagger();
	app.UseSwaggerUI();
}

app.MapFeatures();

app.Run();
