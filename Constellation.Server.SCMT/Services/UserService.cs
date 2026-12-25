// Constellation - IntelliStar data aggregation and affiliate management system
// Copyright (C) 2026 sudokoko/nekosrc. Licensed under AGPL-3.0.
// 
// Brought to you by the OwO Telecom Crew™. OGs of the TWC in the IND/BLI.
// 
// First came Azmo. Then there was Brick, and lo, it was Biatch. And now... Aria. The
// old texts spoke of a fourth, one whose name would fall soft as a hymn, and I spent
// years bracing for her. Nobody warned me she would be the one worth staying for.
// 
// inquiries@theweather.company

using Constellation.Core.Database;
using Constellation.Core.Database.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;

namespace Constellation.Server.SCMT.Services;

/// <summary>
///     Manages SCMT users and their passwords.
/// </summary>
/// <param name="factory">Creates database contexts.</param>
public sealed class UserService(IDbContextFactory<DatabaseContext> factory)
{
    /// <summary>
    ///     The initial password of the seeded administrator, which must be changed.
    /// </summary>
    public const string SeedPassword = "constellation";
    /// <summary>
    ///     The username of the seeded administrator.
    /// </summary>
    public const string SeedUsername = "admin";
    private static readonly PasswordHasher<User> Hasher = new();
    private static readonly string DummyHash = Hasher.HashPassword(new User(), Guid.NewGuid().ToString());

    /// <summary>
    ///     Raised when a user is created, updated or deleted.
    /// </summary>
    public event Action? Changed;

    /// <summary>
    ///     Checks a user's credentials and records the attempt.
    /// </summary>
    /// <param name="username">The username, ignoring case and surrounding whitespace.</param>
    /// <param name="password">The password.</param>
    /// <returns>The user on success, otherwise the error to show.</returns>
    /// <remarks>Five failed attempts lock the user out for five minutes.</remarks>
    public async Task<(User? User, string? Error)> AuthenticateAsync(string username, string password)
    {
        const string invalid = "Invalid username or password.";
        username = username.Trim().ToLowerInvariant();

        await using DatabaseContext db = await factory.CreateDbContextAsync();
        User? user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Username == username);
        if (user is null)
        {
            Hasher.VerifyHashedPassword(new User(), DummyHash, password);
            return (null, invalid);
        }

        if (user.IsLockedOut) return (null, "Too many failed attempts. Try again in a few minutes.");

        Guid id = user.Id;
        IQueryable<User> row = db.Users.Where(u => u.Id == id);
        PasswordVerificationResult result = Hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (result == PasswordVerificationResult.Failed)
        {
            DateTimeOffset? lockedUntil = DateTimeOffset.UtcNow + TimeSpan.FromMinutes(5);
            await row.ExecuteUpdateAsync(s => s.SetProperty(u => u.FailedLogins, u => u.FailedLogins + 1));
            await row.Where(u => u.FailedLogins >= 5)
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.FailedLogins, 0).SetProperty(u => u.LockedUntil, lockedUntil));
            return (null, invalid);
        }

        if (user.Disabled) return (null, "This account is disabled.");

        DateTimeOffset? unlocked = null, now = DateTimeOffset.UtcNow;
        await row.ExecuteUpdateAsync(s =>
        {
            s.SetProperty(u => u.FailedLogins, 0).SetProperty(u => u.LockedUntil, unlocked).SetProperty(u => u.LastLogin, now);
            if (result == PasswordVerificationResult.SuccessRehashNeeded)
                s.SetProperty(u => u.PasswordHash, Hasher.HashPassword(user, password));
        });
        return (user, null);
    }

    /// <summary>
    ///     Checks a user's password without recording the attempt.
    /// </summary>
    /// <param name="id">The user ID.</param>
    /// <param name="password">The password to check.</param>
    /// <returns><see langword="true" /> when the user exists and the password matches.</returns>
    public async Task<bool> CheckPasswordAsync(Guid id, string password) => await this.GetUserAsync(id) is { } user &&
                                                                            Hasher.VerifyHashedPassword(user, user.PasswordHash,
                                                                                password) !=
                                                                            PasswordVerificationResult.Failed;

    /// <summary>
    ///     Creates a user.
    /// </summary>
    /// <param name="username">The username, stored trimmed and in lowercase.</param>
    /// <param name="role">The user's role.</param>
    /// <param name="starIds">The Stars assigned to the user.</param>
    /// <param name="password">The initial password.</param>
    /// <param name="mustChangePassword">Whether the user must choose a new password.</param>
    /// <returns>A task that completes when the user is created.</returns>
    /// <exception cref="InvalidOperationException">The username is already taken.</exception>
    public async Task CreateUserAsync
        (string username, UserRole role, IReadOnlySet<Guid> starIds, string password, bool mustChangePassword = false)
    {
        User user = new()
        {
            Username           = username.Trim().ToLowerInvariant(),
            Role               = role,
            StarIds            = [.. starIds],
            MustChangePassword = mustChangePassword,
            PasswordHash       = Hasher.HashPassword(new User(), password),
        };

        await using (DatabaseContext db = await factory.CreateDbContextAsync())
        {
            if (await db.Users.AnyAsync(u => u.Username == user.Username))
                throw new InvalidOperationException($"The username {user.Username} is already taken.");

            db.Users.Add(user);
            await db.SaveChangesAsync();
        }

        this.Changed?.Invoke();
    }

    /// <summary>
    ///     Deletes a user.
    /// </summary>
    /// <param name="id">The user ID.</param>
    /// <returns>A task that completes when the user is deleted.</returns>
    public async Task DeleteUserAsync(Guid id)
    {
        await using (DatabaseContext db = await factory.CreateDbContextAsync())
        {
            await db.Users.Where(u => u.Id == id).ExecuteDeleteAsync();
        }

        this.Changed?.Invoke();
    }

    /// <summary>
    ///     Gets a user by ID.
    /// </summary>
    /// <param name="id">The user ID.</param>
    /// <returns>The user, or <see langword="null" /> when it does not exist.</returns>
    public async Task<User?> GetUserAsync(Guid id)
    {
        await using DatabaseContext db = await factory.CreateDbContextAsync();
        return await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
    }

    /// <summary>
    ///     Gets all users.
    /// </summary>
    /// <returns>The users, ordered by username.</returns>
    public async Task<IReadOnlyList<User>> GetUsersAsync()
    {
        await using DatabaseContext db = await factory.CreateDbContextAsync();
        return await db.Users.AsNoTracking().OrderBy(u => u.Username).ToListAsync();
    }

    /// <summary>
    ///     Creates the initial administrator when there are no users.
    /// </summary>
    /// <returns><see langword="true" /> when the administrator was created.</returns>
    public async Task<bool> SeedAsync()
    {
        await using (DatabaseContext db = await factory.CreateDbContextAsync())
        {
            if (await db.Users.AnyAsync()) return false;
        }

        await this.CreateUserAsync(SeedUsername, UserRole.Administrator, new HashSet<Guid>(), SeedPassword, true);
        return true;
    }

    /// <summary>
    ///     Sets a user's password, unlocks the user and ends existing logins.
    /// </summary>
    /// <param name="id">The user ID.</param>
    /// <param name="password">The new password.</param>
    /// <returns>A task that completes when the password is saved.</returns>
    /// <exception cref="KeyNotFoundException">The user does not exist.</exception>
    public Task SetPasswordAsync(Guid id, string password)
    {
        string hash = Hasher.HashPassword(new User(), password), stamp = NewStamp();
        DateTimeOffset? unlocked = null;
        return this.UpdateAsync(id, s => s.SetProperty(u => u.PasswordHash, hash)
            .SetProperty(u => u.MustChangePassword, false)
            .SetProperty(u => u.SecurityStamp, stamp)
            .SetProperty(u => u.FailedLogins, 0)
            .SetProperty(u => u.LockedUntil, unlocked));
    }

    /// <summary>
    ///     Updates a user's role, Stars and disabled state.
    /// </summary>
    /// <param name="id">The user ID.</param>
    /// <param name="role">The user's role.</param>
    /// <param name="starIds">The Stars assigned to the user.</param>
    /// <param name="disabled">Whether the user is disabled.</param>
    /// <returns>A task that completes when the user is saved.</returns>
    /// <exception cref="KeyNotFoundException">The user does not exist.</exception>
    /// <remarks>Changing the role or disabled state ends the user's existing logins.</remarks>
    public Task UpdateUserAsync(Guid id, UserRole role, IReadOnlySet<Guid> starIds, bool disabled)
    {
        Guid[] stars = [.. starIds];
        string stamp = NewStamp();
        return this.UpdateAsync(id, s => s.SetProperty(u => u.Role, role)
            .SetProperty(u => u.StarIds, stars)
            .SetProperty(u => u.Disabled, disabled)
            .SetProperty(u => u.SecurityStamp, u => u.Role != role || u.Disabled != disabled
                ? stamp
                : u.SecurityStamp));
    }

    private async Task UpdateAsync(Guid id, Action<UpdateSettersBuilder<User>> setters)
    {
        await using (DatabaseContext db = await factory.CreateDbContextAsync())
        {
            if (await db.Users.Where(u => u.Id == id).ExecuteUpdateAsync(setters) == 0)
                throw new KeyNotFoundException($"User {id} not found.");
        }

        this.Changed?.Invoke();
    }

    private static string NewStamp() => Guid.NewGuid().ToString("N");
}
