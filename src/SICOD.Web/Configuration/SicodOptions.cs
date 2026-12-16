namespace SICOD.Web.Configuration;

public sealed class SicodOptions
{
    // The public configuration contract is Supabase:Url. SupabaseUrl is retained
    // as a compatibility alias for older local configuration files.
    public string Url { get; init; } = string.Empty;
    public string SupabaseUrl { get; init; } = string.Empty;
    public string PublishableKey { get; init; } = string.Empty;

    public string ResolvedUrl => !string.IsNullOrWhiteSpace(Url) ? Url : SupabaseUrl;
}
