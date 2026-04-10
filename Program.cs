var builder = WebApplication.CreateBuilder(args);

// Đọc URL Main Server: ưu tiên env var (Render), fallback về appsettings.json
var mainServerUrl = Environment.GetEnvironmentVariable("MAIN_SERVER_URL")
                   ?? builder.Configuration["ReverseProxy:MainServerUrl"]
                   ?? throw new InvalidOperationException("Không tìm thấy MAIN_SERVER_URL.");

// Ghi đè URL vào config YARP
builder.Configuration["ReverseProxy:Clusters:main-cluster:Destinations:destination1:Address"]
    = mainServerUrl;

// Đăng ký YARP
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .ConfigureHttpClient((_, handler) =>
    {
        // Chỉ bỏ qua SSL validation ở môi trường Development
        if (builder.Environment.IsDevelopment())
        {
            handler.SslOptions.RemoteCertificateValidationCallback = (_, _, _, _) => true;
        }
    });

// CORS — cho phép frontend gọi qua Gateway
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader());
});

var app = builder.Build();

app.UseCors("AllowAll");

// Health check endpoint — Render dùng để kiểm tra service còn sống không
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }));

app.MapReverseProxy();

app.Run();