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

using Microsoft.AspNetCore.Components.Forms;

namespace Constellation.Server.SCMT.Components;

/// <summary>
///     Helpers for browser file uploads.
/// </summary>
public static class Uploads
{
    /// <summary>
    ///     Copies an upload to a temporary file that is deleted when closed.
    /// </summary>
    /// <param name="file">The uploaded file.</param>
    /// <param name="maxSize">The largest accepted size, in bytes.</param>
    /// <returns>The temporary file, positioned at the start.</returns>
    public static async Task<FileStream> BufferAsync(IBrowserFile file, long maxSize)
    {
        FileStream buffer = new(Path.GetTempFileName(), FileMode.Open, FileAccess.ReadWrite, FileShare.None, 81920,
            FileOptions.DeleteOnClose | FileOptions.Asynchronous);
        try
        {
            await using (Stream upload = file.OpenReadStream(maxSize))
            {
                await upload.CopyToAsync(buffer);
            }
            buffer.Position = 0;
            return buffer;
        }
        catch
        {
            await buffer.DisposeAsync();
            throw;
        }
    }

    /// <summary>
    ///     Gets the error message for an upload that is too large.
    /// </summary>
    /// <param name="file">The uploaded file.</param>
    /// <param name="maxSize">The largest accepted size, in bytes.</param>
    /// <param name="kind">The kind of upload named in the message.</param>
    /// <returns>The error message.</returns>
    public static string TooLarge(IBrowserFile file, long maxSize, string kind) =>
        $"{file.Name} is {Formatting.Size(file.Size)}, the maximum {kind} size is {Formatting.Size(maxSize)}.";
}
