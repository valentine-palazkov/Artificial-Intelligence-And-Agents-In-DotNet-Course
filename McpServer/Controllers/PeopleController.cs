using McpServer.Entities;
using McpServer.Services;
using Microsoft.AspNetCore.Mvc;

namespace McpServer.Controllers;

[ApiController]
[Route("api/people")]
public class PeopleController(IPeopleRepository peopleRepository) : ControllerBase
{
    [HttpGet]
    public List<Person> GetAll() => peopleRepository.GetAll();
}