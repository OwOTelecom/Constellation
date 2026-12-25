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
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Constellation.Core.Database;

/// <summary>
///     Creates a <see cref="DatabaseContext" /> for the Entity Framework design-time tools.
/// </summary>
[UsedImplicitly]
public class DatabaseContextFactory : IDesignTimeDbContextFactory<DatabaseContext>
{
    /// <inheritdoc />
    public DatabaseContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<DatabaseContext>()
        .UseNpgsql(new ConfigurationBuilder()
                       .AddEnvironmentVariables()
                       .AddCommandLine(args)
                       .Build()
                       .GetConnectionString("Default") ??
                   throw new InvalidOperationException("Database connection string is not configured."))
        .Options);
}
