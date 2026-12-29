using System.Globalization;
using BadCousins.Application;
using BadCousins.Application.Booking;
using BadCousins.Application.Emails;
using BadCousins.Application.Gallery;
using BadCousins.Infrastructure;
using BadCousins.Web.Authentication;
using BadCousins.Web.Commands;
using BadCousins.Web.Endpoints;
using BadCousins.Web.Limits;
using BadCousins.Web.Links;
using Microsoft.AspNetCore.Localization;

var isSetPassword = args.FirstOrDefault() == SetPasswordCommand.Name;
var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("PhotographyProject")
    ?? throw new InvalidOperationException("Connection string 'PhotographyProject' is not configured.");

builder.Services.AddRazorPages();
builder.Services.AddOptions<GalleryOptions>()
    .BindConfiguration(GalleryOptions.SectionName)
    .Validate(o => o.ExcludedPhotographerId > 0, "Gallery:ExcludedPhotographerId must be set.")
    .ValidateOnStart();
builder.Services.AddOptions<BookingOptions>()
    .BindConfiguration(BookingOptions.SectionName)
    .Validate(o => o.ReservationFee > 0, "Booking:ReservationFee must be set.")
    .ValidateOnStart();
builder.Services.AddOptions<EmailOptions>()
    .BindConfiguration(EmailOptions.SectionName)
    .Validate(
        o => o.IsEmpty || o.IsComplete,
        "Email:Host, Email:UserName, Email:Password and Email:FromAddress must all be set, or none of them.")
    .Validate(
        o => o.Port is > 0 and <= 65535 and not 465,
        "Email:Port must be from 1 to 65535 and not 465, which is not supported. Most mail servers use 587.")
    .Validate(
        o => !o.IsComplete || EmailAddress.IsValid(o.FromAddress), "Email:FromAddress must be one plain email address.")
    .Validate(
        o => !string.IsNullOrWhiteSpace(o.FromName) && !o.FromName.Any(char.IsControl),
        "Email:FromName must be one line of text.")
    .ValidateOnStart();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);
builder.Services.AddPhotographerSignIn();
builder.Services.AddSingleton<LinkTokens>();
builder.Services.AddSingleton<BookingLimit>();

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

// The site is in English whatever the server's culture is. Forms are read in the request's culture, and some
// calendars count years differently. With no providers, a visitor's browser, address or cookie can't change it.
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(CultureInfo.InvariantCulture),
    RequestCultureProviders = []
});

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
