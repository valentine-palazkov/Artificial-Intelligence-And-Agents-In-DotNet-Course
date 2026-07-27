using Microsoft.Extensions.AI;

namespace BlazorAI.DTOs;

public class ApprovalRequestUi
{
    public ToolApprovalRequestContent ApprovalRequest { get; init; } = null!;
    public string ToolName { get; init; } = null!;
    public Dictionary<string, object?> Arguments { get; init; } = null!;
}