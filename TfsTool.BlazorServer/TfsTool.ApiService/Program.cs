using TfsTool.ApiService.Services;

var builder = WebApplication.CreateBuilder(args);

// 添加控制器
builder.Services.AddControllers()
    .AddNewtonsoftJson();

// CORS：允许所有来源
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// 配置 TfsService 地址
var tfsServiceUrl = builder.Configuration["TfsServiceUrl"] ?? "http://localhost:9001/";
builder.Services.AddHttpClient("TfsService", client =>
{
    client.BaseAddress = new Uri(tfsServiceUrl);
    client.Timeout = TimeSpan.FromMinutes(10);
});

// 注册服务
builder.Services.AddScoped<TfsApiProxyService>();
builder.Services.AddScoped<ChangesetStatusService>();

var app = builder.Build();

// 配置中间件
app.UseCors();
app.MapControllers();

// 启动应用
var port = builder.Configuration["Port"] ?? "9000";
app.Run($"http://0.0.0.0:{port}");
