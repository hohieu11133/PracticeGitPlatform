var builder = WebApplication.CreateBuilder(args);

// Thêm dịch vụ YARP vào container và đọc cấu hình từ appsettings.json
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();

// Thêm Middleware của YARP vào pipeline
app.MapReverseProxy();

app.Run();