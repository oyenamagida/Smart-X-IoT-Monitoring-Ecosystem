using Microsoft.AspNetCore.Components;
using SmartX.Web.Services;

namespace SmartX.Web.Components;

/// <summary>
/// Base class for components that render from the shared <see cref="ILiveStateService"/>. It subscribes to the state's
/// Changed event and re-renders on the component's dispatcher (hub events arrive on other threads), and it always
/// unsubscribes in Dispose so navigating away never leaves a dangling handler behind.
/// </summary>
public abstract class LiveComponentBase : ComponentBase, IDisposable
{
    [Inject] protected ILiveStateService State { get; set; } = default!;

    private bool _disposed;

    protected override void OnInitialized()
    {
        State.Changed += OnStateChanged;
        OnLiveInitialized();
    }

    /// <summary>Synchronous initialisation hook (use OnInitializedAsync for async work).</summary>
    protected virtual void OnLiveInitialized() { }

    protected virtual void OnLiveDisposed() { }

    private void OnStateChanged()
    {
        if (_disposed)
            return;

        try
        {
            _ = InvokeAsync(() =>
            {
                if (!_disposed)
                    StateHasChanged();
            });
        }
        catch (ObjectDisposedException)
        {
            // the circuit is shutting down
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        State.Changed -= OnStateChanged;
        OnLiveDisposed();
    }
}
