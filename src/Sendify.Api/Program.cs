using Sendify.Infrastructure;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);

WebApplication app = builder.Build();

app.Run();

/// <summary>
/// Entry point marker so later integration tests can host the API.
/// </summary>
public partial class Program
{
}
