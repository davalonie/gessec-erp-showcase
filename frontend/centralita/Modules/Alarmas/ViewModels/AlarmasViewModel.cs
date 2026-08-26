using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Media;
using centralita.Core.Services;
using centralita.Core.ViewModels;
using centralita.Models;
using centralita.Modules.Activaciones.Services;
using centralita.Services;
using centralita.Core.Auth;

namespace centralita.ViewModels;

public partial class AlarmasViewModel : ListadoPaginadoViewModel<AlarmaDto>
{
    private readonly ApiService _apiService;
    private readonly centralita.Modules.Urbanizaciones.Services.UrbanizacionesApiService _urbanizacionesApi;
    private readonly ISessionCoordinator _session;


    private AlarmaDto? _alarmaSeleccionada;

    private string _estadoCarga = "Pendiente de cargar";

    private string _urbanizacionFiltroSeleccionada = "Todas";

    private string _tipoFiltroSeleccionado = "Todos";

    private string _activacionFiltroSeleccionada = "Todas";

    private string _estadoFiltroSeleccionado = "Todas";

    private string _textoBusqueda = string.Empty;


    // Totales globales (toda la BD) para las tarjetas.
    private int _statTotal;
    private int _statActivas;
    private int _statManuales;
    private bool _actualizandoCombo;

    private bool _mostrarConfirmacionCambioEstado;

    private string _confirmacionCambioEstadoId = string.Empty;

    private string _mensajeUsuario = string.Empty;

    private bool _mensajeUsuarioVisible;

    private IBrush _colorMensajeUsuario = new SolidColorBrush(Color.Parse("#2563EB"));

    private readonly ActivacionesApiService _activacionesApi;

    private bool _mostrarActivaciones;

    private bool _cargandoActivaciones;

    private string _mensajeActivaciones = string.Empty;

    private const string AlarmasEndpoint = "alarmas";

    private static readonly IBrush ColorCorrecto = new SolidColorBrush(Color.Parse("#10B981"));
    private static readonly IBrush ColorAviso = new SolidColorBrush(Color.Parse("#F59E0B"));
    private static readonly IBrush ColorError = new SolidColorBrush(Color.Parse("#EF4444"));

    public AlarmasViewModel(ApiService apiService, ActivacionesApiService activacionesApi, centralita.Modules.Urbanizaciones.Services.UrbanizacionesApiService urbanizacionesApi,ISessionCoordinator session)
{
    _apiService = apiService;
    _activacionesApi = activacionesApi;
    _urbanizacionesApi = urbanizacionesApi;
    _session=session;

    Alarmas = new ObservableCollection<AlarmaDto>();
    AlarmasFiltradas = new ObservableCollection<AlarmaDto>();

    UrbanizacionesFiltro = new ObservableCollection<string>();
    TiposFiltro = new ObservableCollection<string>();
    ActivacionesFiltro = new ObservableCollection<string>();
    EstadosFiltro = new ObservableCollection<string>();

    InicializarFiltros();
    InicializarNuevaAlarma();

    CargarAlarmasCommand = new AsyncRelayCommand(CargarAlarmasAsync);
    LimpiarFiltrosCommand = new RelayCommand(LimpiarFiltros);

    AbrirConfirmacionCambioEstadoCommand = new RelayCommand(AbrirConfirmacionCambioEstado, PuedeAbrirConfirmacionCambioEstado);
    CancelarCambioEstadoCommand = new RelayCommand(CancelarCambioEstado);
    ConfirmarCambioEstadoCommand = new AsyncRelayCommand(ConfirmarCambioEstadoAsync, PuedeConfirmarCambioEstado);

    VerActivacionesCommand = new AsyncRelayCommand(VerActivacionesAsync);
    CerrarActivacionesCommand = new RelayCommand(CerrarActivaciones);
    AbrirBajasCommand=new AsyncRelayCommand(AbrirBajasAsync);CerrarBajasCommand=new RelayCommand(()=>MostrarBajas=false);AbrirBajaCommand=new RelayCommand(()=>{MotivoBaja=ErrorBaja=string.Empty;MostrarConfirmacionBaja=true;});CancelarBajaCommand=new RelayCommand(()=>MostrarConfirmacionBaja=false);DarDeBajaCommand=new AsyncRelayCommand(DarDeBajaAsync);RegistrosBaja=[];
}

    public ObservableCollection<AlarmaDto> Alarmas { get; }

    public ObservableCollection<AlarmaDto> AlarmasFiltradas { get; }

    public ObservableCollection<string> UrbanizacionesFiltro { get; }

    public ObservableCollection<string> TiposFiltro { get; }

    public ObservableCollection<string> ActivacionesFiltro { get; }

    public ObservableCollection<string> EstadosFiltro { get; }

    public ICommand CargarAlarmasCommand { get; }

    public ICommand LimpiarFiltrosCommand { get; }

    public ICommand AbrirConfirmacionCambioEstadoCommand { get; }

    public ICommand CancelarCambioEstadoCommand { get; }

    public ICommand ConfirmarCambioEstadoCommand { get; }

    public ICommand VerActivacionesCommand { get; }

    public ICommand CerrarActivacionesCommand { get; }
    public ICommand AbrirBajasCommand{get;}public ICommand CerrarBajasCommand{get;}public ICommand AbrirBajaCommand{get;}public ICommand CancelarBajaCommand{get;}public ICommand DarDeBajaCommand{get;}public ObservableCollection<RegistroBajaItem> RegistrosBaja{get;}
    public bool EsAdmin=>_session.IsAdmin;private bool _mostrarBajas;public bool MostrarBajas{get=>_mostrarBajas;set=>SetProperty(ref _mostrarBajas,value);}private bool _mostrarConfirmacionBaja;public bool MostrarConfirmacionBaja{get=>_mostrarConfirmacionBaja;set=>SetProperty(ref _mostrarConfirmacionBaja,value);}public string MotivoBaja{get;set;}=string.Empty;public string ErrorBaja{get;set;}=string.Empty;
    private async Task AbrirBajasAsync(){if(!EsAdmin)return;MostrarBajas=true;await CargarBajasAsync();}private async Task CargarBajasAsync(){RegistrosBaja.Clear();foreach(AlarmaDto x in await _apiService.GetInactivasAsync())RegistrosBaja.Add(new(x.Id,$"Alarma #{x.Id}",x.Zona?.Urbanizacion?.Nombre??"Sin urbanización",ReactivarAsync));}private async Task ReactivarAsync(long id){await _apiService.ReactivarAsync(id);await Task.WhenAll(CargarAlarmasAsync(),CargarBajasAsync());}
    private async Task DarDeBajaAsync(){if(!EsAdmin||AlarmaSeleccionada is null)return;if(string.IsNullOrWhiteSpace(MotivoBaja)){ErrorBaja="Indica el motivo de la baja.";OnPropertyChanged(nameof(ErrorBaja));return;}await _apiService.DarDeBajaAsync(AlarmaSeleccionada.Id,MotivoBaja.Trim());MostrarConfirmacionBaja=false;AlarmaSeleccionada=null;await CargarAlarmasAsync();}

    public ObservableCollection<AlarmaActivaDto> ActivacionesAlarma { get; } = new ObservableCollection<AlarmaActivaDto>();

    public AlarmaDto? AlarmaSeleccionada
    {
        get => _alarmaSeleccionada;
        set
        {
            if (SetProperty(ref _alarmaSeleccionada, value))
            {
                MostrarConfirmacionCambioEstado = false;
                ConfirmacionCambioEstadoId = string.Empty;
                MostrarActivaciones = false;
                ActivacionesAlarma.Clear();

                OnPropertyChanged(nameof(HayAlarmaSeleccionada));
                OnPropertyChanged(nameof(TituloActivaciones));
                OnPropertyChanged(nameof(TituloDetalle));
                OnPropertyChanged(nameof(DetalleZona));
                OnPropertyChanged(nameof(DetalleUrbanizacion));
                OnPropertyChanged(nameof(DetalleTipo));
                OnPropertyChanged(nameof(DetalleCoordenadas));
                OnPropertyChanged(nameof(DetalleEstado));
                OnPropertyChanged(nameof(TextoBotonEstadoAlarma));
                OnPropertyChanged(nameof(TituloConfirmacionCambioEstado));
                OnPropertyChanged(nameof(TextoConfirmacionCambioEstado));
                OnPropertyChanged(nameof(TextoBotonConfirmarCambioEstado));

                RefrescarComandos();
            }
        }
    }

    public string EstadoCarga
    {
        get => _estadoCarga;
        set => SetProperty(ref _estadoCarga, value);
    }

    public string UrbanizacionFiltroSeleccionada
    {
        get => _urbanizacionFiltroSeleccionada;
        set
        {
            if (SetProperty(ref _urbanizacionFiltroSeleccionada, value) && !_actualizandoCombo)
            {
                AplicarFiltros();
            }
        }
    }

    public string TipoFiltroSeleccionado
    {
        get => _tipoFiltroSeleccionado;
        set
        {
            if (SetProperty(ref _tipoFiltroSeleccionado, value))
            {
                AplicarFiltros();
            }
        }
    }

    public string ActivacionFiltroSeleccionada
    {
        get => _activacionFiltroSeleccionada;
        set
        {
            if (SetProperty(ref _activacionFiltroSeleccionada, value))
            {
                AplicarFiltros();
            }
        }
    }

    public string EstadoFiltroSeleccionado
    {
        get => _estadoFiltroSeleccionado;
        set
        {
            if (SetProperty(ref _estadoFiltroSeleccionado, value))
            {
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
                DispararBusquedaConRetardo();
            }
        }
    }

    protected override Task RecargarAsync() => CargarAlarmasAsync();

    public bool MostrarConfirmacionCambioEstado
    {
        get => _mostrarConfirmacionCambioEstado;
        set
        {
            if (SetProperty(ref _mostrarConfirmacionCambioEstado, value))
            {
                RefrescarComandos();
            }
        }
    }

    public string ConfirmacionCambioEstadoId
    {
        get => _confirmacionCambioEstadoId;
        set
        {
            if (SetProperty(ref _confirmacionCambioEstadoId, value))
            {
                RefrescarComandos();
            }
        }
    }

    public string MensajeUsuario
    {
        get => _mensajeUsuario;
        set => SetProperty(ref _mensajeUsuario, value);
    }

    public bool MensajeUsuarioVisible
    {
        get => _mensajeUsuarioVisible;
        set => SetProperty(ref _mensajeUsuarioVisible, value);
    }

    public IBrush ColorMensajeUsuario
    {
        get => _colorMensajeUsuario;
        set => SetProperty(ref _colorMensajeUsuario, value);
    }

    public bool MostrarActivaciones
    {
        get => _mostrarActivaciones;
        set => SetProperty(ref _mostrarActivaciones, value);
    }

    public bool CargandoActivaciones
    {
        get => _cargandoActivaciones;
        set => SetProperty(ref _cargandoActivaciones, value);
    }

    public string MensajeActivaciones
    {
        get => _mensajeActivaciones;
        set
        {
            if (SetProperty(ref _mensajeActivaciones, value))
            {
                OnPropertyChanged(nameof(MensajeActivacionesVisible));
            }
        }
    }

    public bool MensajeActivacionesVisible => !string.IsNullOrWhiteSpace(_mensajeActivaciones);

    public string TituloActivaciones =>
        AlarmaSeleccionada == null
            ? "Activaciones"
            : $"Activaciones de la alarma #{AlarmaSeleccionada.Id}";

    public bool HayAlarmaSeleccionada
    {
        get => AlarmaSeleccionada != null;
    }

    public int TotalAlarmas
    {
        get => _statTotal;
    }

    public int TotalMostradas
    {
        get => AlarmasFiltradas.Count;
    }

    public int TotalActivas => _statActivas;

    public int TotalInactivas => _statTotal - _statActivas;

    public int TotalManuales => _statManuales;

    public int TotalAutomaticas => _statTotal - _statManuales;

    public string TextoMostrando
    {
        get => _totalPaginas > 1
            ? $"Página {_paginaActual + 1} de {_totalPaginas} · {_totalElementos} alarmas"
            : $"{AlarmasFiltradas.Count} alarmas";
    }

    public string TituloDetalle
    {
        get
        {
            if (AlarmaSeleccionada == null)
            {
                return "Sin alarma seleccionada";
            }

            return $"Alarma #{AlarmaSeleccionada.Id}";
        }
    }

    public string DetalleZona
    {
        get
        {
            if (AlarmaSeleccionada == null)
            {
                return "-";
            }

            return AlarmaSeleccionada.NombreZona;
        }
    }

    public string DetalleUrbanizacion
    {
        get
        {
            if (AlarmaSeleccionada == null)
            {
                return "-";
            }

            return AlarmaSeleccionada.NombreUrbanizacion;
        }
    }

    public string DetalleTipo
    {
        get
        {
            if (AlarmaSeleccionada == null)
            {
                return "-";
            }

            return AlarmaSeleccionada.TipoVisual;
        }
    }

    public string DetalleCoordenadas
    {
        get
        {
            if (AlarmaSeleccionada == null)
            {
                return "-";
            }

            return AlarmaSeleccionada.CoordenadasVisual;
        }
    }

    public string DetalleEstado
    {
        get
        {
            if (AlarmaSeleccionada == null)
            {
                return "-";
            }

            return AlarmaSeleccionada.EstadoVisual;
        }
    }

    public string TextoBotonEstadoAlarma
    {
        get
        {
            if (AlarmaSeleccionada == null)
            {
                return "Cambiar estado";
            }

            return AlarmaSeleccionada.Activa ? "Deshabilitar alarma" : "Habilitar alarma";
        }
    }

    public string TituloConfirmacionCambioEstado
    {
        get
        {
            if (AlarmaSeleccionada == null)
            {
                return "Confirmar cambio de estado";
            }

            return AlarmaSeleccionada.Activa
                ? "Confirmar deshabilitación"
                : "Confirmar habilitación";
        }
    }

    public string TextoConfirmacionCambioEstado
    {
        get
        {
            if (AlarmaSeleccionada == null)
            {
                return "Seleccione una alarma para cambiar su estado.";
            }

            if (AlarmaSeleccionada.Activa)
            {
                return $"Va a deshabilitar la alarma #{AlarmaSeleccionada.Id}. Una alarma inactiva no debería generar activaciones ni incidencias. Para confirmar, escriba el ID exacto.";
            }

            return $"Va a habilitar la alarma #{AlarmaSeleccionada.Id}. La alarma volverá a poder generar activaciones. Para confirmar, escriba el ID exacto.";
        }
    }

    public string TextoBotonConfirmarCambioEstado
    {
        get
        {
            if (AlarmaSeleccionada == null)
            {
                return "Confirmar";
            }

            return AlarmaSeleccionada.Activa ? "Deshabilitar" : "Habilitar";
        }
    }

    public async Task CargarAlarmasAsync()
    {
        long? seleccionAnterior = AlarmaSeleccionada?.Id;
        try
        {
            EstaCargando = true;
            EstadoCarga = "Cargando alarmas desde la API...";

            AlarmasFiltradas.Clear();

            string? busqueda = string.IsNullOrWhiteSpace(TextoBusqueda) ? null : TextoBusqueda.Trim();
            string? urb = UrbanizacionFiltroSeleccionada == "Todas" ? null : UrbanizacionFiltroSeleccionada;
            string? tipo = TipoFiltroSeleccionado == "Todos" ? null : TipoFiltroSeleccionado;
            string? activacion = ActivacionFiltroSeleccionada == "Todas" ? null : ActivacionFiltroSeleccionada;
            string? estado = EstadoFiltroSeleccionado == "Todas" ? null : EstadoFiltroSeleccionado;

            // Filtros y paginación en servidor; estadísticas embebidas.
            AlarmaListadoRespuesta r = await _apiService.GetListadoAsync(
                _paginaActual, TamanoPagina, busqueda, urb, tipo, activacion, estado);

            if (r.Content.Count == 0 && _paginaActual > 0) { _paginaActual--; await CargarAlarmasAsync(); return; }

            _totalPaginas = r.TotalPages;
            _totalElementos = r.TotalElements;
            _statTotal = (int)r.Estadisticas.Total;
            _statActivas = (int)r.Estadisticas.Activas;
            _statManuales = (int)r.Estadisticas.Manuales;

            foreach (AlarmaDto alarma in r.Content)
            {
                AlarmasFiltradas.Add(alarma);
            }

            ActualizarUrbanizacionesFiltro(r.OpcionesFiltro);

            AlarmaDto? preservada = null;
            foreach (AlarmaDto alarma in AlarmasFiltradas)
            {
                if (alarma.Id == seleccionAnterior) { preservada = alarma; break; }
            }
            AlarmaSeleccionada = preservada ?? (AlarmasFiltradas.Count > 0 ? AlarmasFiltradas[0] : null);
            RefrescarTotales();
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            EstadoCarga = $"Error cargando alarmas: {ex.Message}";

            _ = MostrarMensajeTemporalAsync(
                $"Error cargando alarmas: {ex.Message}",
                ColorError);
        }
        finally
        {
            EstaCargando = false;
        }
    }

    private async Task VerActivacionesAsync()
    {
        if (AlarmaSeleccionada == null)
        {
            return;
        }

        MostrarActivaciones = true;
        OnPropertyChanged(nameof(TituloActivaciones));

        try
        {
            CargandoActivaciones = true;
            MensajeActivaciones = "Cargando activaciones...";

            List<AlarmaActivaDto> activaciones =
                await _activacionesApi.GetPorAlarmaAsync(AlarmaSeleccionada.Id);

            ActivacionesAlarma.Clear();

            foreach (AlarmaActivaDto activacion in activaciones)
            {
                ActivacionesAlarma.Add(activacion);
            }

            MensajeActivaciones = ActivacionesAlarma.Count == 0
                ? "Esta alarma no tiene activaciones registradas."
                : string.Empty;
        }
        catch (Exception ex)
        {
            ActivacionesAlarma.Clear();
            MensajeActivaciones = $"Error cargando activaciones: {ex.Message}";
        }
        finally
        {
            CargandoActivaciones = false;
        }
    }

    private void CerrarActivaciones()
    {
        MostrarActivaciones = false;
        ActivacionesAlarma.Clear();
        MensajeActivaciones = string.Empty;
    }

    private void AbrirConfirmacionCambioEstado()
    {
        if (AlarmaSeleccionada == null)
        {
            return;
        }

        ConfirmacionCambioEstadoId = string.Empty;
        MostrarConfirmacionCambioEstado = true;

        _ = MostrarMensajeTemporalAsync(
            $"Para continuar, escriba el ID de la alarma: {AlarmaSeleccionada.Id}",
            ColorAviso);
    }

    private void CancelarCambioEstado()
    {
        ConfirmacionCambioEstadoId = string.Empty;
        MostrarConfirmacionCambioEstado = false;
    }

    private async Task ConfirmarCambioEstadoAsync()
    {
        if (AlarmaSeleccionada == null)
        {
            return;
        }

        string idEsperado = AlarmaSeleccionada.Id.ToString();

        if (!string.Equals(ConfirmacionCambioEstadoId.Trim(), idEsperado, StringComparison.Ordinal))
        {
            await MostrarMensajeTemporalAsync(
                $"Confirmación incorrecta. Debe escribir exactamente: {idEsperado}",
                ColorError);

            return;
        }

        try
        {
            EstaCargando = true;

            bool nuevoEstado = !AlarmaSeleccionada.Activa;

            AlarmaDto? alarmaActualizada = await CambiarEstadoAlarmaAsync(
                AlarmaSeleccionada.Id,
                nuevoEstado);

            if (alarmaActualizada != null)
            {
                int indice = Alarmas.IndexOf(AlarmaSeleccionada);

                if (indice >= 0)
                {
                    Alarmas[indice] = alarmaActualizada;
                }

                AlarmaSeleccionada = alarmaActualizada;
            }
            else
            {
                AlarmaSeleccionada.Activa = nuevoEstado;
            }

            MostrarConfirmacionCambioEstado = false;
            ConfirmacionCambioEstadoId = string.Empty;

            await CargarAlarmasAsync();

            string accion = nuevoEstado ? "habilitada" : "deshabilitada";

            await MostrarMensajeTemporalAsync(
                $"Alarma #{AlarmaSeleccionada?.Id} {accion} correctamente",
                ColorCorrecto);
        }
        catch (Exception ex)
        {
            await MostrarMensajeTemporalAsync(
                $"Error cambiando estado de alarma: {ex.Message}",
                ColorError);
        }
        finally
        {
            EstaCargando = false;
        }
    }

    private async Task<AlarmaDto?> CambiarEstadoAlarmaAsync(long id, bool activa)
    {
        return await _apiService.ChangeStateAsync(id, activa);
    }

    private bool PuedeAbrirConfirmacionCambioEstado()
    {
        return AlarmaSeleccionada != null;
    }

    private bool PuedeConfirmarCambioEstado()
    {
        return AlarmaSeleccionada != null &&
               MostrarConfirmacionCambioEstado &&
               !string.IsNullOrWhiteSpace(ConfirmacionCambioEstadoId);
    }

    // Los filtros se aplican en SERVIDOR: cualquier cambio recarga desde la 1ª página.
    private void AplicarFiltros()
    {
        _paginaActual = 0;
        _ = CargarAlarmasAsync();
    }

    /// <summary>Puebla el combo de urbanizaciones con las opciones que devuelve el
    /// servidor (todas, no solo las de la página), preservando la selección.</summary>
    private void ActualizarUrbanizacionesFiltro(System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<string>> opciones)
    {
        if (opciones == null
            || !opciones.TryGetValue("urbanizaciones", out System.Collections.Generic.List<string>? nombres))
        {
            return;
        }

        string actual = UrbanizacionFiltroSeleccionada;

        _actualizandoCombo = true;
        UrbanizacionesFiltro.Clear();
        UrbanizacionesFiltro.Add("Todas");
        foreach (string nombre in nombres)
        {
            UrbanizacionesFiltro.Add(nombre);
        }
        _actualizandoCombo = false;

        _urbanizacionFiltroSeleccionada = UrbanizacionesFiltro.Contains(actual) ? actual : "Todas";
        OnPropertyChanged(nameof(UrbanizacionFiltroSeleccionada));
    }

    private void InicializarFiltros()
    {
        UrbanizacionesFiltro.Clear();
        UrbanizacionesFiltro.Add("Todas");

        TiposFiltro.Clear();
        TiposFiltro.Add("Todos");
        TiposFiltro.Add("Pánico");
        TiposFiltro.Add("Incendio");
        TiposFiltro.Add("Humo");
        TiposFiltro.Add("Intrusión");
        TiposFiltro.Add("Asistencia médica");
        TiposFiltro.Add("Avería técnica");
        TiposFiltro.Add("Caída");
        TiposFiltro.Add("Inactividad");
        TiposFiltro.Add("Sensor");
        TiposFiltro.Add("Test");

        ActivacionesFiltro.Clear();
        ActivacionesFiltro.Add("Todas");
        ActivacionesFiltro.Add("Manual");
        ActivacionesFiltro.Add("Automática");

        EstadosFiltro.Clear();
        EstadosFiltro.Add("Todas");
        EstadosFiltro.Add("Activas");
        EstadosFiltro.Add("Inactivas");

        UrbanizacionFiltroSeleccionada = "Todas";
        TipoFiltroSeleccionado = "Todos";
        ActivacionFiltroSeleccionada = "Todas";
        EstadoFiltroSeleccionado = "Todas";
    }

    private void LimpiarFiltros()
    {
        UrbanizacionFiltroSeleccionada = "Todas";
        TipoFiltroSeleccionado = "Todos";
        ActivacionFiltroSeleccionada = "Todas";
        EstadoFiltroSeleccionado = "Todas";
        TextoBusqueda = string.Empty;

        AplicarFiltros();
    }

    private void RefrescarTotales()
    {
        OnPropertyChanged(nameof(TotalAlarmas));
        OnPropertyChanged(nameof(TotalMostradas));
        OnPropertyChanged(nameof(TotalActivas));
        OnPropertyChanged(nameof(TotalInactivas));
        OnPropertyChanged(nameof(TotalManuales));
        OnPropertyChanged(nameof(TotalAutomaticas));
        OnPropertyChanged(nameof(TextoMostrando));
        RefrescarPaginacion();
    }

    private void RefrescarComandos()
    {
        if (AbrirConfirmacionCambioEstadoCommand is RelayCommand abrirCommand)
        {
            abrirCommand.RaiseCanExecuteChanged();
        }

        if (ConfirmarCambioEstadoCommand is AsyncRelayCommand confirmarCommand)
        {
            confirmarCommand.RaiseCanExecuteChanged();
        }
    }

    private Task MostrarMensajeTemporalAsync(string mensaje, IBrush color)
    {
        if (ReferenceEquals(color, ColorError))
            NotificationService.Error("Operación no completada", mensaje);
        else if (ReferenceEquals(color, ColorAviso))
            NotificationService.Aviso("Aviso", mensaje);
        else
            NotificationService.Exito("Operación realizada", mensaje);
        return Task.CompletedTask;
    }
}
