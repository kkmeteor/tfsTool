using MudBlazor.Services;
using TfsTool.Core.Services;
using TfsTool.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();
builder.Services.AddMudServices();

// 添加文件日志
builder.Logging.AddProvider(new FileLoggerProvider("TfsTool"));

// Register HTTP Client for TFS API Service
builder.Services.AddHttpClient<ITfsApiClient, TfsApiClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["TfsApiServiceUrl"] ?? "http://localhost:9000/");
    client.Timeout = TimeSpan.FromMinutes(5);
});
builder.Services.AddHttpClient("TfsApiService", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["TfsApiServiceUrl"] ?? "http://localhost:9000/");
    client.Timeout = TimeSpan.FromMinutes(5);
});

// Register TFS Services (now using HTTP API)
builder.Services.AddScoped<ITfsComparisonService, TfsComparisonServiceProxy>();
builder.Services.AddScoped<ITfsMergeService, TfsMergeServiceProxy>();
builder.Services.AddScoped<IChangesetStatusService, ChangesetStatusServiceProxy>();
builder.Services.AddScoped<INotificationService, DingdingTalkService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

app.Run();
