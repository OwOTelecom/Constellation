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

namespace Constellation.Server.SCMT.Services;

/// <summary>
///     A confirmation prompt to show the user.
/// </summary>
/// <param name="Title">The dialog title.</param>
/// <param name="Message">The question or warning to show.</param>
/// <param name="ConfirmText">The label of the confirm button.</param>
/// <param name="Danger">Whether the action is dangerous.</param>
/// <param name="Detail">Extra detail such as a command, or <see langword="null" /> for none.</param>
public sealed record ConfirmRequest
    (string Title, string Message, string ConfirmText = "OK", bool Danger = false, string? Detail = null);

/// <summary>
///     Asks the user to confirm actions through a shared dialog.
/// </summary>
public sealed class ConfirmService
{
    private TaskCompletionSource<bool>? pending;

    /// <summary>
    ///     The open request, or <see langword="null" /> when no dialog is open.
    /// </summary>
    public ConfirmRequest? Current { get; private set; }

    /// <summary>
    ///     Raised when a request opens or closes.
    /// </summary>
    public event Action? Changed;

    /// <summary>
    ///     Closes the open request with the user's answer.
    /// </summary>
    /// <param name="confirmed">Whether the user confirmed.</param>
    public void Close(bool confirmed)
    {
        (TaskCompletionSource<bool>? closing, this.pending, this.Current) = (this.pending, null, null);
        this.Changed?.Invoke();
        closing?.TrySetResult(confirmed);
    }

    /// <summary>
    ///     Opens a request and waits for the answer.
    /// </summary>
    /// <param name="request">The request to show.</param>
    /// <returns><see langword="true" /> when the user confirms.</returns>
    /// <remarks>An already open request is answered with <see langword="false" />.</remarks>
    public Task<bool> ConfirmAsync(ConfirmRequest request)
    {
        this.pending?.TrySetResult(false);
        this.pending = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        this.Current = request;
        this.Changed?.Invoke();
        return this.pending.Task;
    }

    /// <summary>
    ///     Asks the user to confirm a permanent deletion.
    /// </summary>
    /// <param name="what">The name of the item to delete.</param>
    /// <param name="consequence">A sentence describing what will be lost.</param>
    /// <returns><see langword="true" /> when the user confirms.</returns>
    public Task<bool> ConfirmDeleteAsync(string what, string consequence) =>
        this.ConfirmAsync(new ConfirmRequest($"Delete {what}", $"{consequence} This action cannot be undone.", "Delete", true));
}
