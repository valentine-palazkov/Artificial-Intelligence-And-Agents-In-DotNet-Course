using McpServer.Entities;

namespace McpServer.Services;

public class PeopleRepositoryInMemory : IPeopleRepository
{
    private readonly List<Person> _people = new();

    public PeopleRepositoryInMemory()
    {
        _people.AddRange(new[]
        {
            new Person { Id = 1, Name = "Alice", Email = "alice@example.com", Active = true },
            new Person { Id = 2, Name = "Bob", Email = "bob@example.com", Active = true },
            new Person { Id = 3, Name = "Charlie", Email = "charlie@example.com", Active = false }
        });
    }
    public bool UpdateActive(int id, bool active)
    {
        var person = _people.FirstOrDefault(p => p.Id == id);
        if (person == null)
        {
            return false;
        }
        person.Active = active;
        return true;
    }

    public Person? GetById(int id)
    {
        return _people.FirstOrDefault(p => p.Id == id);
    }

    public List<Person> GetAll()
    {
        return _people;
    }
}