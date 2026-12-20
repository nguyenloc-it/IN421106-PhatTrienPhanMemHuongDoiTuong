using EduHub.Domain.Entities;
using Microsoft.AspNetCore.Authorization;

namespace EduHub.API.Security;

/// <summary>Tên các Authorization Policy và cách định nghĩa chúng.</summary>
public static class Policies
{
    public const string AdminOnly = "AdminOnly";
    public const string CanIssueQr = "CanIssueQr";

    public static void Configure(AuthorizationOptions options)
    {
        // TODO 3.4: policy AdminOnly = chỉ người có role Admin (p.RequireRole)
        options.AddPolicy(AdminOnly, p => p.RequireRole(Roles.Admin));

        // TODO 3.5: policy CanIssueQr = role Admin HOẶC có claim permission = qr.issue (p.RequireAssertion)
        options.AddPolicy(CanIssueQr, p => p.RequireAssertion(ctx =>
            ctx.User.IsInRole(Roles.Admin) || ctx.User.HasClaim("permission", "qr.issue")));
    }
}