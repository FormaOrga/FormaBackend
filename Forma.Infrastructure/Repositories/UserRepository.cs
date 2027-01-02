using Forma.Domain.Entities;
using Forma.Domain.Exceptions;
using Forma.Domain.Interfaces;
using Forma.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Forma.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly FormaDbContext _context;

    public UserRepository(FormaDbContext context) => _context = context;

    public async Task<User?> GetByIdAsync(Guid id)
    {
        return await _context.Users.FindAsync(id);
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        var normalizedEmail = NormalizeEmail(email);
        return await _context.Users
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail);
    }

    public async Task<bool> EmailExistsAsync(string email)
    {
        var normalizedEmail = NormalizeEmail(email);
        return await _context.Users
            .AnyAsync(u => u.Email == normalizedEmail);
    }

    public async Task AddAsync(User user)
    {
        user.Email = NormalizeEmail(user.Email);
        await _context.Users.AddAsync(user);
    }

    public async Task SaveChangesAsync()
    {
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // The unique index IX_Users_Email rejected a concurrent registration with the same email.
            _context.ChangeTracker.Clear();
            throw new DuplicateEntityException("A user with this email already exists.", ex);
        }
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
