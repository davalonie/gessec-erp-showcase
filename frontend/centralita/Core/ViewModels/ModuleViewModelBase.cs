using System.Threading.Tasks;
using System.Threading;

namespace centralita.ViewModels;

public abstract class ModuleViewModelBase : DisposableViewModelBase, INavigationViewModel
{
    private CancellationTokenSource? _navigation;
    private string _titulo = string.Empty;
    private bool _estaCargando;
    private string _mensajeEstado = string.Empty;

    protected ModuleViewModelBase(string titulo)
    {
        _titulo = titulo;
    }

    public string Titulo
    {
        get => _titulo;
        set => SetProperty(ref _titulo, value);
    }

    public bool EstaCargando
    {
        get => _estaCargando;
        set => SetProperty(ref _estaCargando, value);
    }

    public string MensajeEstado
    {
        get => _mensajeEstado;
        set => SetProperty(ref _mensajeEstado, value);
    }

    public virtual Task OnNavigatedToAsync()
    {
        _navigation?.Dispose();
        _navigation = CancellationTokenSource.CreateLinkedTokenSource(LifetimeToken);
        return Task.CompletedTask;
    }

    public virtual Task OnNavigatedFromAsync()
    {
        _navigation?.Cancel();
        return Task.CompletedTask;
    }

    protected CancellationToken NavigationToken => _navigation?.Token ?? LifetimeToken;

    protected override void DisposeManagedResources()
    {
        _navigation?.Cancel();
        _navigation?.Dispose();
        _navigation = null;
        base.DisposeManagedResources();
    }
}
