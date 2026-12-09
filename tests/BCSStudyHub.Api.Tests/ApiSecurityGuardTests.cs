using System.Reflection;
using BCSStudyHub.Api.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BCSStudyHub.Api.Tests;

/// <summary>Guards that apply to every controller, so a new endpoint cannot be added open by accident.</summary>
public sealed class ApiSecurityGuardTests
{
    private static IEnumerable<Type> Controllers() =>
        typeof(PipelineOverviewController).Assembly.GetTypes().Where(type => type.IsClass && !type.IsAbstract && typeof(ControllerBase).IsAssignableFrom(type));

    private static string? Route(Type type) => type.GetCustomAttribute<RouteAttribute>()?.Template;

    [Fact]
    public void Every_admin_controller_requires_a_named_permission_policy_and_allows_no_anonymous_action()
    {
        var admin = Controllers().Where(type => Route(type)?.StartsWith("api/v1/admin", StringComparison.OrdinalIgnoreCase) == true).ToList();
        Assert.NotEmpty(admin);
        foreach (var type in admin)
        {
            Assert.True(type.GetCustomAttributes<AuthorizeAttribute>().Any(attribute => !string.IsNullOrEmpty(attribute.Policy)), $"{type.Name} has no policy.");
            Assert.False(type.GetCustomAttributes<AllowAnonymousAttribute>().Any(), $"{type.Name} allows anonymous access.");
            Assert.All(type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly),
                method => Assert.False(method.GetCustomAttributes<AllowAnonymousAttribute>().Any(), $"{type.Name}.{method.Name} allows anonymous access."));
        }
    }

    [Fact]
    public void The_private_content_pipeline_never_allows_anonymous_access()
    {
        // The platform is login-protected; only auth and public site settings may be anonymous.
        var anonymous = Controllers()
            .Where(type => type.GetCustomAttributes<AllowAnonymousAttribute>().Any() ||
                           type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Any(method => method.GetCustomAttributes<AllowAnonymousAttribute>().Any()))
            .Select(type => type.Name).ToList();
        var pipeline = new[]
        {
            nameof(PracticeDraftsController), nameof(PipelineOverviewController), nameof(AiClassificationController),
            nameof(BookAnalysisController), nameof(AdminStudyMaterialsController), nameof(ContentSourcesController),
        };
        Assert.Empty(anonymous.Intersect(pipeline));
    }

    [Fact]
    public void Ai_spending_endpoints_require_sources_manage()
    {
        foreach (var type in new[] { typeof(PracticeDraftsController), typeof(AiClassificationController) })
        {
            Assert.Contains(type.GetCustomAttributes<AuthorizeAttribute>(), attribute => attribute.Policy == "sources.manage");
        }
    }
}
