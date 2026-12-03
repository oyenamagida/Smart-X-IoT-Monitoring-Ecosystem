using SmartX.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Blazor Server
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();

var apiBaseUrl = builder.Configuration["SmartXApi:BaseUrl"]
    ?? "https://localhost:7001/";

builder.Services.AddHttpClient<ISensorApiClient, SensorApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
});

builder.Services.AddHttpClient<ITelemetryApiClient, TelemetryApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
});

// Part 2 typed clients (same base address, from configuration)
builder.Services.AddHttpClient<IDeviceApiClient, DeviceApiClient>(client => client.BaseAddress = new Uri(apiBaseUrl));
builder.Services.AddHttpClient<ICommandApiClient, CommandApiClient>(client => client.BaseAddress = new Uri(apiBaseUrl));
builder.Services.AddHttpClient<IInsightApiClient, InsightApiClient>(client => client.BaseAddress = new Uri(apiBaseUrl));

// Part 3 typed client (same base address as everything else)
builder.Services.AddHttpClient<IMeshApiClient, MeshApiClient>(client => client.BaseAddress = new Uri(apiBaseUrl));

builder.Services.Configure<LiveOptions>(builder.Configuration.GetSection(LiveOptions.SectionName));

// Scoped = one instance per Blazor circuit (per browser tab session). Both services live as long as the circuit, so
// they survive page navigation: ONE SignalR connection, ONE state container, disposed when the circuit ends.
builder.Services.AddScoped<ITelemetryHubService, TelemetryHubService>();
builder.Services.AddScoped<ILiveStateService, LiveStateService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

//app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

app.Run();
