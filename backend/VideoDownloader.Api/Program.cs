using VideoDownloader.Api.Services;
using VideoDownloader.Api.Tools;

const string viteCorsPolicy = "ViteDevelopment";

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddCors(options =>
{
    options.AddPolicy(viteCorsPolicy, policy =>
    {
        policy
            .WithOrigins("http://localhost:5173")
            .WithMethods("POST", "OPTIONS")
            .WithHeaders("Content-Type")
            .WithExposedHeaders("Content-Disposition");
    });
});

builder.Services.AddSingleton<VideoUrlValidator>();
builder.Services.AddSingleton<FfmpegService>();
builder.Services.AddSingleton<YtDlpService>();
builder.Services.AddScoped<VideoService>();
builder.Services.AddScoped<DownloadService>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseCors(viteCorsPolicy);
}
else
{
    app.UseHttpsRedirection();
}

app.MapControllers();

app.Run();
