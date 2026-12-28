var builder = DistributedApplication.CreateBuilder(args);

var webAppDb = builder
	.AddPostgres("postgres")
	.WithDataVolume()
	.WithPgAdmin()
	.AddDatabase("DefaultConnection", "WebApp");

var civilRegistrationMigrationService = builder
	.AddProject<Projects.WebApp_CivilRegistration_MigrationService>(
		"webapp-civilregistration-migrationservice"
	)
	.WithReference(webAppDb)
	.WaitFor(webAppDb);

var webApp = builder
	.AddProject<Projects.WebApp>("webapp")
	.WithReference(webAppDb)
	.WaitForCompletion(civilRegistrationMigrationService);

// Vite reads its port and the address of the API from the environment (vite.config.ts).
builder
	.AddJavaScriptApp(
		name: "frontend",
		appDirectory: "../frontend/packages/webapp",
		runScriptName: "dev"
	)
	.WithPnpm()
	.WithHttpEndpoint(env: "PORT")
	.WithExternalHttpEndpoints()
	.WithReference(webApp)
	.WaitFor(webApp);

builder.Build().Run();
