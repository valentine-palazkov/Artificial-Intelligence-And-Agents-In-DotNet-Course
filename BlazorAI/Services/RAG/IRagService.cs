namespace BlazorAI.Services.RAG;

public interface IRagService
{
    Task<List<string>> FindRelevantContext(string prompt, int top = 3, CancellationToken cancellationToken = default);
    
}