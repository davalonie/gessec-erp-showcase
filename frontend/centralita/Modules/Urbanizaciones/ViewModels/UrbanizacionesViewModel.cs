using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Media;
using centralita.Core.Services;
using centralita.Core.ViewModels;
using centralita.Modules.Urbanizaciones.Services;
using centralita.ViewModels;
using centralita.Core.Auth;

namespace centralita.Modules.Urbanizaciones.ViewModels;

public partial class UrbanizacionesViewModel : ListadoPaginadoViewModel<UrbanizacionResumen>
{
    private readonly UrbanizacionesApiService _api;
    private readonly IApplicationClock _clock;
    private readonly ISessionCoordinator _session;

    private UrbanizacionResumen? _seleccionada;
    private string _contratoFiltro = "Todos";
    private string _textoBusqueda = string.Empty;

    // Totales globales (toda la BD) para las tarjetas.
    private int _statTotal;
    private int _statZonas;
    private int _statConContrato;

    public UrbanizacionesViewModel(UrbanizacionesApiService api,IApplicationClock clock,ISessionCoordinator session)
    {
        _api = api;
        _clock = clock;
        _session=session;
        Urbanizaciones = new ObservableCollection<UrbanizacionResumen>();

        ContratosFiltro = new ObservableCollection<string> { "Todos", "Vigente", "Futuro", "Caducado", "Sin contrato" };

        LimpiarFiltrosCommand = new RelayCommand(LimpiarFiltros);
        AbrirBajasCommand=new AsyncRelayCommand(AbrirBajasAsync);CerrarBajasCommand=new RelayCommand(()=>MostrarBajas=false);AbrirBajaCommand=new RelayCommand(()=>{MotivoBaja=ErrorBaja=string.Empty;MostrarConfirmacionBaja=true;});CancelarBajaCommand=new RelayCommand(()=>MostrarConfirmacionBaja=false);DarDeBajaCommand=new AsyncRelayCommand(DarDeBajaAsync);RegistrosBaja=[];

        InicializarFormularios();
        InicializarZonas();
    }

    public ObservableCollection<UrbanizacionResumen> Urbanizaciones { get; }

    public ObservableCollection<string> ContratosFiltro { get; }

    public ICommand LimpiarFiltrosCommand { get; }
    public ICommand AbrirBajasCommand{get;}public ICommand CerrarBajasCommand{get;}public ICommand AbrirBajaCommand{get;}public ICommand CancelarBajaCommand{get;}public ICommand DarDeBajaCommand{get;}public ObservableCollection<RegistroBajaItem> RegistrosBaja{get;}
    public bool EsAdmin=>_session.IsAdmin;private bool _mostrarBajas;public bool MostrarBajas{get=>_mostrarBajas;set=>SetProperty(ref _mostrarBajas,value);}private bool _mostrarConfirmacionBaja;public bool MostrarConfirmacionBaja{get=>_mostrarConfirmacionBaja;set=>SetProperty(ref _mostrarConfirmacionBaja,value);}public string MotivoBaja{get;set;}=string.Empty;public string ErrorBaja{get;set;}=string.Empty;
    private async Task AbrirBajasAsync(){if(!EsAdmin)return;MostrarBajas=true;await CargarBajasAsync();}private async Task CargarBajasAsync(){RegistrosBaja.Clear();foreach(var x in await _api.GetInactivasAsync())RegistrosBaja.Add(new(x.Id,x.Nombre,"Urbanización",ReactivarAsync));}private async Task ReactivarAsync(long id){await _api.ReactivarAsync(id);await Task.WhenAll(CargarAsync(),CargarBajasAsync());}
    private async Task DarDeBajaAsync(){if(!EsAdmin||Seleccionada is null)return;if(string.IsNullOrWhiteSpace(MotivoBaja)){ErrorBaja="Indica el motivo de la baja.";OnPropertyChanged(nameof(ErrorBaja));return;}await _api.DarDeBajaAsync(Seleccionada.Id,MotivoBaja.Trim());MostrarConfirmacionBaja=false;Seleccionada=null;await CargarAsync();}

    public UrbanizacionResumen? Seleccionada
    {
        get => _seleccionada;
        set
        {
            if (SetProperty(ref _seleccionada, value))
            {
                OnPropertyChanged(nameof(HaySeleccion));
            }
        }
    }

    public bool HaySeleccion => Seleccionada != null;

    public string ContratoFiltro
    {
        get => _contratoFiltro;
        set
        {
            if (SetProperty(ref _contratoFiltro, value))
            {
                _paginaActual = 0;
                _ = CargarAsync();
            }
        }
    }

    public string TextoBusqueda
    {
        get => _textoBusqueda;
        set
        {
            if (SetProperty(ref _textoBusqueda, value))
                DispararBusquedaConRetardo();
        }
    }

    public int TotalUrbanizaciones => _statTotal;

    public int TotalZonas => _statZonas;

    public int TotalConContrato => _statConContrato;

    public string TextoMostrando =>
        _totalPaginas > 1
            ? $"Página {_paginaActual + 1} de {_totalPaginas} · {_totalElementos} urbanizaciones"
            : $"{Urbanizaciones.Count} urbanizaciones";

    protected override Task RecargarAsync() => CargarAsync();

    public async Task CargarAsync()
    {
        try
        {
            EstaCargando = true;

            string? busquedaParam = string.IsNullOrWhiteSpace(TextoBusqueda) ? null : TextoBusqueda.Trim();
            string? contratoParam = ContratoFiltro == "Todos" ? null : ContratoFiltro;

            // Una sola petición: página (ya filtrada por contrato en servidor) + estadísticas.
            UrbanizacionListadoRespuesta pagina =
                await _api.GetListadoAsync(_paginaActual, TamanoPagina, busquedaParam, contratoParam);

            if (pagina.Content.Count == 0 && _paginaActual > 0) { _paginaActual--; await CargarAsync(); return; }

            _totalPaginas = pagina.TotalPages;
            _totalElementos = pagina.TotalElements;
            _statTotal = (int)pagina.Estadisticas.Total;
            _statZonas = (int)pagina.Estadisticas.ZonasTotales;
            _statConContrato = (int)pagina.Estadisticas.ConContrato;

            Urbanizaciones.Clear();
            foreach (UrbanizacionListadoApiDto dto in pagina.Content)
            {
                Urbanizaciones.Add(new UrbanizacionResumen(dto));
            }

            if (Seleccionada != null && !Urbanizaciones.Contains(Seleccionada))
                Seleccionada = Urbanizaciones.Count > 0 ? Urbanizaciones[0] : null;
            else if (Seleccionada == null && Urbanizaciones.Count > 0)
                Seleccionada = Urbanizaciones[0];

            RefrescarTotales();
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            AppLog.Error("Carga de urbanizaciones", ex);
            NotificationService.Error("No se pudieron cargar las urbanizaciones", ex.Message);
            Urbanizaciones.Clear();
            _statTotal = _statZonas = _statConContrato = 0;
            Seleccionada = null;
            RefrescarTotales();
        }
        finally
        {
            EstaCargando = false;
        }
    }

    private void LimpiarFiltros()
    {
        _paginaActual = 0;
        _contratoFiltro = "Todos";
        OnPropertyChanged(nameof(ContratoFiltro));
        _textoBusqueda = string.Empty;
        OnPropertyChanged(nameof(TextoBusqueda));
        _ = CargarAsync();
    }

    private void RefrescarTotales()
    {
        OnPropertyChanged(nameof(TotalUrbanizaciones));
        OnPropertyChanged(nameof(TotalZonas));
        OnPropertyChanged(nameof(TotalConContrato));
        OnPropertyChanged(nameof(TextoMostrando));
        RefrescarPaginacion();
    }
}

public class UrbanizacionResumen
{
    private readonly UrbanizacionListadoApiDto _dto;

    public UrbanizacionResumen(UrbanizacionListadoApiDto dto) { _dto = dto; }

    public long Id => _dto.Id;
    public string Nombre => _dto.Nombre;
    public int NumResidencias => _dto.NumResidencias;
    public int NumZonasComunes => _dto.NumZonasComunes;
    public int NumZonas => _dto.NumResidencias + _dto.NumZonasComunes;
    public string ContratoEstado => _dto.ContratoEstado ?? "Sin contrato";
    public string ContratoInicio => FormatearFecha(_dto.ContratoInicio);
    public string ContratoFin => FormatearFecha(_dto.ContratoFin);
    public int NumMinPatrullas => _dto.NumMinPatrullas ?? 0;
    public int TiempoRespuesta => _dto.TiempoRespuesta ?? 0;
    public double PenalizacionEconomica => _dto.Penalizacion ?? 0;
    public bool ContratoVigente => ContratoEstado == "Vigente";
    public int PatrullasSemana => NumMinPatrullas;

    public string TiempoRespuestaVisual => $"{TiempoRespuesta} min";
    public string PenalizacionVisual => $"{PenalizacionEconomica:N0} € / semana";
    public string ContratoEstadoVisual => ContratoEstado;

    public IBrush ContratoEstadoFg => Paleta.Brocha(ContratoEstado switch
    {
        "Vigente" => "#10B981",
        "Futuro" => "#60A5FA",
        "Caducado" => "#EF4444",
        _ => "#94A3B8"
    });

    public IBrush ContratoEstadoBg => Paleta.Brocha(ContratoEstado switch
    {
        "Vigente" => "#3310B981",
        "Futuro" => "#3360A5FA",
        "Caducado" => "#33EF4444",
        _ => "#1A94A3B8"
    });

    public IBrush ContratoEstadoBorde => Paleta.Brocha(ContratoEstado switch
    {
        "Vigente" => "#9910B981",
        "Futuro" => "#9960A5FA",
        "Caducado" => "#99EF4444",
        _ => "#6694A3B8"
    });

    private static string FormatearFecha(string? iso)
    {
        if (string.IsNullOrWhiteSpace(iso)) return "-";
        return DateTime.TryParse(iso, out DateTime f) ? f.ToString("dd/MM/yyyy") : iso;
    }
}
