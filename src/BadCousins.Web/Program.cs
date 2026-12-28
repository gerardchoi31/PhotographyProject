using BadCousins.Application;
using BadCousins.Application.Gallery;
using BadCousins.Infrastructure;
using BadCousins.Web.Endpoints;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("PhotographyProject")
    ?? throw new InvalidOperationException("Connection string 'PhotographyProject' is not configured.");

builder.Services.AddRazorPages();
builder.Services.AddOptions<GalleryOptions>()
    .BindConfiguration(GalleryOptions.SectionName)
    .Validate(o => o.ExcludedPhotographerId > 0, "Gallery:ExcludedPhotographerId must be set.")
    .ValidateOnStart();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();
app.MapPictureEndpoints();

app.Run();
