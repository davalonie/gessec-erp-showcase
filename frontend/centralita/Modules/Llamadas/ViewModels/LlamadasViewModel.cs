using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Threading;
using System.Windows.Input;
using centralita.Core.Services;
using centralita.Core.ViewModels;
using centralita.Modules.Empleados.Services;
using centralita.Modules.Incidencias.Services;
using centralita.Modules.Llamadas.Services;
using centralita.ViewModels;

namespace centralita.Modules.Llamadas.ViewModels;

public class LlamadasViewModel : ListadoPaginadoViewModel<LlamadaItem>
{
    private readonly LlamadasApiService _api;

    private LlamadaItem? _seleccionada;

    private string _operadorFiltro = "Todos";
    private string _textoBusqueda = string.Empty;

    private int _duracionMediaSegundos;
    private int _statTotal;
    private bool _actualizandoCombo;
    private long _versionCarga;

    private readonly INavigationBus _navigation;
    public LlamadasViewModel(LlamadasApiService api, INavigationBus navigation)
    {
        _api = api;
        _navigation = navigation;
        LlamadasFiltradas = new ObservableCollection<LlamadaItem>();

        OperadoresFiltro = new ObservableCollection<string> { "Todos" };
        LimpiarFiltrosCommand = new RelayCommand(LimpiarFiltros);
        ConsultarIncidenciaCommand = new AsyncRelayCommand(ConsultarIncidenciaAsync, () => Seleccionada != null);
    }

    protected override Task RecargarAsync() => CargarAsync();

    public async Task CargarAsync()
    {
        long version = Interlocked.Increment(ref _versionCarga);
        int? seleccionAnterior = Seleccionada?.Id;
        try
        {
            string? busqueda = string.IsNullOrWhiteSpace(TextoBusqueda) ? null : TextoBusqueda.Trim();
            string? operador = OperadorFiltro == "Todos" ? null : OperadorFiltro;
            // Filtros y paginación en servidor; estadísticas embebidas.
            LlamadaListadoRespuesta r =
                await _api.GetListadoAsync(_paginaActual, TamanoPagina, busqueda, operador);

            if (version != Interlocked.Read(ref _versionCarga)) return;
            if (r.Content.Count == 0 && _paginaActual > 0) { _paginaActual--; await CargarAsync(); return; }

            _totalPaginas = r.TotalPages;
            _totalElementos = r.TotalElements;
            _statTotal = (int)r.Estadisticas.Total;
            _duracionMediaSegundos = (int)r.Estadisticas.DuracionMediaSegundos;

            LlamadasFiltradas.Clear();
            foreach (LlamadaDto dto in r.Content)
            {
                LlamadasFiltradas.Add(MapearItem(dto));
            }

            ActualizarOperadoresFiltro(r.OpcionesFiltro);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            if (version != Interlocked.Read(ref _versionCarga)) return;
            AppLog.Error("Carga de llamadas", ex);
            NotificationService.Error("No se pudieron cargar las llamadas", ex.Message);
            LlamadasFiltradas.Clear();
            _totalPaginas = 0;
            _totalElementos = 0;
            _duracionMediaSegundos = 0;
        }

        LlamadaItem? preservada = null;
        foreach (LlamadaItem item in LlamadasFiltradas) if (item.Id == seleccionAnterior) { preservada = item; break; }
        Seleccionada = preservada ?? (LlamadasFiltradas.Count > 0 ? LlamadasFiltradas[0] : null);
        RefrescarTotales();
    }

    public async Task AbrirPorIdAsync(long llamadaId)
    {
        _operadorFiltro = "Todos";
        OnPropertyChanged(nameof(OperadorFiltro));
        _textoBusqueda = llamadaId.ToString();
        OnPropertyChanged(nameof(TextoBusqueda));
        _paginaActual = 0;
        await CargarAsync();

        foreach (LlamadaItem item in LlamadasFiltradas)
        {
            if (item.Id == llamadaId)
            {
                Seleccionada = item;
                return;
            }
        }
    }

    private void ActualizarOperadoresFiltro(System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<string>> opciones)
    {
        if (opciones == null
            || !opciones.TryGetValue("operadores", out System.Collections.Generic.List<string>? nombres))
        {
            return;
        }

        string actual = OperadorFiltro;

        _actualizandoCombo = true;
        OperadoresFiltro.Clear();
        OperadoresFiltro.Add("Todos");
        foreach (string nombre in nombres)
        {
            OperadoresFiltro.Add(nombre);
        }
        _actualizandoCombo = false;

        _operadorFiltro = OperadoresFiltro.Contains(actual) ? actual : "Todos";
        OnPropertyChanged(nameof(OperadorFiltro));
    }

    private static LlamadaItem MapearItem(LlamadaDto dto)
    {
        EmpleadoDto? op = dto.Operador;
        return new LlamadaItem
        {
            Id = (int)dto.Id,
            Hora = FormatearHora(dto.Momento),
            Telefono = string.IsNullOrWhiteSpace(dto.Telefono) ? "-" : dto.Telefono!,
            Operador = op != null ? $"{op.Nombre} {op.Apellidos}".Trim() : "-",
            DuracionSegundos = dto.Duracion,
            Descripcion = dto.Descripcion ?? string.Empty,
            IncidenciaAsociadaId = dto.IncidenciaAsociadaId
        };
    }

    private static string FormatearHora(string? iso) =>
        FechaHoraApp.Formatear(iso, "HH:mm");

    public ObservableCollection<LlamadaItem> LlamadasFiltradas { get; }

    public ObservableCollection<string> OperadoresFiltro { get; }

    public ICommand LimpiarFiltrosCommand { get; }
    public ICommand ConsultarIncidenciaCommand { get; }

    public LlamadaItem? Seleccionada
    {
        get => _seleccionada;
        set
        {
            if (SetProperty(ref _seleccionada, value))
            {
                OnPropertyChanged(nameof(HaySeleccion));
                (ConsultarIncidenciaCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    public bool HaySeleccion => Seleccionada != null;

    private Task ConsultarIncidenciaAsync()
    {
        if (Seleccionada?.IncidenciaAsociadaId is long incidenciaId)
        {
            _navigation.PedirIncidencia(incidenciaId);
        }
        else
        {
            NotificationService.Aviso("Sin incidencia asociada",
                "Esta llamada no tiene ninguna incidencia vinculada.");
        }
        return Task.CompletedTask;
    }

    public string OperadorFiltro
    {
        get => _operadorFiltro;
        set
        {
            if (SetProperty(ref _operadorFiltro, value) && !_actualizandoCombo)
            {
                Interlocked.Increment(ref _versionCarga);
                AplicarFiltros();
            }
        }
    }

    public string TextoBusqueda
    {
        get => _textoBusqueda;
        set
        {
            if (SetProperty(ref _textoBusqueda, value))
            {
                Interlocked.Increment(ref _versionCarga);
                DispararBusquedaConRetardo();
            }
        }
    }

    public int TotalLlamadas => _statTotal;

    public string DuracionMedia => $"{_duracionMediaSegundos / 60:00}:{_duracionMediaSegundos % 60:00}";

    public string TextoMostrando =>
        _totalPaginas > 1
            ? $"Página {_paginaActual + 1} de {_totalPaginas} · {_totalElementos} llamadas"
            : $"{LlamadasFiltradas.Count} llamadas";

    // Los filtros se aplican en SERVIDOR: cualquier cambio recarga desde la 1ª página.
    private void AplicarFiltros()
    {
        _paginaActual = 0;
        _ = CargarAsync();
    }

    private void LimpiarFiltros()
    {
        Interlocked.Increment(ref _versionCarga);
        _paginaActual = 0;
        _operadorFiltro = "Todos";
        OnPropertyChanged(nameof(OperadorFiltro));
        _textoBusqueda = string.Empty;
        OnPropertyChanged(nameof(TextoBusqueda));
        _ = CargarAsync();
    }

    private void RefrescarTotales()
    {
        OnPropertyChanged(nameof(TotalLlamadas));
        OnPropertyChanged(nameof(DuracionMedia));
        OnPropertyChanged(nameof(TextoMostrando));
        RefrescarPaginacion();
    }
}

public class LlamadaItem
{
    public int Id { get; set; }

    public string Hora { get; set; } = string.Empty;

    public string Telefono { get; set; } = string.Empty;

    public string Operador { get; set; } = string.Empty;

    public int DuracionSegundos { get; set; }

    public string Descripcion { get; set; } = string.Empty;

    public long? IncidenciaAsociadaId { get; set; }
    public string IncidenciaAsociadaVisual => IncidenciaAsociadaId is long id ? $"INC-{id}" : "—";
    public bool TieneIncidenciaAsociada => IncidenciaAsociadaId.HasValue;

    public string DuracionTexto => $"{DuracionSegundos / 60:00}:{DuracionSegundos % 60:00}";

}
