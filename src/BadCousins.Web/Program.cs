using BadCousins.Application;
using BadCousins.Application.Gallery;
using BadCousins.Infrastructure;
using BadCousins.Web.Authentication;
using BadCousins.Web.Commands;
using BadCousins.Web.Endpoints;

var isSetPassword = args.FirstOrDefault() == SetPasswordCommand.Name;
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
builder.Services.AddPhotographerSignIn();

if (isSetPassword)
{
    // Database log lines would appear between the prompts.
    builder.Logging.ClearProviders();
}

var app = builder.Build();

if (isSetPassword)
{
    return await SetPasswordCommand.RunAsync(args, app.Services);
}

if (!app.Environment.IsDevelopment())
{
    // A new scope makes the error page check the sign-in cookie again instead of repeating a failed check.
    app.UseExceptionHandler(new ExceptionHandlerOptions
    {
        ExceptionHandlingPath = "/Error",
        CreateScopeForErrors = true
    });
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();
app.MapPictureEndpoints();
app.MapAccountEndpoints();

app.Run();
return 0;
