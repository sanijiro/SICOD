using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using SICOD.Shared.Constants;

namespace SICOD.Web.Services;

public sealed class SupabaseAuthenticationStateProvider : AuthenticationStateProvider, IDisposable
{
    private readonly SupabaseAuthService _auth;

    public SupabaseAuthenticationStateProvider(SupabaseAuthService auth)
    {
        _auth = auth;
        _auth.Changed += OnAuthChanged;
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var user = _auth.CurrentUser;
        if (user is null)
        {
            return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));
        }

        var identity = new ClaimsIdentity(
            new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.DisplayName),
                new Claim(ClaimTypes.Role, user.Role == UserRole.Generator ? "Generator" : "Administrator")
            },
            authenticationType: "Supabase");

        return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(identity)));
    }

    private void OnAuthChanged() =>
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());

    public void Dispose() => _auth.Changed -= OnAuthChanged;
}
