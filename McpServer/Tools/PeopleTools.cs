using System.ComponentModel;
using McpServer.DTOs;
using McpServer.Entities;
using McpServer.Services;
using ModelContextProtocol.Server;

namespace McpServer.Tools;

[McpServerToolType]
public class PeopleTools(IPeopleRepository peopleRepository)
{
    [McpServerTool, Description("Gets the list of all registered people.")]
    public List<Person> GetAll()
    {
        return peopleRepository.GetAll();
    }

    [McpServerTool, Description("Gets a person by their identifier.")]
    public Person? GetById([Description("Unique identifier of the person.")] int id)
    {
        return peopleRepository.GetById(id);
    }

    [McpServerTool, Description("Activates or deactivates a person based on their identifier")]
    public OperationResultDto UpdateActive([Description("Unique identifier of the person.")] int id,
        [Description("Indicates whether the person will be active (true) or inactive (false).")] bool isActive)
    {
        var updated = peopleRepository.UpdateActive(id, isActive);
        var updateMessage = updated
            ? "The update was completed successfully"
            : $"Could not update the person with id {id}. Please verify that the person exists.";

        return new OperationResultDto(updated, updateMessage);
    }
}