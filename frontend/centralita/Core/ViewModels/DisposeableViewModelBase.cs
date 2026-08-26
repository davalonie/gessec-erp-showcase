using System;
using System.Threading;

namespace centralita.ViewModels;

public abstract class DisposableViewModelBase : ViewModelBase, IDisposable
{
    private bool _isDisposed;
    private readonly CancellationTokenSource _lifetime = new();

    protected CancellationToken LifetimeToken => _lifetime.Token;

    public bool IsDisposed
    {
        get => _isDisposed;
        private set => SetProperty(ref _isDisposed, value);
    }

    public void Dispose()
    {
        if (IsDisposed)
        {
            return;
        }

        IsDisposed = true;
        _lifetime.Cancel();
        DisposeManagedResources();
        _lifetime.Dispose();

        GC.SuppressFinalize(this);
    }

    protected virtual void DisposeManagedResources()
    {
    }
}
