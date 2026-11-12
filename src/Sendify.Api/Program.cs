using Sendify.Api.Hosting;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.AddSendifyApi();

WebApplication app = builder.Build();

await app.UseSendifyApiAsync();

app.Run();

/// <summary>
/// Entry point marker so integration tests can host the API.
/// </summary>
public partial class Program
{
}
