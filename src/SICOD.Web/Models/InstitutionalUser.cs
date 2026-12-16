using SICOD.Shared.Constants;

namespace SICOD.Web.Models;

public sealed record InstitutionalUser(
    Guid Id,
    string DisplayName,
    string Cedula,
    bool IsActive,
    UserRole Role,
    string ProfileName,
    Guid? AreaId,
    string AreaName);
