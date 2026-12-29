namespace HRAEducationPortal.Models;

public sealed class SubmissionFile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudentTaskSubmissionId { get; set; }
    public StudentTaskSubmission? StudentTaskSubmission { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
}
