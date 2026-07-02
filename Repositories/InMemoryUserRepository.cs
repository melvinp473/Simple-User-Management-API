using System.Collections.Concurrent;
using UserManagementAPI.Models;

namespace UserManagementAPI.Repositories;

public class InMemoryUserRepository : IUserRepository
{
    private readonly ConcurrentDictionary<int, User> _users = new(
        new[]
        {
            new KeyValuePair<int, User>(
                1,
                new User
                {
                    Id = 1,
                    Name = "Bill Bloggs",
                    Email = "bill.bloggs@example.com"
                }
            )
        }
    );

    private int _nextId = 1;

    public IEnumerable<User> GetAll()
    {
        return _users.Values.OrderBy(user => user.Id);
    }

    public User? GetById(int id)
    {
        _users.TryGetValue(id, out var user);
        return user;
    }

    public User Create(User user)
    {
        var newId = Interlocked.Increment(ref _nextId);

        user.Id = newId;

        if (!_users.TryAdd(user.Id, user))
        {
            throw new InvalidOperationException("Unable to create user.");
        }

        return user;
    }

    public bool Update(int id, User updatedUser)
    {
        if (!_users.TryGetValue(id, out var existingUser))
        {
            return false;
        }

        existingUser.Name = updatedUser.Name;
        existingUser.Email = updatedUser.Email;

        _users[id] = existingUser;

        return true;
    }

    public bool Delete(int id)
    {
        return _users.TryRemove(id, out _);
    }

    public bool EmailExists(string email, int? currentUserId = null)
    {
        return _users.Values.Any(user =>
            user.Email.Equals(email, StringComparison.OrdinalIgnoreCase)
            && (!currentUserId.HasValue || user.Id != currentUserId.Value)
        );
    }
}
