using System.ComponentModel.DataAnnotations;
using Ashkan.Office.Api.Models;
namespace Ashkan.Office.Api.Contracts;
public sealed record LoginRequest([Required, EmailAddress] string Email, [Required] string Password);
public sealed record RefreshRequest([Required] string RefreshToken);
public sealed record AuthResponse(string AccessToken, string RefreshToken, DateTime ExpiresAtUtc, UserDto User);
public sealed record UserDto(Guid Id, string Email, string DisplayName, string PersonnelCode, string[] Roles, Guid? DepartmentId);
public sealed record CreateUserRequest([Required, EmailAddress] string Email, [Required, MinLength(10)] string Password,
    [Required, MaxLength(120)] string DisplayName, [Required, MaxLength(30)] string PersonnelCode, Guid? DepartmentId, string Role = "Employee");
public sealed record UpdateUserRequest([Required, MaxLength(120)] string DisplayName, Guid? DepartmentId, string Role = "Employee");
public sealed record UserDepartmentsRequest(Guid[] DepartmentIds);
public sealed record ResetUserPasswordRequest([Required, MinLength(10)] string NewPassword);
public sealed record CreateDepartmentRequest([Required, MaxLength(30)] string Code, [Required, MaxLength(120)] string Name, Guid? ParentId);
public sealed record CreateLetterRequest([Required, MaxLength(300)] string Subject, string? Body, LetterType Type,
    LetterPriority Priority, string? RecipientName, Guid? AssignedToId, DateTime? DueAtUtc);
public sealed record UpdateLetterStatusRequest(LetterStatus Status);
public sealed record ReferLetterRequest(Guid? TargetUserId, Guid? TargetDepartmentId, [MaxLength(2000)] string? Note);
public sealed record LetterActionRequest([Required, MaxLength(2000)] string Note);
public sealed record CreateTaskRequest([Required, MaxLength(250)] string Title, string? Description,
    LetterPriority Priority, Guid? AssignedToId, DateTime? DueAtUtc);
public sealed record UpdateTaskRequest(TaskState Status, int Progress);
public sealed record LetterDto(Guid Id, string Number, string Subject, LetterType Type, LetterStatus Status,
    LetterPriority Priority, string SenderName, string? RecipientName, string CreatedByName, string? AssignedToName, DateTime CreatedAtUtc, DateTime? DueAtUtc, string? Body = null, string? AssignedDepartmentName = null);
public sealed record TaskDto(Guid Id, string Title, string? Description, TaskState Status, int Progress,
    LetterPriority Priority, string? AssignedToName, DateTime? DueAtUtc, DateTime CreatedAtUtc);
