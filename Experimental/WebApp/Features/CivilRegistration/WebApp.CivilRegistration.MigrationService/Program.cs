using WebApp.CivilRegistration.Infrastructure;
using WebApp.CivilRegistration.MigrationService;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddHostedService<Worker>();

CivilRegistrationInfrastructure.AddInfrastructure(builder);

var host = builder.Build();
host.Run();
