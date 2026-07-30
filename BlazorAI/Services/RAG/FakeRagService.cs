using BlazorAI.DTOs;
using CommunityToolkit.VectorData.InMemory;
using Microsoft.Extensions.AI;

namespace BlazorAI.Services.RAG;

public class FakeRagService : IRagService
{
    private readonly DocumentsFromMemoryService _documentsFromMemoryService;
    private readonly IEmbeddingGenerator<string, Embedding<float>> _embeddingGenerator;
    private readonly InMemoryCollection<Guid, VectorDocumentFragment> _collection;
    private bool _initialized;

    public FakeRagService(DocumentsFromMemoryService documentsFromMemoryService,
        IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator,
        InMemoryVectorStore vectorStore)
    {
        _documentsFromMemoryService = documentsFromMemoryService;
        _embeddingGenerator = embeddingGenerator;
        
        _collection = vectorStore.GetCollection<Guid, VectorDocumentFragment>("documents");
    }
    public async Task<List<string>> FindRelevantContext(string prompt,
        int top = 3,
        float minScore = 0.6f,
        CancellationToken cancellationToken = default)
    {
        await Initialize(cancellationToken);
        
        var promptEmbedding = await _embeddingGenerator.GenerateVectorAsync(prompt, cancellationToken: cancellationToken);

        var results = new List<string>();
        
        await foreach(var result in _collection.SearchAsync(promptEmbedding, top: top, cancellationToken: cancellationToken))
        {
            if (result.Score < minScore)
            {
                continue;
            }
            
            results.Add($"""
                         Document: {result.Record.DocumentTitle}
                         Content: {result.Record.Text}
                         """);
        }

        return results;
    }
    
    private async Task Initialize(CancellationToken cancellationToken = default)
    {
        if(_initialized)
        {
            return;
        }
        
        await _collection.EnsureCollectionExistsAsync(cancellationToken);
        var documents = _documentsFromMemoryService.GetDocuments();

        foreach (Document document in documents)
        {
            var chunks = SplitIntoChucks(document.Content, maxCharacters: 220);

            foreach (string chunk in chunks)
            {
                var vector = await _embeddingGenerator.GenerateVectorAsync(chunk, cancellationToken: cancellationToken);
                
                var record = new VectorDocumentFragment
                {
                    Id = Guid.NewGuid(),
                    DocumentTitle = document.Title,
                    Text = chunk,
                    Embedding = vector
                };
                
                await _collection.UpsertAsync(record, cancellationToken);
            }
        }

        _initialized = true;
    }

    private static List<string> SplitIntoChucks(string text,
        int maxCharacters)
    {
        var paragraphs = text.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);

        var result = new List<string>();
        var current = string.Empty;

        foreach (var paragraph in paragraphs)
        {
            var candidate = string.IsNullOrWhiteSpace(current)
                ? paragraph
                : current + "\n" + paragraph;

            if (candidate.Length > maxCharacters)
            {
                if (!string.IsNullOrWhiteSpace(current))
                {
                    result.Add(current);
                }

                current = paragraph;
            }
            else
            {
                current = candidate;
            }
        }

        if (!string.IsNullOrWhiteSpace(current))
        {
            result.Add(current);
        }

        return result;
    }
}