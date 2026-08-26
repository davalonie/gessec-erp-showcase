using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using centralita.Core.Services;
using centralita.ViewModels;

namespace centralita.Core.ViewModels;

/// <summary>
/// Comportamiento común de las pantallas con listado remoto: carga, paginación,
/// búsqueda con debounce y comandos de navegación. Los filtros, estadísticas,
/// mapeo y selección siguen perteneciendo a cada módulo.
/// </summary>
public abstract class ListadoPaginadoViewModel<TItem> : ViewModelBase, IDisposable
{
    public enum EstadoCargaListado { Inicial, Cargando, ConDatos, SinResultados, Error }
    protected int _paginaActual;
    protected int _totalPaginas;
    protected int _totalElementos;
    protected CancellationTokenSource? _busquedaCts;

    private bool _estaCargando;
    private bool _disposed;
    private EstadoCargaListado _estadoCarga = EstadoCargaListado.Inicial;
    private string? _errorCarga;
    private long _versionCarga;
    private readonly IAsyncScheduler _scheduler;

    protected ListadoPaginadoViewModel(IAsyncScheduler? scheduler = null)
    {
        _scheduler = scheduler ?? new SystemAsyncScheduler();
        RefrescarCommand = new AsyncRelayCommand(RecargarAsync, () => !EstaCargando);
        PaginaAnteriorCommand = new AsyncRelayCommand(PaginaAnteriorAsync, () => !EstaCargando && _paginaActual > 0);
        PaginaSiguienteCommand = new AsyncRelayCommand(PaginaSiguienteAsync, () => !EstaCargando && _paginaActual < _totalPaginas - 1);
    }

    public ICommand RefrescarCommand { get; }
    public ICommand PaginaAnteriorCommand { get; }
    public ICommand PaginaSiguienteCommand { get; }

    public bool EstaCargando
    {
        get => _estaCargando;
        protected set
        {
            if (!SetProperty(ref _estaCargando, value)) return;

            (RefrescarCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            (PaginaAnteriorCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            (PaginaSiguienteCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        }
    }

    public EstadoCargaListado EstadoListado
    {
        get => _estadoCarga;
        private set => SetProperty(ref _estadoCarga, value);
    }

    public string? ErrorCarga
    {
        get => _errorCarga;
        private set => SetProperty(ref _errorCarga, value);
    }

    public bool SinResultados => EstadoListado == EstadoCargaListado.SinResultados;
    public bool HayErrorCarga => EstadoListado == EstadoCargaListado.Error;

    public string TextoPaginacion => _totalPaginas > 1 ? $"{_paginaActual + 1} / {_totalPaginas}" : string.Empty;
    public bool MostrarPaginacion => _totalPaginas > 1;

    protected static int TamanoPagina => Paginacion.TamanoPagina;

    protected abstract Task RecargarAsync();

    protected async Task EjecutarCargaAsync(Func<Task> carga, Action<Exception> alFallar)
    {
        long version = Interlocked.Increment(ref _versionCarga);
        EstaCargando = true;
        EstadoListado = EstadoCargaListado.Cargando;
        ErrorCarga = null;
        try
        {
            await carga();
            EstadoListado = _totalElementos == 0 ? EstadoCargaListado.SinResultados : EstadoCargaListado.ConDatos;
        }
        catch (OperationCanceledException)
        {
            // Una búsqueda nueva sustituyó a la anterior.
        }
        catch (Exception ex)
        {
            EstadoListado = EstadoCargaListado.Error;
            ErrorCarga = ex.Message;
            alFallar(ex);
        }
        finally
        {
            if (version == Volatile.Read(ref _versionCarga))
            {
                EstaCargando = false;
                OnPropertyChanged(nameof(SinResultados));
                OnPropertyChanged(nameof(HayErrorCarga));
                (RefrescarCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
                (PaginaAnteriorCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
                (PaginaSiguienteCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    protected void DispararBusquedaConRetardo(int milisegundos = 350)
    {
        _busquedaCts?.Cancel();
        _busquedaCts?.Dispose();
        CancellationTokenSource actual = new();
        _busquedaCts = actual;
        _ = BuscarTrasEsperaAsync(actual, milisegundos);
    }

    protected void RecargarDesdePrimeraPagina()
    {
        _paginaActual = 0;
        _ = RecargarAsync();
    }

    protected void RefrescarPaginacion()
    {
        OnPropertyChanged(nameof(TextoPaginacion));
        OnPropertyChanged(nameof(MostrarPaginacion));
        (PaginaAnteriorCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (PaginaSiguienteCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
    }

    private async Task BuscarTrasEsperaAsync(CancellationTokenSource actual, int milisegundos)
    {
        try
        {
            await _scheduler.Delay(TimeSpan.FromMilliseconds(milisegundos), actual.Token);
            if (!actual.IsCancellationRequested) RecargarDesdePrimeraPagina();
        }
        catch (OperationCanceledException) { }
        finally
        {
            if (ReferenceEquals(_busquedaCts, actual)) _busquedaCts = null;
            actual.Dispose();
        }
    }

    private async Task PaginaAnteriorAsync()
    {
        if (_paginaActual <= 0) return;
        int anterior = _paginaActual;
        _paginaActual--;
        try { await RecargarAsync(); }
        catch { _paginaActual = anterior; RefrescarPaginacion(); throw; }
    }

    private async Task PaginaSiguienteAsync()
    {
        if (_paginaActual >= _totalPaginas - 1) return;
        int anterior = _paginaActual;
        _paginaActual++;
        try { await RecargarAsync(); }
        catch { _paginaActual = anterior; RefrescarPaginacion(); throw; }
    }

    public virtual void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Interlocked.Increment(ref _versionCarga);
        _busquedaCts?.Cancel();
        _busquedaCts?.Dispose();
        _busquedaCts = null;
        GC.SuppressFinalize(this);
    }
}
