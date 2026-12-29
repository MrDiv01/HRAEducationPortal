namespace HRAEducationPortal.Models;

public sealed class AssignmentSubmissionFile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AssignmentTaskSubmissionId { get; set; }
    public AssignmentTaskSubmission? AssignmentTaskSubmission { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
}
