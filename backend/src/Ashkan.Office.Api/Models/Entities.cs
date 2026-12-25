using Microsoft.AspNetCore.Identity;
namespace Ashkan.Office.Api.Models;
public sealed class AppUser : IdentityUser<Guid> {
    public string DisplayName { get; set; } = "";
    public string PersonnelCode { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public Guid? DepartmentId { get; set; }
    public Department? Department { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
public sealed class UserDepartmentMembership {
    public Guid UserId { get; set; }
    public AppUser? User { get; set; }
    public Guid DepartmentId { get; set; }
    public Department? Department { get; set; }
    public DateTime AddedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid? AddedById { get; set; }
}
public sealed class DepartmentUserRole {
    public Guid UserId { get; set; }
    public AppUser? User { get; set; }
    public Guid DepartmentId { get; set; }
    public Department? Department { get; set; }
    public string RoleName { get; set; } = "Member";
    public Guid AssignedById { get; set; }
    public DateTime AssignedAtUtc { get; set; } = DateTime.UtcNow;
}
public sealed class Department {
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public Guid? ParentId { get; set; }
    public Department? Parent { get; set; }
    public ICollection<Department> Children { get; set; } = [];
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
public sealed class OfficeLetter {
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Number { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Body { get; set; } = "";
    public LetterType Type { get; set; }
    public LetterStatus Status { get; set; } = LetterStatus.Draft;
    public LetterPriority Priority { get; set; } = LetterPriority.Normal;
    public string SenderName { get; set; } = "";
    public string? RecipientName { get; set; }
    public Guid CreatedById { get; set; }
    public AppUser? CreatedBy { get; set; }
    public Guid? AssignedToId { get; set; }
    public AppUser? AssignedTo { get; set; }
    public Guid? AssignedDepartmentId { get; set; }
    public Department? AssignedDepartment { get; set; }
    public ICollection<LetterAction> Actions { get; set; } = [];
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? DueAtUtc { get; set; }
}
public sealed class OfficeTask {
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public TaskState Status { get; set; } = TaskState.Todo;
    public int Progress { get; set; }
    public LetterPriority Priority { get; set; } = LetterPriority.Normal;
    public Guid? AssignedToId { get; set; }
    public AppUser? AssignedTo { get; set; }
    public Guid CreatedById { get; set; }
    public AppUser? CreatedBy { get; set; }
    public DateTime? DueAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
public sealed class RefreshToken {
    public Guid Id { get; set; } = Guid.NewGuid();
    public string TokenHash { get; set; } = "";
    public Guid UserId { get; set; }
    public AppUser? User { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
public sealed class AuditLog {
    public long Id { get; set; }
    public Guid? UserId { get; set; }
    public string Action { get; set; } = "";
    public string EntityName { get; set; } = "";
    public string? EntityId { get; set; }
    public string? IpAddress { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
public enum LetterType { Incoming, Outgoing, Internal }
public enum LetterStatus { Draft, Registered, InReview, Referred, Completed, Archived }
public enum LetterPriority { Low, Normal, High, Urgent }
public enum TaskState { Todo, InProgress, InReview, Done }

public sealed class LetterAction {
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LetterId { get; set; }
    public OfficeLetter? Letter { get; set; }
    public Guid ActorId { get; set; }
    public AppUser? Actor { get; set; }
    public string Action { get; set; } = "Created";
    public string? Note { get; set; }
    public Guid? TargetUserId { get; set; }
    public AppUser? TargetUser { get; set; }
    public Guid? TargetDepartmentId { get; set; }
    public Department? TargetDepartment { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class LetterAttachment {
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LetterId { get; set; }
    public OfficeLetter? Letter { get; set; }
    public Guid UploadedById { get; set; }
    public AppUser? UploadedBy { get; set; }
    public string OriginalFileName { get; set; } = "";
    public string StoredFileName { get; set; } = "";
    public string ContentType { get; set; } = "application/octet-stream";
    public long SizeBytes { get; set; }
    public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class OfficeNotification {
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public AppUser? User { get; set; }
    public string Title { get; set; } = "";
    public string Message { get; set; } = "";
    public string Category { get; set; } = "General";
    public string? EntityId { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAtUtc { get; set; }
}

public sealed class LetterApprovalStep {
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LetterId { get; set; }
    public OfficeLetter? Letter { get; set; }
    public int Sequence { get; set; }
    public string Mode { get; set; } = "Sequential";
    public int RequiredApprovals { get; set; } = 1;
    public Guid ApproverId { get; set; }
    public AppUser? Approver { get; set; }
    public string Decision { get; set; } = "Pending";
    public string? Comment { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? DecidedAtUtc { get; set; }
}

public sealed class ApprovalWorkflowTemplate {
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OwnerId { get; set; }
    public AppUser? Owner { get; set; }
    public string Name { get; set; } = "";
    public string ApproverIdsJson { get; set; } = "[]";
    public string WorkflowStagesJson { get; set; } = "[]";
    public string? Note { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ApprovalWorkflowTemplateVersion {
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TemplateId { get; set; }
    public int VersionNumber { get; set; }
    public string Name { get; set; } = "";
    public string ApproverIdsJson { get; set; } = "[]";
    public string WorkflowStagesJson { get; set; } = "[]";
    public string? Note { get; set; }
    public Guid ChangedById { get; set; }
    public string ChangeType { get; set; } = "Updated";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
