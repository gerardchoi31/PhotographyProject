using System.Net;
using BadCousins.Web.Tests.Fakes;

namespace BadCousins.Web.Tests;

/// <summary>Uses the site like a browser that keeps cookies, but does not follow redirects.</summary>
internal sealed class Visitor(HttpClient client)
{
    public Task<HttpResponseMessage> GetAsync(string address) => client.GetAsync(address);

    public Task<HttpResponseMessage> SendAsync(HttpRequestMessage request) => client.SendAsync(request);

    /// <summary>Returns the page with its HTML encoding undone, or fails the test when there is none.</summary>
    public async Task<string> GetPageAsync(string address) => await ReadPageAsync(await GetAsync(address));

    /// <summary>Posts like a form on the page, with that page's antiforgery token.</summary>
    public Task<HttpResponseMessage> SubmitAsync(
        string page, string address, params (string Name, string Value)[] fields) =>
        PostAsync(address, [.. fields, (Html.AntiforgeryField, Html.GetAntiforgeryToken(page))]);

    public Task<HttpResponseMessage> PostAsync(string address, params (string Name, string Value)[] fields) =>
        client.PostAsync(
            address,
            new FormUrlEncodedContent(fields.Select(field => KeyValuePair.Create(field.Name, field.Value))));

    /// <summary>Fills in the sign-in form at the address.</summary>
    public async Task<HttpResponseMessage> SignInAsync(
        FakePhotographer photographer, string address = "/SignIn", string password = FakePhotographer.Password)
    {
        var page = await GetPageAsync(address);
        return await SubmitAsync(
            page, Html.GetFormAddress(page), ("Email", photographer.Email), ("Password", password));
    }

    public static async Task<string> ReadPageAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
    }

    public static void AssertRedirect(string expectedAddress, HttpResponseMessage response)
    {
        var site = response.RequestMessage!.RequestUri!;

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(new Uri(site, expectedAddress), new Uri(site, response.Headers.Location!));
    }

    public static void AssertSentToSignIn(string returnAddress, HttpResponseMessage response) =>
        AssertRedirect($"/SignIn?ReturnUrl={Uri.EscapeDataString(returnAddress)}", response);
}
