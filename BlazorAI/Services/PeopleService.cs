using BlazorAI.Data;
using BlazorAI.Entities;
using Microsoft.EntityFrameworkCore;

namespace BlazorAI.Services;

public class PeopleService : IPeopleService
{
    private readonly IDbContextFactory<ApplicationDbContext> _dbContextFactory;

    public PeopleService(IDbContextFactory<ApplicationDbContext> dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }
    public async Task<IEnumerable<Person>> GetAll()
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync();
        return await dbContext.People.ToListAsync();
    }
}