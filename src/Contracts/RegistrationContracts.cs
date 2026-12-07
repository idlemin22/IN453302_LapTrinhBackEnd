namespace EduHub.Api.Contracts;

public sealed record CreateRegistrationRequest(int MemberId);

public sealed record UpdateRegistrationStatusRequest(string Status);

public sealed record RegistrationResponse(
    int Id,
    int MemberId,
    int CourseId,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record CourseRegistrationItem(
    int Id,
    int CourseId,
    int MemberId,
    string MemberFullName,
    string MemberEmail,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
