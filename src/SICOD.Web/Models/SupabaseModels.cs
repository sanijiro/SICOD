using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace SICOD.Web.Models;

[Table("app_users")]
public sealed class AppUserModel : BaseModel
{
    [PrimaryKey("id")]
    public Guid Id { get; set; }

    [Column("auth_user_id")]
    public Guid AuthUserId { get; set; }

    [Column("cedula")]
    public string Cedula { get; set; } = string.Empty;

    [Column("display_name")]
    public string DisplayName { get; set; } = string.Empty;

    [Column("profile_id")]
    public Guid ProfileId { get; set; }

    [Column("is_active")]
    public bool IsActive { get; set; }
}

[Table("profiles")]
public sealed class ProfileModel : BaseModel
{
    [PrimaryKey("id")]
    public Guid Id { get; set; }

    [Column("code")]
    public string Code { get; set; } = string.Empty;

    [Column("name")]
    public string Name { get; set; } = string.Empty;
}

[Table("user_area_assignments")]
public sealed class UserAreaAssignmentModel : BaseModel
{
    [PrimaryKey("id")]
    public Guid Id { get; set; }

    [Column("user_id")]
    public Guid UserId { get; set; }

    [Column("area_id")]
    public Guid AreaId { get; set; }

    [Column("valid_to")]
    public DateTime? ValidTo { get; set; }
}

[Table("areas")]
public sealed class AreaModel : BaseModel
{
    [PrimaryKey("id")]
    public Guid Id { get; set; }

    [Column("code")]
    public string Code { get; set; } = string.Empty;

    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [Column("is_active")]
    public bool IsActive { get; set; }
}

[Table("documents")]
public sealed class DocumentModel : BaseModel
{
    [PrimaryKey("id"), System.Text.Json.Serialization.JsonPropertyName("id")] public Guid Id { get; set; }
    [Column("number"), System.Text.Json.Serialization.JsonPropertyName("number")] public string Number { get; set; } = string.Empty;
    [Column("sequence_value"), System.Text.Json.Serialization.JsonPropertyName("sequence_value")] public long SequenceValue { get; set; }
    [Column("document_year"), System.Text.Json.Serialization.JsonPropertyName("document_year")] public short DocumentYear { get; set; }
    [Column("description"), System.Text.Json.Serialization.JsonPropertyName("description")] public string Description { get; set; } = string.Empty;
    [Column("area_id"), System.Text.Json.Serialization.JsonPropertyName("area_id")] public Guid AreaId { get; set; }
    [Column("created_by"), System.Text.Json.Serialization.JsonPropertyName("created_by")] public Guid CreatedBy { get; set; }
    [Column("status"), System.Text.Json.Serialization.JsonPropertyName("status")] public Guid StatusId { get; set; }
    [Column("created_at"), System.Text.Json.Serialization.JsonPropertyName("created_at")] public DateTime CreatedAt { get; set; }
}

[Table("document_statuses")]
public sealed class DocumentStatusModel : BaseModel
{
    [PrimaryKey("id")] public Guid Id { get; set; }
    [Column("code")] public string Code { get; set; } = string.Empty;
    [Column("name")] public string Name { get; set; } = string.Empty;
}

public sealed record DocumentListItem(Guid Id, string Number, string Description, string AreaName, string AuthorName, DateTime CreatedAt, string StatusName, bool IsInactive);
