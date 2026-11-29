using BlockStore;
using BlockStore.App;
using BlockStore.Plugins.Messages;
using BlockStore.Web.Api;
using BlockStore.Web.Components;
using BlockStore.Web.Components.Blocks;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(Environment.GetEnvironmentVariable("BLOCKSTORE_URL") ?? "http://127.0.0.1:7790");
builder.Services.AddBlockStore();
builder.Services.AddSingleton<BlockViews>();
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.DefaultIgnoreCondition = Json.Options.DefaultIgnoreCondition;
    o.SerializerOptions.WriteIndented = true;
});
builder.Services.AddRazorComponents();

var app = builder.Build();
await DemoSeed.RunAsync(app.Services.GetRequiredService<ISender>());
app.UseStaticFiles();
app.UseAntiforgery();
app.MapStoreApi();
app.MapRazorComponents<App>();
app.Run();

public partial class Program;
