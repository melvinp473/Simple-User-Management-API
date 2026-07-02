using Microsoft.AspNetCore.Mvc;
using UserManagementAPI.Models;
using UserManagementAPI.Repositories;

namespace UserManagementAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IUserRepository _userRepository;

    public UsersController(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    [HttpGet]
    public ActionResult<IEnumerable<User>> GetUsers()
    {
        var users = _userRepository.GetAll();

        return Ok(users);
    }

    [HttpGet("{id:int}")]
    public ActionResult<User> GetUser(int id)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                error = "User ID must be greater than 0."
            });
        }

        var user = _userRepository.GetById(id);

        if (user == null)
        {
            return NotFound(new
            {
                error = $"User with ID {id} was not found."
            });
        }

        return Ok(user);
    }

    [HttpPost]
    public ActionResult<User> CreateUser([FromBody] User user)
    {
        NormalizeUser(user);

        ModelState.Clear();

        if (!TryValidateModel(user))
        {
            return ValidationProblem(ModelState);
        }

        if (_userRepository.EmailExists(user.Email))
        {
            return Conflict(new
            {
                error = $"A user with the email '{user.Email}' already exists."
            });
        }

        var createdUser = _userRepository.Create(user);

        return CreatedAtAction(
            nameof(GetUser),
            new { id = createdUser.Id },
            createdUser
        );
    }

    [HttpPut("{id:int}")]
    public IActionResult UpdateUser(int id, [FromBody] User updatedUser)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                error = "User ID must be greater than 0."
            });
        }

        NormalizeUser(updatedUser);

        ModelState.Clear();

        if (!TryValidateModel(updatedUser))
        {
            return ValidationProblem(ModelState);
        }

        var existingUser = _userRepository.GetById(id);

        if (existingUser == null)
        {
            return NotFound(new
            {
                error = $"User with ID {id} was not found."
            });
        }

        if (_userRepository.EmailExists(updatedUser.Email, id))
        {
            return Conflict(new
            {
                error = $"Another user with the email '{updatedUser.Email}' already exists."
            });
        }

        _userRepository.Update(id, updatedUser);

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public IActionResult DeleteUser(int id)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                error = "User ID must be greater than 0."
            });
        }

        var deleted = _userRepository.Delete(id);

        if (!deleted)
        {
            return NotFound(new
            {
                error = $"User with ID {id} was not found."
            });
        }

        return NoContent();
    }

    private static void NormalizeUser(User user)
    {
        user.Name = user.Name.Trim();
        user.Email = user.Email.Trim().ToLowerInvariant();
    }
}
