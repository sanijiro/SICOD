using System.Text.Json;
using Microsoft.JSInterop;
using Supabase.Gotrue;
using Supabase.Gotrue.Interfaces;

namespace SICOD.Web.Services;

public sealed class BrowserSessionPersistence : IGotrueSessionPersistence<Session>
{
    private const string StorageKey = "sicod.supabase.session";
    private readonly IJSRuntime _js;

    public BrowserSessionPersistence(IJSRuntime js) => _js = js;

    public void SaveSession(Session session)
    {
        try
        {
            GetBrowserJs().InvokeVoid("localStorage.setItem", StorageKey, JsonSerializer.Serialize(session));
        }
        catch (JSException)
        {
            // Session persistence is best effort; the SDK still keeps the active session in memory.
        }
    }

    public Session? LoadSession()
    {
        try
        {
            var json = GetBrowserJs().Invoke<string?>("localStorage.getItem", StorageKey);
            return string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<Session>(json);
        }
        catch (JSException)
        {
            return null;
        }
        catch (JsonException)
        {
            DestroySession();
            return null;
        }
    }

    public void DestroySession()
    {
        try
        {
            GetBrowserJs().InvokeVoid("localStorage.removeItem", StorageKey);
        }
        catch (JSException)
        {
        }
    }

    private IJSInProcessRuntime GetBrowserJs() =>
        _js as IJSInProcessRuntime
        ?? throw new InvalidOperationException("La persistencia de sesión requiere un navegador.");
}
