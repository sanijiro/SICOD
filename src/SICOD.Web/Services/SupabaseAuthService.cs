using Microsoft.Extensions.Options;
using SICOD.Shared.Constants;
using SICOD.Web.Configuration;
using SICOD.Web.Models;
using Supabase;
using Supabase.Gotrue.Exceptions;

namespace SICOD.Web.Services;

public sealed class SupabaseAuthService
{
    private readonly Client? _client;
    private readonly BrowserSessionPersistence _persistence;
    private bool _invitationAccepted;
    private bool _passwordRecoveryAccepted;

    public SupabaseAuthService(
        IServiceProvider services,
        IOptions<SicodOptions> options,
        BrowserSessionPersistence persistence)
    {
        _client = services.GetService<Client>();
        _persistence = persistence;
    }

    public event Action? Changed;

    public InstitutionalUser? CurrentUser { get; private set; }

    public string? LastError { get; private set; }

    public bool IsConfigured => _client is not null;

    public bool IsInitialized { get; private set; }

    public bool IsInvitationSessionReady => _invitationAccepted &&
                                            _client?.Auth.CurrentSession is not null &&
                                            _client.Auth.CurrentUser is not null;

    public bool IsPasswordRecoverySessionReady => _passwordRecoveryAccepted &&
                                                  _client?.Auth.CurrentSession is not null &&
                                                  _client.Auth.CurrentUser is not null;

    public AuthCallbackKind? LastCallbackKind { get; private set; }

    public async Task<bool> RequestPasswordResetAsync(string email, string redirectUrl)
    {
        LastError = null;
        if (_client is null)
        {
            LastError = "La aplicación todavía no tiene configurada la publishable key de Supabase.";
            NotifyChanged();
            return false;
        }

        try
        {
            await _client.Auth.ResetPasswordForEmail(
                new Supabase.Gotrue.ResetPasswordForEmailOptions(email.Trim())
                {
                    RedirectTo = redirectUrl
                });
            NotifyChanged();
            return true;
        }
        catch (HttpRequestException)
        {
            LastError = "No fue posible conectar con Supabase. Revise su conexión e inténtelo nuevamente.";
            NotifyChanged();
            return false;
        }
        catch (GotrueException)
        {
            LastError = "Supabase no pudo procesar la solicitud de recuperación. Inténtelo nuevamente más tarde.";
            NotifyChanged();
            return false;
        }
        catch (Exception exception)
        {
            LastError = ToUserMessage(exception);
            NotifyChanged();
            return false;
        }
    }

    public async Task<bool> AcceptAuthCallbackAsync(Uri callbackUri)
    {
        LastError = null;

        if (_client is null)
        {
            LastError = "La aplicación todavía no tiene configurada la publishable key de Supabase.";
            NotifyChanged();
            return false;
        }

        try
        {
            // Supabase Auth invitations use the implicit flow and return the session
            // in the URL fragment. The SDK parses and persists it without exposing it
            // to application logs.
            var session = await _client.Auth.GetSessionFromUrl(callbackUri, storeSession: true);
            if (session is null || _client.Auth.CurrentUser is null)
            {
                LastError = "El enlace de invitación no contiene una sesión válida.";
                NotifyChanged();
                return false;
            }

            LastCallbackKind = GetCallbackKind(callbackUri);
            _invitationAccepted = LastCallbackKind == AuthCallbackKind.Invite;
            _passwordRecoveryAccepted = LastCallbackKind == AuthCallbackKind.Recovery;
            NotifyChanged();
            return true;
        }
        catch (Exception exception)
        {
            LastError = ToUserMessage(exception);
            NotifyChanged();
            return false;
        }
    }

    public async Task<bool> CompleteInvitationAsync(string password)
    {
        LastError = null;

        if (_client?.Auth.CurrentSession is null || _client.Auth.CurrentUser is null)
        {
            LastError = "La invitación ya no está disponible. Solicite un nuevo enlace.";
            NotifyChanged();
            return false;
        }

        try
        {
            await _client.Auth.Update(new Supabase.Gotrue.UserAttributes { Password = password });
            await LoadInstitutionalUserAsync();
            _invitationAccepted = false;
            _passwordRecoveryAccepted = false;
            NotifyChanged();
            return true;
        }
        catch (Exception exception)
        {
            LastError = ToUserMessage(exception);
            NotifyChanged();
            return false;
        }
    }

    public async Task InitializeAsync()
    {
        if (IsInitialized)
        {
            return;
        }

        if (_client is null)
        {
            LastError = "La publishable key de Supabase todavía no está configurada.";
            IsInitialized = true;
            NotifyChanged();
            return;
        }

        try
        {
            _client.Auth.LoadSession();
            await _client.InitializeAsync();

            if (_client.Auth.CurrentUser is not null)
            {
                await LoadInstitutionalUserAsync();
            }
        }
        catch (Exception exception)
        {
            await ClearSessionAsync();
            LastError = ToUserMessage(exception);
        }

        IsInitialized = true;
        NotifyChanged();
    }

    public async Task<bool> SignInAsync(string email, string password)
    {
        LastError = null;

        if (_client is null)
        {
            LastError = "La aplicación todavía no tiene configurada la publishable key de Supabase.";
            NotifyChanged();
            return false;
        }

        try
        {
            var session = await _client.Auth.SignIn(email.Trim(), password);
            if (session is null || _client.Auth.CurrentUser is null)
            {
                LastError = "No fue posible iniciar la sesión.";
                return false;
            }

            await LoadInstitutionalUserAsync();
            NotifyChanged();
            return true;
        }
        catch (Exception exception)
        {
            await ClearSessionAsync();
            LastError = ToUserMessage(exception);
            NotifyChanged();
            return false;
        }
    }

    public async Task SignOutAsync()
    {
        try
        {
            if (_client is not null && _client.Auth.CurrentSession is not null)
            {
                await _client.Auth.SignOut();
            }
        }
        catch
        {
            // Always clear the local session even if the network is unavailable.
        }
        finally
        {
            await ClearSessionAsync();
            LastError = null;
            NotifyChanged();
        }
    }

    private async Task LoadInstitutionalUserAsync()
    {
        if (_client?.Auth.CurrentUser?.Id is not string authUserId || !Guid.TryParse(authUserId, out var authId))
        {
            throw new InvalidOperationException("La sesión de Supabase no contiene un identificador válido.");
        }

        var appUsers = await _client
            .From<AppUserModel>()
            .Where(user => user.AuthUserId == authId)
            .Get();
        var appUser = appUsers.Models.SingleOrDefault();

        if (appUser is null)
        {
            throw new InvalidOperationException("Su cuenta Auth no está asociada a un usuario institucional de SICOD.");
        }

        if (!appUser.IsActive)
        {
            throw new InvalidOperationException("Su usuario institucional de SICOD está inactivo.");
        }

        var profiles = await _client
            .From<ProfileModel>()
            .Where(profile => profile.Id == appUser.ProfileId)
            .Get();
        var profile = profiles.Models.SingleOrDefault();
        var role = profile?.Code.ToUpperInvariant() switch
        {
            "GENERATOR" => UserRole.Generator,
            "ADMIN" => UserRole.Administrator,
            _ => throw new InvalidOperationException("Su usuario no tiene un perfil válido para SICOD.")
        };

        Guid? areaId = null;
        var areaName = role == UserRole.Administrator ? "Todas las áreas" : "Sin área asignada";

        if (role == UserRole.Generator)
        {
            var assignments = await _client
                .From<UserAreaAssignmentModel>()
                .Where(assignment => assignment.UserId == appUser.Id)
                .Get();
            var assignment = assignments.Models.SingleOrDefault(item => item.ValidTo is null);

            if (assignment is null)
            {
                throw new InvalidOperationException("Su usuario no tiene un área institucional vigente.");
            }

            var areas = await _client
                .From<AreaModel>()
                .Where(area => area.Id == assignment.AreaId)
                .Get();
            var area = areas.Models.SingleOrDefault();

            if (area is null || !area.IsActive)
            {
                throw new InvalidOperationException("El área institucional vigente de su usuario no está disponible.");
            }

            areaId = area.Id;
            areaName = area.Name;
        }

        CurrentUser = new InstitutionalUser(
            appUser.Id,
            appUser.DisplayName,
            appUser.Cedula,
            appUser.IsActive,
            role,
            profile!.Name,
            areaId,
            areaName);
        LastError = null;
    }

    private Task ClearSessionAsync()
    {
        CurrentUser = null;
        _invitationAccepted = false;
        _passwordRecoveryAccepted = false;
        LastCallbackKind = null;
        _persistence.DestroySession();
        return Task.CompletedTask;
    }

    private static string ToUserMessage(Exception exception)
    {
        if (exception is GotrueException)
        {
            var message = exception.Message;
            if (message.Contains("expired", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("otp", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("token", StringComparison.OrdinalIgnoreCase))
            {
                return "El enlace de invitación venció o ya fue utilizado. Solicite que se reenvíe la invitación.";
            }

            return "El correo o la contraseña no son correctos.";
        }

        if (exception is HttpRequestException)
        {
            return "No fue posible conectar con Supabase. Revise su conexión e inténtelo nuevamente.";
        }

        return exception.Message.Contains("no está asociada", StringComparison.OrdinalIgnoreCase) ||
               exception.Message.Contains("inactivo", StringComparison.OrdinalIgnoreCase) ||
               exception.Message.Contains("perfil", StringComparison.OrdinalIgnoreCase) ||
               exception.Message.Contains("área", StringComparison.OrdinalIgnoreCase)
            ? exception.Message
            : "No fue posible completar el inicio de sesión. Inténtelo nuevamente.";
    }

    private static AuthCallbackKind GetCallbackKind(Uri callbackUri)
    {
        var type = callbackUri.Fragment.TrimStart('#')
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(part => part.Split('=', 2))
            .Where(parts => parts.Length == 2 && parts[0] == "type")
            .Select(parts => Uri.UnescapeDataString(parts[1]))
            .FirstOrDefault();

        return string.Equals(type, "recovery", StringComparison.OrdinalIgnoreCase)
            ? AuthCallbackKind.Recovery
            : AuthCallbackKind.Invite;
    }

    private void NotifyChanged() => Changed?.Invoke();
}

public enum AuthCallbackKind
{
    Invite,
    Recovery
}
