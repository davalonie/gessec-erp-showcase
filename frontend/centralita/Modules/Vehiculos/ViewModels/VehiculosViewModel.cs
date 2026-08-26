using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Input;
using centralita.Core.Services;
using centralita.Core.ViewModels;
using centralita.Modules.Vehiculos.Services;
using centralita.ViewModels;
using centralita.Core.Auth;

namespace centralita.Modules.Vehiculos.ViewModels;

public class VehiculosViewModel : ListadoPaginadoViewModel<VehiculoItem>
{
    private readonly VehiculosApiService _api;
    private readonly ISessionCoordinator _session;

    private VehiculoItem? _seleccionado;
    private string _textoBusqueda = string.Empty;


    // Formulario
    private bool _mostrarFormulario;
    private bool _esEdicion;
    private long? _idEnEdicion;
    private string _matricula = string.Empty;
    private string _marca = string.Empty;
    private string _modelo = string.Empty;
    private DateTime? _fechaMatriculacion;
    private string _detalles = string.Empty;
    private string _mensajeFormulario = string.Empty;
    private bool _mensajeFormularioVisible;

    // Confirmación de borrado
    private bool _mostrarConfirmacionBorrado;
    private string _motivoBaja = string.Empty;

    private string _mensaje = string.Empty;
    private bool _mensajeVisible;
    private int _versionMensaje;

    public VehiculosViewModel(VehiculosApiService api,ISessionCoordinator session)
    {
        _api = api;
        _session=session;
        Vehiculos = new ObservableCollection<VehiculoItem>();
        VehiculosFiltrados = new ObservableCollection<VehiculoItem>();

        LimpiarFiltrosCommand = new RelayCommand(LimpiarFiltros);
        NuevoCommand = new RelayCommand(AbrirNuevo);
        EditarCommand = new RelayCommand(AbrirEditar, () => Seleccionado != null);
        CancelarFormularioCommand = new RelayCommand(() => MostrarFormulario = false);
        GuardarCommand = new AsyncRelayCommand(GuardarAsync);

        PedirBorradoCommand = new RelayCommand(PedirBorrado, () => Seleccionado != null);
        CancelarBorradoCommand = new RelayCommand(() => MostrarConfirmacionBorrado = false);
        ConfirmarBorradoCommand = new AsyncRelayCommand(EliminarAsync);
        AbrirBajasCommand=new AsyncRelayCommand(AbrirBajasAsync);CerrarBajasCommand=new RelayCommand(()=>MostrarBajas=false);
        RegistrosBaja=[];
    }

    protected override Task RecargarAsync() => CargarAsync();

    public ObservableCollection<VehiculoItem> Vehiculos { get; }
    public ObservableCollection<VehiculoItem> VehiculosFiltrados { get; }

    public ICommand LimpiarFiltrosCommand { get; }
    public ICommand NuevoCommand { get; }
    public ICommand EditarCommand { get; }
    public ICommand CancelarFormularioCommand { get; }
    public ICommand GuardarCommand { get; }
    public ICommand PedirBorradoCommand { get; }
    public ICommand CancelarBorradoCommand { get; }
    public ICommand ConfirmarBorradoCommand { get; }
    public ICommand AbrirBajasCommand{get;}public ICommand CerrarBajasCommand{get;}
    public ObservableCollection<RegistroBajaItem> RegistrosBaja{get;}
    public bool EsAdmin=>_session.IsAdmin;
    private bool _mostrarBajas;public bool MostrarBajas{get=>_mostrarBajas;set=>SetProperty(ref _mostrarBajas,value);}
    private async Task AbrirBajasAsync(){if(!EsAdmin)return;MostrarBajas=true;await CargarBajasAsync();}
    private async Task CargarBajasAsync(){RegistrosBaja.Clear();foreach(VehiculoDto x in await _api.GetInactivosAsync())RegistrosBaja.Add(new(x.Id,x.Matricula,$"{x.Marca} {x.Modelo}",ReactivarAsync));}
    private async Task ReactivarAsync(long id){await _api.ReactivarAsync(id);await Task.WhenAll(CargarAsync(),CargarBajasAsync());}

    public VehiculoItem? Seleccionado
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
        : $"El vehículo {Seleccionado.Matricula} ({Seleccionado.Marca} {Seleccionado.Modelo}) dejará de estar disponible y conservará su historial.";
    public string MotivoBaja { get => _motivoBaja; set => SetProperty(ref _motivoBaja, value); }

    private void PedirBorrado()
    {
        MotivoBaja = string.Empty;
        MostrarConfirmacionBorrado = true;
    }

    public string TextoBusqueda
    {
        get => _textoBusqueda;
        set { if (SetProperty(ref _textoBusqueda, value)) DispararBusquedaConRetardo(); }
    }

    public int TotalVehiculos => _totalElementos;
    public string TextoMostrando =>
        _totalPaginas > 1
            ? $"Página {_paginaActual + 1} de {_totalPaginas} · {_totalElementos} vehículos"
            : $"{VehiculosFiltrados.Count} vehículos";

    // ---- Formulario ----
    public bool MostrarFormulario { get => _mostrarFormulario; set => SetProperty(ref _mostrarFormulario, value); }
    public bool EsEdicion { get => _esEdicion; private set { if (SetProperty(ref _esEdicion, value)) { OnPropertyChanged(nameof(TituloFormulario)); OnPropertyChanged(nameof(TextoBotonGuardar)); } } }
    public string TituloFormulario => EsEdicion ? "Editar vehículo" : "Nuevo vehículo";
    public string TextoBotonGuardar => EsEdicion ? "Guardar cambios" : "Crear vehículo";

    public string Matricula { get => _matricula; set => SetProperty(ref _matricula, value); }
    public string Marca { get => _marca; set => SetProperty(ref _marca, value); }
    public string Modelo { get => _modelo; set => SetProperty(ref _modelo, value); }
    public DateTime? FechaMatriculacion { get => _fechaMatriculacion; set => SetProperty(ref _fechaMatriculacion, value); }
    public string Detalles { get => _detalles; set => SetProperty(ref _detalles, value); }

    public string MensajeFormulario
    {
        get => _mensajeFormulario;
        set { if (SetProperty(ref _mensajeFormulario, value)) MensajeFormularioVisible = !string.IsNullOrWhiteSpace(value); }
    }
    public bool MensajeFormularioVisible { get => _mensajeFormularioVisible; set => SetProperty(ref _mensajeFormularioVisible, value); }

    public bool MostrarConfirmacionBorrado { get => _mostrarConfirmacionBorrado; set => SetProperty(ref _mostrarConfirmacionBorrado, value); }

    public string Mensaje { get => _mensaje; set => SetProperty(ref _mensaje, value); }
    public bool MensajeVisible { get => _mensajeVisible; set => SetProperty(ref _mensajeVisible, value); }

    public async Task CargarAsync()
    {
        long? seleccionAnterior = Seleccionado?.Id;
        try
        {
            string? busqueda = string.IsNullOrWhiteSpace(TextoBusqueda) ? null : TextoBusqueda.Trim();

            PaginaResponse<VehiculoDto> pagina =
                await _api.GetListadoAsync(_paginaActual, TamanoPagina, busqueda);

            if (pagina.Content.Count == 0 && _paginaActual > 0) { _paginaActual--; await CargarAsync(); return; }

            _totalPaginas = pagina.TotalPages;
            _totalElementos = pagina.TotalElements;

            Vehiculos.Clear();
            foreach (VehiculoDto dto in pagina.Content)
            {
                Vehiculos.Add(new VehiculoItem(dto));
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("Carga de vehículos", ex);
            NotificationService.Error("No se pudieron cargar los vehículos", ex.Message);
            Vehiculos.Clear();
            _totalPaginas = 0;
            _totalElementos = 0;
        }

        AplicarFiltros();
        VehiculoItem? preservado = null;
        foreach (VehiculoItem item in VehiculosFiltrados) if (item.Id == seleccionAnterior) { preservado = item; break; }
        Seleccionado = preservado ?? (VehiculosFiltrados.Count > 0 ? VehiculosFiltrados[0] : null);
        RefrescarTotales();
    }

    private void LimpiarFiltros()
    {
        _paginaActual = 0;
        _textoBusqueda = string.Empty;
        OnPropertyChanged(nameof(TextoBusqueda));
        _ = CargarAsync();
    }

    private void AplicarFiltros()
    {
        // La búsqueda se resuelve en servidor (LIKE en BD); aquí solo reflejamos la página.
        VehiculosFiltrados.Clear();

        foreach (VehiculoItem v in Vehiculos)
        {
            VehiculosFiltrados.Add(v);
        }

        if (Seleccionado != null && !VehiculosFiltrados.Contains(Seleccionado))
        {
            Seleccionado = VehiculosFiltrados.Count > 0 ? VehiculosFiltrados[0] : null;
        }

        RefrescarTotales();
    }

    private void RefrescarTotales()
    {
        OnPropertyChanged(nameof(TotalVehiculos));
        OnPropertyChanged(nameof(TextoMostrando));
        RefrescarPaginacion();
    }

    private void AbrirNuevo()
    {
        EsEdicion = false;
        _idEnEdicion = null;
        Matricula = string.Empty;
        Marca = string.Empty;
        Modelo = string.Empty;
        FechaMatriculacion = null;
        Detalles = string.Empty;
        MensajeFormulario = string.Empty;
        MostrarFormulario = true;
    }

    private void AbrirEditar()
    {
        if (Seleccionado == null)
        {
            return;
        }

        EsEdicion = true;
        _idEnEdicion = Seleccionado.Id;
        Matricula = Seleccionado.Matricula;
        Marca = Seleccionado.Marca;
        Modelo = Seleccionado.Modelo;
        FechaMatriculacion = Seleccionado.FechaMatriculacionEditable;
        Detalles = Seleccionado.Detalles;
        MensajeFormulario = string.Empty;
        MostrarFormulario = true;
    }

    private async Task GuardarAsync()
    {
        string? errorValidacion = Validacion.Vehiculo(Matricula, Marca, Modelo, Detalles);
        if (errorValidacion != null)
        {
            MensajeFormulario = errorValidacion;
            return;
        }

        string? fechaIso = FechaMatriculacion?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        VehiculoRequest peticion = new VehiculoRequest
        {
            Matricula = Matricula.Trim(),
            Marca = Marca.Trim(),
            Modelo = Modelo.Trim(),
            FechaMatriculacion = fechaIso,
            Detalles = string.IsNullOrWhiteSpace(Detalles) ? null : Detalles.Trim()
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
                VehiculoDto? creado = await _api.CrearAsync(peticion);
                idParaReseleccion = creado?.Id;
            }

            MostrarFormulario = false;
            await CargarAsync();

            if (idParaReseleccion != null)
            {
                foreach (VehiculoItem v in VehiculosFiltrados)
                {
                    if (v.Id == idParaReseleccion)
                    {
                        Seleccionado = v;
                        break;
                    }
                }
            }

            MostrarMensaje(EsEdicion ? "Vehículo actualizado." : "Vehículo creado.");
        }
        catch (Exception ex)
        {
            MensajeFormulario = ex.Message;
        }
    }

    private async Task EliminarAsync()
    {
        if (Seleccionado == null)
        {
            return;
        }

        try
        {
            if (string.IsNullOrWhiteSpace(MotivoBaja)) { MostrarMensaje("Indica el motivo de la baja."); return; }
            await _api.DarDeBajaAsync(Seleccionado.Id, MotivoBaja.Trim());
            MostrarConfirmacionBorrado = false;
            await CargarAsync();
            MostrarMensaje("Vehículo dado de baja.");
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

public class VehiculoItem
{
    private readonly VehiculoDto _dto;

    public VehiculoItem(VehiculoDto dto)
    {
        _dto = dto;
    }

    public long Id => _dto.Id;
    public string Matricula => _dto.Matricula;
    public string Marca => _dto.Marca;
    public string Modelo => _dto.Modelo;
    public string Detalles => _dto.Detalles ?? string.Empty;
    public string MarcaModelo => $"{Marca} {Modelo}".Trim();
    public string FechaMatriculacion => Fecha(_dto.FechaMatriculacion);
    public DateTime? FechaMatriculacionEditable =>
        !string.IsNullOrWhiteSpace(_dto.FechaMatriculacion) && DateTime.TryParse(_dto.FechaMatriculacion, out DateTime f)
            ? f.Date
            : null;
    public string DetallesVisual => string.IsNullOrWhiteSpace(Detalles) ? "-" : Detalles;

    private static string Fecha(string? iso) =>
        !string.IsNullOrWhiteSpace(iso) && DateTime.TryParse(iso, out DateTime f) ? f.ToString("dd/MM/yyyy") : "-";
}
