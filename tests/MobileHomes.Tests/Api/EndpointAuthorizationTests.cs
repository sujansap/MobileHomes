using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using MobileHomes.Api;
using MobileHomes.Api.Demo;
using MobileHomes.Application.Users;

namespace MobileHomes.Tests.Api;

/// <summary>
/// Checks the authorization metadata of every endpoint, so a new endpoint without the
/// right policy fails here. Builds the real app; no database connection is opened.
/// </summary>
public class EndpointAuthorizationTests
{
    private static readonly IReadOnlyList<RouteEndpoint> Endpoints = BuildEndpoints(demo: false);

    private static List<RouteEndpoint> BuildEndpoints(bool demo)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
        builder.Configuration["ConnectionStrings:Default"] = "Host=unused;Database=unused";
        builder.Configuration["Demo:Enabled"] = demo ? "true" : "false";
        builder.AddMobileHomes();
        var app = builder.Build();
        app.UseMobileHomes();

        return ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(d => d.Endpoints)
            .OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText!.StartsWith("/api/", StringComparison.Ordinal))
            .ToList();
    }

    private static string Method(RouteEndpoint e) =>
        e.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Single();

    private static string Name(RouteEndpoint e) => $"{Method(e)} {e.RoutePattern.RawText}";

    private static IReadOnlyList<string?> PoliciesOf(RouteEndpoint e) =>
        e.Metadata.GetOrderedMetadata<IAuthorizeData>().Select(a => a.Policy).ToList();

    private static bool IsAnonymous(RouteEndpoint e) => e.Metadata.GetMetadata<IAllowAnonymous>() is not null;

    [Fact]
    public void Endpoints_were_found()
    {
        Assert.Contains(Endpoints, e => Name(e) == "GET /api/lots/");
        Assert.Contains(Endpoints, e => Name(e) == "POST /api/users/");
    }

    [Fact]
    public void Only_health_and_login_are_anonymous()
    {
        var anonymous = Endpoints.Where(IsAnonymous).Select(Name).Order();

        Assert.Equal(["GET /api/health", "POST /api/auth/login"], anonymous);
    }

    [Fact]
    public void Login_without_a_password_exists_only_in_the_demo()
    {
        var added = BuildEndpoints(demo: true).Select(Name).Except(Endpoints.Select(Name));

        Assert.Equal(["POST /api/auth/demo-login"], added);
        Assert.DoesNotContain(Endpoints, e => e.RoutePattern.RawText!.Contains("demo", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Account_changes_and_uploads_are_disabled_in_the_demo()
    {
        var expected = Endpoints.Where(e =>
            (e.RoutePattern.RawText!.StartsWith("/api/users", StringComparison.Ordinal) && Method(e) != "GET")
            || e.RoutePattern.RawText == "/api/auth/change-password"
            || e.RoutePattern.RawText!.StartsWith("/api/import", StringComparison.Ordinal)
            || Name(e) == "POST /api/lots/{number:int}/documents").Select(Name).Order();

        var disabled = Endpoints.Where(e => e.Metadata.GetMetadata<DisabledInDemo>() is not null).Select(Name).Order().ToList();

        Assert.Equal(9, disabled.Count);
        Assert.Equal(expected, disabled);
    }

    [Fact]
    public void Every_other_endpoint_has_exactly_one_policy()
    {
        var wrong = Endpoints
            .Where(e => !IsAnonymous(e))
            .Where(e => PoliciesOf(e) is not [{ Length: > 0 }])
            .Select(Name)
            .ToList();

        Assert.Empty(wrong);
    }

    [Fact]
    public void Lot_and_resident_reads_use_CanRead_and_changes_use_CanEdit()
    {
        var data = Endpoints.Where(e =>
            e.RoutePattern.RawText!.StartsWith("/api/lots", StringComparison.Ordinal)
            || e.RoutePattern.RawText!.StartsWith("/api/residents", StringComparison.Ordinal)).ToList();

        Assert.NotEmpty(data);
        Assert.All(data, e => Assert.Equal(
            Method(e) == "GET" ? Policies.CanRead : Policies.CanEdit,
            Assert.Single(PoliciesOf(e))));
    }

    [Theory]
    [InlineData("GET /api/notes/", Policies.CanRead)]
    [InlineData("GET /api/notes/{id:guid}", Policies.CanRead)]
    [InlineData("POST /api/notes/", Policies.CanWriteNotes)]
    [InlineData("PUT /api/notes/{id:guid}", Policies.CanWriteNotes)]
    [InlineData("POST /api/notes/{id:guid}/follow-ups", Policies.CanWriteNotes)]
    [InlineData("POST /api/notes/{id:guid}/void", Policies.CanEdit)]
    [InlineData("GET /api/note-categories/", Policies.CanRead)]
    [InlineData("POST /api/note-categories/", Policies.CanWriteNotes)]
    [InlineData("PUT /api/note-categories/{id:guid}", Policies.CanEdit)]
    public void Note_endpoints_use_the_planned_policy(string endpoint, string policy)
    {
        var e = Assert.Single(Endpoints, x => Name(x) == endpoint);

        Assert.Equal(policy, Assert.Single(PoliciesOf(e)));
    }

    [Fact]
    public void All_note_endpoints_are_covered()
    {
        var count = Endpoints.Count(e => e.RoutePattern.RawText!.StartsWith("/api/note", StringComparison.Ordinal));

        Assert.Equal(9, count);
    }

    [Theory]
    [InlineData("GET /api/lots/{number:int}/documents", Policies.CanRead)]
    [InlineData("POST /api/lots/{number:int}/documents", Policies.CanEdit)]
    [InlineData("GET /api/residents/{id:guid}/documents", Policies.CanRead)]
    [InlineData("GET /api/documents/{id:guid}/file", Policies.CanRead)]
    [InlineData("PUT /api/documents/{id:guid}", Policies.CanEdit)]
    [InlineData("DELETE /api/documents/{id:guid}", Policies.CanEdit)]
    [InlineData("GET /api/document-types/", Policies.CanRead)]
    [InlineData("POST /api/document-types/", Policies.CanEdit)]
    [InlineData("PUT /api/document-types/{id:guid}", Policies.CanEdit)]
    public void Document_endpoints_use_the_planned_policy(string endpoint, string policy)
    {
        var e = Assert.Single(Endpoints, x => Name(x) == endpoint);

        Assert.Equal(policy, Assert.Single(PoliciesOf(e)));
    }

    [Fact]
    public void Import_endpoints_use_CanEdit()
    {
        var import = Endpoints.Where(e => e.RoutePattern.RawText!.StartsWith("/api/import", StringComparison.Ordinal)).ToList();

        Assert.Equal(2, import.Count);
        Assert.All(import, e => Assert.Equal(Policies.CanEdit, Assert.Single(PoliciesOf(e))));
    }

    [Fact]
    public void All_document_endpoints_are_covered()
    {
        var count = Endpoints.Count(e =>
            e.RoutePattern.RawText!.Contains("/documents", StringComparison.Ordinal)
            || e.RoutePattern.RawText!.StartsWith("/api/document-types", StringComparison.Ordinal));

        Assert.Equal(9, count);
    }

    [Fact]
    public void User_management_uses_CanEdit()
    {
        var users = Endpoints.Where(e => e.RoutePattern.RawText!.StartsWith("/api/users", StringComparison.Ordinal)).ToList();

        Assert.Equal(6, users.Count);
        Assert.All(users, e => Assert.Equal(Policies.CanEdit, Assert.Single(PoliciesOf(e))));
    }

    [Fact]
    public void Auth_endpoints_only_need_a_login()
    {
        var auth = Endpoints
            .Where(e => e.RoutePattern.RawText!.StartsWith("/api/auth", StringComparison.Ordinal) && !IsAnonymous(e))
            .ToList();

        Assert.Equal(3, auth.Count);
        Assert.All(auth, e => Assert.Equal(Policies.LoggedIn, Assert.Single(PoliciesOf(e))));
    }
}
