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

using JetBrains.Annotations;

namespace Constellation.Core.Database.Entities;

/// <summary>
///     Access levels of a <see cref="User" />.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.Members)]
public enum UserRole
{
    /// <summary>
    ///     Can access only the assigned Stars.
    /// </summary>
    Operator,
    /// <summary>
    ///     Can access all Stars and administrative functions.
    /// </summary>
    Administrator,
}

/// <summary>
///     A user account.
/// </summary>
public sealed record User
{
    /// <summary>
    ///     Minimum password length in characters.
    /// </summary>
    public const int MinPasswordLength = 8;
    /// <summary>
    ///     Validation message for a new password that matches the current one.
    /// </summary>
    public const string SamePasswordError = "The new password must be different from the current one.";

    /// <summary>
    ///     Unique identifier of the user.
    /// </summary>
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>
    ///     Unique sign-in name, stored in lowercase.
    /// </summary>
    public string Username { get; init; } = "";

    /// <summary>
    ///     Access level of the user.
    /// </summary>
    public UserRole Role { get; init; }

    /// <summary>
    ///     Identifiers of the Stars an operator can access.
    /// </summary>
    public Guid[] StarIds { get; init; } = [];

    /// <summary>
    ///     Whether the account is blocked from signing in.
    /// </summary>
    public bool Disabled { get; init; }

    /// <summary>
    ///     Hash of the user's password.
    /// </summary>
    public string PasswordHash { get; init; } = "";

    /// <summary>
    ///     Whether the user must choose a new password before continuing.
    /// </summary>
    public bool MustChangePassword { get; init; }

    /// <summary>
    ///     Random value that invalidates existing sessions when it changes.
    /// </summary>
    public string SecurityStamp { get; init; } = Guid.NewGuid().ToString("N");

    /// <summary>
    ///     Number of consecutive failed sign-ins. Reset on success or lockout.
    /// </summary>
    public int FailedLogins { get; init; }

    /// <summary>
    ///     When the current or last lockout ends, or <see langword="null" /> when there is none.
    /// </summary>
    public DateTimeOffset? LockedUntil { get; init; }

    /// <summary>
    ///     When the user last signed in, or <see langword="null" /> if never.
    /// </summary>
    public DateTimeOffset? LastLogin { get; init; }

    /// <summary>
    ///     Whether the user is an administrator.
    /// </summary>
    public bool IsAdministrator => this.Role == UserRole.Administrator;

    /// <summary>
    ///     Whether the account is currently locked out.
    /// </summary>
    public bool IsLockedOut => this.LockedUntil > DateTimeOffset.UtcNow;

    /// <summary>
    ///     Determines whether the user can access a Star.
    /// </summary>
    /// <param name="starId">The identifier of the Star.</param>
    /// <returns><see langword="true" /> for administrators and for operators assigned to the Star.</returns>
    public bool CanAccess(Guid starId) => this.IsAdministrator || this.StarIds.Contains(starId);
}
