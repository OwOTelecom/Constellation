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

namespace Constellation.Server.Moon.Delivery;

/// <summary>
///     Provides access to the Stars that receive weather data.
/// </summary>
public interface IStarGateway
{
    /// <summary>
    ///     Delivers a data file to a Star.
    /// </summary>
    /// <param name="starId">The Star to deliver to.</param>
    /// <param name="fileName">The name of the file.</param>
    /// <param name="content">The content of the file.</param>
    /// <param name="priority">Whether to store the file as priority data.</param>
    /// <param name="cancellationToken">Cancels the delivery.</param>
    /// <returns>The error message, or <see langword="null" /> when the delivery succeeded.</returns>
    Task<string?> DeliverAsync(Guid starId, string fileName, byte[] content, bool priority, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets the Stars that should currently receive data.
    /// </summary>
    /// <returns>The Stars and their interests.</returns>
    Task<IReadOnlyList<StarTarget>> GetStarsAsync();
}
