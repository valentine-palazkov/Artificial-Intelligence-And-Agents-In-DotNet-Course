using McpServer.Entities;

namespace McpServer.Services;

public interface IPeopleRepository
{
    bool UpdateActive(int id, bool active);
    Person? GetById(int id);
    List<Person> GetAll();
}