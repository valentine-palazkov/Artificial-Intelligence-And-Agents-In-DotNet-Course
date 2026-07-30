namespace BlazorAI.Services.RAG;

public interface IRagService
{
    Task<List<string>> FindRelevantContext(string prompt, int top = 3, float minScore = 0.6f, CancellationToken cancellationToken = default);
    
}