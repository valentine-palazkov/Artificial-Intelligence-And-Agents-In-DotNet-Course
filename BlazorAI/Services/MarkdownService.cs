using Ganss.Xss;
using Markdig;
using Microsoft.AspNetCore.Components;

namespace BlazorAI.Services;

public class MarkdownService
{
    private readonly MarkdownPipeline _pipeline;
    private readonly HtmlSanitizer _sanitizer;

    public MarkdownService()
    {
        // Configure Markdig extensions (Tables, Task Lists, Auto links, etc.)
        _pipeline = new MarkdownPipelineBuilder()
            .UseAdvancedExtensions()
            .Build();

        // Configure HTML Sanitizer to prevent XSS attacks
        _sanitizer = new HtmlSanitizer();
        
        // Optional: Allow specific extra HTML tags or CSS classes if needed
        _sanitizer.AllowedAttributes.Add("class");
    }

    /// <summary>
    /// Converts Markdown to sanitized MarkupString for safe Blazor rendering.
    /// </summary>
    public MarkupString ToHtml(string? markdownText)
    {
        if (string.IsNullOrWhiteSpace(markdownText))
            return new MarkupString(string.Empty);

        // 1. Convert Markdown -> HTML
        string rawHtml = Markdown.ToHtml(markdownText, _pipeline);

        // 2. Sanitize HTML -> Safe HTML
        string safeHtml = _sanitizer.Sanitize(rawHtml);

        // 3. Return as MarkupString so Blazor renders raw HTML instead of escaping it
        return new MarkupString(safeHtml);
    }
}