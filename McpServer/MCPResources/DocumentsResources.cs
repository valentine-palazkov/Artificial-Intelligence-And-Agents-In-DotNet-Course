using System.ComponentModel;
using ModelContextProtocol.Server;

namespace McpServer.MCPResources;

[McpServerResourceType]
public class DocumentsResources(IWebHostEnvironment env)
{
    [McpServerResource(
         UriTemplate = "documents://code-of-conduct",
         MimeType = "text/markdown"),
     Description("Code of conduct of the company in markdown format.")]
    public string CodeOfConduct()
    {
        var route = Path.Combine(env.ContentRootPath, "documents", "code-of-conduct.md");
        if(File.Exists(route))
        {
            return File.ReadAllText(route);
        }

        return "Document not found";
    }
}