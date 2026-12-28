using System.Security.Cryptography;
using BadCousins.Application.Gallery;
using BadCousins.Web.Links;
using Microsoft.Net.Http.Headers;

namespace BadCousins.Web.Endpoints;

internal static class PictureEndpoints
{
    public static void MapPictureEndpoints(this IEndpointRouteBuilder routes) =>
        routes.MapGet("/pictures/{token}", GetPictureAsync);

    private static async Task<IResult> GetPictureAsync(
        string token,
        LinkTokens links,
        IGalleryService gallery,
        HttpResponse response,
        CancellationToken cancellationToken)
    {
        if (links.Read(LinkKind.Picture, token) is not { } id)
        {
            return Results.NotFound();
        }

        var image = await gallery.GetImageAsync(id, cancellationToken);
        if (image is null)
        {
            return Results.NotFound();
        }

        // Browsers keep a copy but check the ETag, so a replaced image shows up straight away.
        response.Headers.CacheControl = "no-cache";
        response.Headers.XContentTypeOptions = "nosniff";
        var etag = new EntityTagHeaderValue($"\"{Convert.ToHexString(SHA256.HashData(image.Content))}\"");

        return Results.File(image.Content, image.ContentType, entityTag: etag);
    }
}
