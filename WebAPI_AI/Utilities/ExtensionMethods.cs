using Microsoft.Extensions.AI;
using System.Text.Json;
using WebAPI_AI.DTOs;
using WebAPI_AI.Entities;

namespace WebAPI_AI.Utilities;

public static class ExtensionMethods
{
    public static PendingApprovalDTO ToDto(this ChatApprovalRequest request)
    {
        return new PendingApprovalDTO
        {
            ToolName = request.ToolName,
            Arguments = JsonSerializer.Deserialize<Dictionary<string, object?>>(request.ArgumentsJson, AIJsonUtilities.DefaultOptions) ?? [],
        };
    }
}
