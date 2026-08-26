using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using centralita.Core.Services;
using centralita.Core.ViewModels;
using centralita.Modules.Residentes.Services;
using centralita.Core.Models;
using centralita.ViewModels;
using centralita.Core.Auth;

namespace centralita.Modules.Residentes.ViewModels;

public class ResidentesViewModel : ListadoPaginadoViewModel<ResidenteItem>
{
    private readonly ResidentesApiService _api;
    private readonly ISessionCoordinator _session;

    private ResidenteItem? _seleccionado;
    private string _textoBusqueda = string.Empty;
    private long _versionCarga;

    // Formulario
    private bool _mostrarFormulario;
    private bool _esEdicion;
    private long? _idEnEdicion;
    private string _nif = string.Empty;
    private string _nombre = string.Empty;
    private string _apellidos = string.Empty;
    private string _telefono = string.Empty;
    private UrbanizacionReferenciaDto? _urbanizacionSeleccionada;
    private ResidenciaOpcionDto? _residenciaSeleccionada;
    private string _mensajeFormulario = string.Empty;
    private bool _mensajeFormularioVisible;
    private bool _cargandoOpcionesFormulario;

    private bool _mostrarConfirmacionBorrado;
    private string _motivoBaja = string.Empty;
    private string _mensaje = string.Empty;
    private bool _mensajeVisible;
    private int _versionMensaje;

    private bool _urbanizacionesCargadas;
    private int _versionCargaResidencias;

    public ResidentesViewModel(ResidentesApiService api,ISessionCoordinator session)
    {
        _api = api;
        _session=session;
        Residentes = new ObservableCollection<ResidenteItem>();
        Urbanizaciones = new ObservableCollection<UrbanizacionReferenciaDto>();
        ResidenciasDisponibles = new ObservableCollection<ResidenciaOpcionDto>();

        LimpiarFiltrosCommand = new RelayCommand(LimpiarFiltros);
        NuevoCommand = new RelayCommand(AbrirNuevo);
        EditarCommand = new RelayCommand(AbrirEditar, () => Seleccionado != null);
        CancelarFormularioCommand = new RelayCommand(CancelarFormulario);
        GuardarCommand = new AsyncRelayCommand(GuardarAsync);
        PedirBorradoCommand = new RelayCommand(PedirBorrado, () => Seleccionado != null);
        CancelarBorradoCommand = new RelayCommand(() => MostrarConfirmacionBorrado = false);
        ConfirmarBorradoCommand = new AsyncRelayCommand(EliminarAsync);
        AbrirBajasCommand=new AsyncRelayCommand(AbrirBajasAsync);CerrarBajasCommand=new RelayCommand(()=>MostrarBajas=false);RegistrosBaja=[];
    }

    protected override Task RecargarAsync() => CargarAsync();

    public ObservableCollection<ResidenteItem> Residentes { get; }
    public ObservableCollection<UrbanizacionReferenciaDto> Urbanizaciones { get; }
    public ObservableCollection<ResidenciaOpcionDto> ResidenciasDisponibles { get; }

    public ICommand LimpiarFiltrosCommand { get; }
    public ICommand NuevoCommand { get; }
    public ICommand EditarCommand { get; }
    public ICommand CancelarFormularioCommand { get; }
    public ICommand GuardarCommand { get; }
    public ICommand PedirBorradoCommand { get; }
    public ICommand CancelarBorradoCommand { get; }
    public ICommand ConfirmarBorradoCommand { get; }
    public ICommand AbrirBajasCommand{get;}public ICommand CerrarBajasCommand{get;}public ObservableCollection<RegistroBajaItem> RegistrosBaja{get;}
    public bool EsAdmin=>_session.IsAdmin;private bool _mostrarBajas;public bool MostrarBajas{get=>_mostrarBajas;set=>SetProperty(ref _mostrarBajas,value);}
    private async Task AbrirBajasAsync(){if(!EsAdmin)return;MostrarBajas=true;await CargarBajasAsync();}
    private async Task CargarBajasAsync(){RegistrosBaja.Clear();foreach(ResidenteDto x in await _api.GetInactivosAsync())RegistrosBaja.Add(new(x.Id,$"{x.Nombre} {x.Apellidos}".Trim(),x.Nif,ReactivarAsync));}
    private async Task ReactivarAsync(long id){await _api.ReactivarAsync(id);await Task.WhenAll(CargarAsync(),CargarBajasAsync());}

    public ResidenteItem? Seleccionado
    {
        get => _seleccionado;
        set
        {
            if (SetProperty(ref _seleccionado, value))
            {
                OnPropertyChanged(nameof(HaySeleccion));
                OnPropertyChanged(nameof(TextoConfirmacionBorrado));
                (EditarCommand as RelayCommand)?.RaiseCanExecuteChanged();
                (PedirBorradoCommand as RelayCommand)?.RaiseCanExecuteChanged();
                MostrarConfirmacionBorrado = false;
            }
        }
    }

    public bool HaySeleccion => Seleccionado != null;
    public string TextoConfirmacionBorrado => Seleccionado == null
        ? "El registro conservará su historial."
        : $"{Seleccionado.NombreCompleto} ({Seleccionado.Nif}) dejará de estar disponible, conservando su historial.";
    public string MotivoBaja { get => _motivoBaja; set => SetProperty(ref _motivoBaja, value); }

    private void PedirBorrado()
    {
        MotivoBaja = string.Empty;
        MostrarConfirmacionBorrado = true;
    }

    public string TextoBusqueda
    {
        get => _textoBusqueda;
        set
        {
            if (SetProperty(ref _textoBusqueda, value))
            {
                // Invalida inmediatamente cualquier respuesta iniciada antes de
                // escribir, incluso durante el intervalo del debounce.
                Interlocked.Increment(ref _versionCarga);
                DispararBusquedaConRetardo();
            }
        }
    }

    public int TotalResidentes => _totalElementos;

    public string TextoMostrando =>
        _totalPaginas > 1
            ? $"Página {_paginaActual + 1} de {_totalPaginas} · {_totalElementos} residentes"
            : $"{Residentes.Count} residentes";

    // ---- Formulario ----
    public bool MostrarFormulario { get => _mostrarFormulario; set => SetProperty(ref _mostrarFormulario, value); }
    public bool EsEdicion { get => _esEdicion; private set { if (SetProperty(ref _esEdicion, value)) { OnPropertyChanged(nameof(TituloFormulario)); OnPropertyChanged(nameof(TextoBotonGuardar)); } } }
    public string TituloFormulario => EsEdicion ? "Editar residente" : "Nuevo residente";
    public string TextoBotonGuardar => EsEdicion ? "Guardar cambios" : "Crear residente";

    public string Nif { get => _nif; set => SetProperty(ref _nif, value); }
    public string Nombre { get => _nombre; set => SetProperty(ref _nombre, value); }
    public string Apellidos { get => _apellidos; set => SetProperty(ref _apellidos, value); }
    public string Telefono { get => _telefono; set => SetProperty(ref _telefono, value); }
    public UrbanizacionReferenciaDto? UrbanizacionSeleccionada
    {
        get => _urbanizacionSeleccionada;
        set
        {
            if (SetProperty(ref _urbanizacionSeleccionada, value))
                _ = CargarResidenciasDeUrbanizacionAsync(value?.Id, null);
        }
    }
    public ResidenciaOpcionDto? ResidenciaSeleccionada { get => _residenciaSeleccionada; set => SetProperty(ref _residenciaSeleccionada, value); }

    public string MensajeFormulario
    {
        get => _mensajeFormulario;
        set { if (SetProperty(ref _mensajeFormulario, value)) MensajeFormularioVisible = !string.IsNullOrWhiteSpace(value); }
    }
    public bool MensajeFormularioVisible { get => _mensajeFormularioVisible; set => SetProperty(ref _mensajeFormularioVisible, value); }
    public bool CargandoOpcionesFormulario { get => _cargandoOpcionesFormulario; set => SetProperty(ref _cargandoOpcionesFormulario, value); }

    public bool MostrarConfirmacionBorrado { get => _mostrarConfirmacionBorrado; set => SetProperty(ref _mostrarConfirmacionBorrado, value); }
    public string Mensaje { get => _mensaje; set => SetProperty(ref _mensaje, value); }
    public bool MensajeVisible { get => _mensajeVisible; set => SetProperty(ref _mensajeVisible, value); }

    private void CancelarFormulario()
    {
        _versionCargaResidencias++;
        CargandoOpcionesFormulario = false;
        MostrarFormulario = false;
    }

    public async Task CargarAsync()
    {
        long version = Interlocked.Increment(ref _versionCarga);
        long? seleccionAnterior = Seleccionado?.Id;
        try
        {
            string? busqueda = string.IsNullOrWhiteSpace(TextoBusqueda) ? null : TextoBusqueda.Trim();
            PaginaResponse<ResidenteDto> pagina = await _api.GetListadoAsync(_paginaActual, TamanoPagina, busqueda);

            if (pagina.Content.Count == 0 && _paginaActual > 0) { _paginaActual--; await CargarAsync(); return; }

            // Un refresco automático o una búsqueda anterior no puede sustituir
            // los datos correspondientes al texto que está viendo el usuario.
            if (version != Interlocked.Read(ref _versionCarga)) return;

            _totalPaginas = pagina.TotalPages;
            _totalElementos = pagina.TotalElements;

            Residentes.Clear();
            foreach (ResidenteDto dto in pagina.Content)
            {
                Residentes.Add(new ResidenteItem(dto));
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            if (version != Interlocked.Read(ref _versionCarga)) return;
            AppLog.Error("Carga de residentes", ex);
            NotificationService.Error("No se pudieron cargar los residentes", ex.Message);
            Residentes.Clear();
            _totalPaginas = 0;
            _totalElementos = 0;
        }

        ResidenteItem? preservado = null;
        foreach (ResidenteItem item in Residentes) if (item.Id == seleccionAnterior) { preservado = item; break; }
        Seleccionado = preservado ?? (Residentes.Count > 0 ? Residentes[0] : null);
        RefrescarTotales();
    }

    private async Task GarantizarUrbanizacionesAsync()
    {
        if (_urbanizacionesCargadas) return;
        List<UrbanizacionReferenciaDto> lista = await _api.GetUrbanizacionesAsync();
        Urbanizaciones.Clear();
        foreach (UrbanizacionReferenciaDto urbanizacion in lista) Urbanizaciones.Add(urbanizacion);
        _urbanizacionesCargadas = true;
    }

    private async Task CargarResidenciasDeUrbanizacionAsync(long? urbanizacionId, long? residenciaASeleccionar)
    {
        int version = ++_versionCargaResidencias;
        ResidenciasDisponibles.Clear();
        ResidenciaSeleccionada = null;
        if (urbanizacionId is null) return;
        CargandoOpcionesFormulario = true;
        try
        {
            List<ResidenciaOpcionDto> residencias = await _api.GetResidenciasAsync(urbanizacionId.Value);
            if (version != _versionCargaResidencias) return;
            foreach (ResidenciaOpcionDto residencia in residencias) ResidenciasDisponibles.Add(residencia);
            ResidenciaSeleccionada = residenciaASeleccionar is null
                ? ResidenciasDisponibles.Count > 0 ? ResidenciasDisponibles[0] : null
                : ResidenciasDisponibles.FirstOrDefault(r => r.Id == residenciaASeleccionar.Value);
        }
        catch (Exception ex)
        {
            if (version == _versionCargaResidencias)
                NotificationService.Error("No se pudieron cargar las residencias", ex.Message);
        }
        finally { if (version == _versionCargaResidencias) CargandoOpcionesFormulario = false; }
    }

    private void LimpiarFiltros()
    {
        _paginaActual = 0;
        _textoBusqueda = string.Empty;
        Interlocked.Increment(ref _versionCarga);
        OnPropertyChanged(nameof(TextoBusqueda));
        _ = CargarAsync();
    }

    private void RefrescarTotales()
    {
        OnPropertyChanged(nameof(TotalResidentes));
        OnPropertyChanged(nameof(TextoMostrando));
        RefrescarPaginacion();
    }

    private void AbrirNuevo()
    {
        EsEdicion = false;
        _idEnEdicion = null;
        Nif = Nombre = Apellidos = Telefono = string.Empty;
        MensajeFormulario = string.Empty;
        MostrarFormulario = true;
        CargandoOpcionesFormulario = true;
        _ = CompletarAperturaNuevoAsync();
    }

    private async Task CompletarAperturaNuevoAsync()
    {
        try
        {
            await GarantizarUrbanizacionesAsync();
            if (MostrarFormulario && !EsEdicion)
            {
                _urbanizacionSeleccionada = Urbanizaciones.Count > 0 ? Urbanizaciones[0] : null;
                OnPropertyChanged(nameof(UrbanizacionSeleccionada));
                await CargarResidenciasDeUrbanizacionAsync(_urbanizacionSeleccionada?.Id, null);
            }
        }
        catch (Exception ex) { NotificationService.Error("No se pudieron cargar las urbanizaciones", ex.Message); }
        finally { CargandoOpcionesFormulario = false; }
    }

    private void AbrirEditar()
    {
        if (Seleccionado == null) return;
        ResidenteItem actual = Seleccionado;
        EsEdicion = true;
        _idEnEdicion = actual.Id;
        Nif = actual.Nif;
        Nombre = actual.Nombre;
        Apellidos = actual.Apellidos;
        Telefono = actual.Telefono;
        MensajeFormulario = string.Empty;
        MostrarFormulario = true;
        CargandoOpcionesFormulario = true;
        _ = CompletarAperturaEdicionAsync(actual);
    }

    private async Task CompletarAperturaEdicionAsync(ResidenteItem actual)
    {
        try { await GarantizarUrbanizacionesAsync(); }
        catch (Exception ex)
        {
            NotificationService.Error("No se pudieron cargar las urbanizaciones", ex.Message);
            CargandoOpcionesFormulario = false;
            return;
        }
        if (!MostrarFormulario || _idEnEdicion != actual.Id) return;

        UrbanizacionReferenciaDto? urbanizacionActual = null;
        foreach (UrbanizacionReferenciaDto urbanizacion in Urbanizaciones)
        {
            if (urbanizacion.Id == actual.UrbanizacionId)
            {
                urbanizacionActual = urbanizacion;
                break;
            }
        }
        _urbanizacionSeleccionada = urbanizacionActual;
        OnPropertyChanged(nameof(UrbanizacionSeleccionada));
        await CargarResidenciasDeUrbanizacionAsync(urbanizacionActual?.Id, actual.ResidenciaId);
    }

    private async Task GuardarAsync()
    {
        string? errorValidacion = Validacion.Residente(Nif, Nombre, Apellidos, Telefono);
        if (errorValidacion != null)
        {
            MensajeFormulario = errorValidacion;
            return;
        }
        if (ResidenciaSeleccionada == null)
        {
            MensajeFormulario = "Selecciona la residencia del residente.";
            return;
        }

        ResidenteRequest peticion = new ResidenteRequest
        {
            Nif = Nif.Trim(),
            Nombre = Nombre.Trim(),
            Apellidos = Apellidos.Trim(),
            Telefono = Telefono.Trim(),
            ResidenciaId = ResidenciaSeleccionada.Id
        };

        try
        {
            long? idParaReseleccion;
            if (EsEdicion && _idEnEdicion != null)
            {
                await _api.ActualizarAsync(_idEnEdicion.Value, peticion);
                idParaReseleccion = _idEnEdicion;
            }
            else
            {
                ResidenteDto? creado = await _api.CrearAsync(peticion);
                idParaReseleccion = creado?.Id;
            }

            MostrarFormulario = false;
            await CargarAsync();

            if (idParaReseleccion != null)
            {
                foreach (ResidenteItem r in Residentes)
                {
                    if (r.Id == idParaReseleccion) { Seleccionado = r; break; }
                }
            }

            MostrarMensaje(EsEdicion ? "Residente actualizado." : "Residente creado.");
        }
        catch (Exception ex)
        {
            MensajeFormulario = ex.Message;
        }
    }

    private async Task EliminarAsync()
    {
        if (Seleccionado == null) return;
        try
        {
            if (string.IsNullOrWhiteSpace(MotivoBaja)) { MostrarMensaje("Indica el motivo de la baja."); return; }
            await _api.DarDeBajaAsync(Seleccionado.Id, MotivoBaja.Trim());
            MostrarConfirmacionBorrado = false;
            await CargarAsync();
            MostrarMensaje("Residente dado de baja.");
        }
        catch (Exception ex)
        {
            MostrarConfirmacionBorrado = false;
            MostrarMensaje(ex.Message);
        }
    }

    private void MostrarMensaje(string mensaje)
    {
        Mensaje = mensaje;
        MensajeVisible = true;
        _ = OcultarMensajeAsync(++_versionMensaje);
    }

    private async Task OcultarMensajeAsync(int version)
    {
        await Task.Delay(TimeSpan.FromSeconds(10));
        if (version == _versionMensaje) MensajeVisible = false;
    }
}

public class ResidenteItem
{
    private readonly ResidenteDto _dto;

    public ResidenteItem(ResidenteDto dto) { _dto = dto; }

    public long Id => _dto.Id;
    public string Nif => _dto.Nif;
    public string Nombre => _dto.Nombre;
    public string Apellidos => _dto.Apellidos;
    public string Telefono => _dto.Telefono ?? string.Empty;
    public string TelefonoVisual => string.IsNullOrWhiteSpace(Telefono) ? "-" : Telefono;
    public string NombreCompleto => $"{Nombre} {Apellidos}".Trim();

    public long ResidenciaId => _dto.Residencia?.Id ?? 0;
    public long UrbanizacionId => _dto.Residencia?.Urbanizacion?.Id ?? 0;
    public string Direccion => _dto.Residencia?.Direccion ?? "-";
    public string Urbanizacion => _dto.Residencia?.NombreUrbanizacion ?? "-";
    public string ResidenciaVisual => _dto.Residencia != null ? _dto.Residencia.Etiqueta : "-";
}
