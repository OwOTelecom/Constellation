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

using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace Constellation.Core.Shared;

/// <summary>
///     Signs and verifies the tokens and requests exchanged between servers and Stars.
/// </summary>
public static class HubAuth
{
    /// <summary>
    ///     The minimum length of a Star key in characters.
    /// </summary>
    public const int MinKeyLength = 16;

    /// <summary>
    ///     The largest accepted difference between a signed timestamp and the current time.
    /// </summary>
    public static readonly TimeSpan MaxClockSkew = TimeSpan.FromMinutes(5);

    /// <summary>
    ///     Authenticates a Star from an authorization header.
    /// </summary>
    /// <param name="authorization">
    ///     The header value, which must hold a bearer token from <see cref="CreateStarToken" />.
    /// </param>
    /// <param name="getKey">Gets the key of a Star, or <see langword="null" /> when it has none.</param>
    /// <returns>
    ///     A principal named by the Star identifier, or <see langword="null" /> when authentication fails.
    /// </returns>
    public static async Task<ClaimsPrincipal?> AuthenticateAsync(string? authorization, Func<Guid, Task<string?>> getKey)
    {
        const string scheme = "Bearer ";
        return authorization?.StartsWith(scheme, StringComparison.OrdinalIgnoreCase) == true &&
               authorization[scheme.Length..].Trim().Split('.') is [var id, var issued, var signature] &&
               Guid.TryParseExact(id, "N", out Guid starId) &&
               long.TryParse(issued, NumberStyles.None, CultureInfo.InvariantCulture, out long timestamp) &&
               await getKey(starId) is { Length: >= MinKeyLength } key &&
               IsFresh(timestamp, DateTimeOffset.UtcNow) &&
               SignatureEquals(Sign(key, StarMessage(starId, timestamp)), signature)
            ? new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, starId.ToString())], "Star"))
            : null;
    }

    /// <summary>
    ///     Creates a signed bearer token for a Star.
    /// </summary>
    /// <param name="starId">The Star identifier.</param>
    /// <param name="key">The key of the Star.</param>
    /// <param name="now">The issue time.</param>
    /// <returns>The identifier, Unix time in seconds and signature, separated by periods.</returns>
    public static string CreateStarToken(Guid starId, string key, DateTimeOffset now)
    {
        long timestamp = now.ToUnixTimeSeconds();
        return $"{starId:N}.{timestamp}.{Sign(key, StarMessage(starId, timestamp))}";
    }

    /// <summary>
    ///     Generates a random Star key.
    /// </summary>
    /// <returns>A key of 64 hexadecimal characters.</returns>
    public static string NewKey() => RandomNumberGenerator.GetHexString(64);

    /// <summary>
    ///     Creates a signed command request.
    /// </summary>
    /// <param name="key">The key of the target Star.</param>
    /// <param name="command">The command text.</param>
    /// <param name="now">The signing time.</param>
    /// <param name="pts">The cue point in 90 kHz ticks, or <see langword="null" /> to run immediately.</param>
    /// <param name="async">Whether <c>-async</c> is passed to the executable.</param>
    /// <returns>The signed request with a new nonce.</returns>
    public static ExecRequest SignExec(string key, string command, DateTimeOffset now, long? pts = null, bool async = false)
    {
        long timestamp = now.ToUnixTimeMilliseconds();
        string nonce = RandomNumberGenerator.GetHexString(32);

        return new ExecRequest
        {
            Async     = async,
            Command   = command,
            Timestamp = timestamp,
            Pts       = pts,
            Nonce     = nonce,
            Signature = Sign(key, ExecMessage(timestamp, nonce, pts, command, async)),
        };
    }

    /// <summary>
    ///     Creates a signed file transfer request.
    /// </summary>
    /// <param name="key">The key of the target Star.</param>
    /// <param name="id">The transfer identifier.</param>
    /// <param name="fileName">The name to store the file under.</param>
    /// <param name="size">The file size in bytes.</param>
    /// <param name="now">The signing time.</param>
    /// <returns>The signed request with a new nonce.</returns>
    public static TransferRequest SignTransfer(string key, Guid id, string fileName, long size, DateTimeOffset now)
    {
        long timestamp = now.ToUnixTimeMilliseconds();
        string nonce = RandomNumberGenerator.GetHexString(32);

        return new TransferRequest
        {
            Id        = id,
            FileName  = fileName,
            Size      = size,
            Timestamp = timestamp,
            Nonce     = nonce,
            Signature = Sign(key, TransferMessage(timestamp, nonce, id, fileName, size)),
        };
    }

    /// <summary>
    ///     Verifies the signature and age of a command request.
    /// </summary>
    /// <param name="key">The key of the receiving Star.</param>
    /// <param name="request">The request to verify.</param>
    /// <param name="now">The current time.</param>
    /// <returns><see langword="true" /> when the signature matches and the timestamp is fresh.</returns>
    /// <remarks>Callers must reject reused nonces themselves.</remarks>
    public static bool VerifyExec(string key, ExecRequest request, DateTimeOffset now) =>
        IsSigned(key, request.Nonce, request.Timestamp, now) &&
        SignatureEquals(
            Sign(key, ExecMessage(request.Timestamp, request.Nonce, request.Pts, request.Command, request.Async)),
            request.Signature);

    /// <summary>
    ///     Verifies the signature and age of a file transfer request.
    /// </summary>
    /// <param name="key">The key of the receiving Star.</param>
    /// <param name="request">The request to verify.</param>
    /// <param name="now">The current time.</param>
    /// <returns><see langword="true" /> when the signature matches and the timestamp is fresh.</returns>
    /// <remarks>This method does not detect reused nonces.</remarks>
    public static bool VerifyTransfer(string key, TransferRequest request, DateTimeOffset now) =>
        IsSigned(key, request.Nonce, request.Timestamp, now) &&
        SignatureEquals(
            Sign(key, TransferMessage(request.Timestamp, request.Nonce, request.Id, request.FileName, request.Size)),
            request.Signature);

    private static string ExecMessage(long timestamp, string nonce, long? pts, string command, bool async) =>
        $"{(async ? "exec-async" : "exec")}\n{timestamp}\n{nonce}\n{pts}\n{command}";

    private static bool IsFresh(long timestamp, DateTimeOffset now)
    {
        long skew = (long)MaxClockSkew.TotalSeconds;
        long current = now.ToUnixTimeSeconds();
        return timestamp >= current - skew && timestamp <= current + skew;
    }

    private static bool IsSigned(string key, string nonce, long timestamp, DateTimeOffset now) =>
        key is { Length: >= MinKeyLength } && nonce is { Length: > 0 } && !nonce.Contains('\n') && IsFresh(timestamp / 1000, now);

    private static string Sign(string key, string message) =>
        Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(message)));

    private static bool SignatureEquals(string expected, ReadOnlySpan<char> actual) =>
        CryptographicOperations.FixedTimeEquals(MemoryMarshal.AsBytes(expected.AsSpan()), MemoryMarshal.AsBytes(actual));

    private static string StarMessage(Guid starId, long timestamp) => $"star\n{starId:N}\n{timestamp}";

    private static string TransferMessage(long timestamp, string nonce, Guid id, string fileName, long size) =>
        $"transfer\n{timestamp}\n{nonce}\n{id:N}\n{size}\n{fileName}";
}
