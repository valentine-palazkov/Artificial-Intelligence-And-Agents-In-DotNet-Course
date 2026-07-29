using System.ComponentModel;
using BlazorAI.Entities;

namespace BlazorAI.Services;

[Description("Service to interact with people.")]
public interface IPeopleService
{
    [Description("Gets a list of all people")]
    Task<IEnumerable<Person>> GetAll();
}