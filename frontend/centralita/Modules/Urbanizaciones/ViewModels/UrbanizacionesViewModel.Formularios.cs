using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Input;
using centralita.Modules.Urbanizaciones.Services;
using centralita.Core.Models;
using centralita.ViewModels;

namespace centralita.Modules.Urbanizaciones.ViewModels;

// Formularios de creación: nueva urbanización y asignación de contrato.
public partial class UrbanizacionesViewModel
{
    // ---- Historial de contratos ----
    private bool _mostrarHistorialContratos;

    public ObservableCollection<ContratoHistorialItem> ContratosHistorial { get; } = new();

    public bool MostrarHistorialContratos
    {
        get => _mostrarHistorialContratos;
        set => SetProperty(ref _mostrarHistorialContratos, value);
    }

    public string TituloHistorialContratos =>
        Seleccionada == null ? "Historial de contratos" : $"Contratos de {Seleccionada.Nombre}";

    // ---- Nueva urbanización ----
    private bool _mostrarFormularioNuevaUrbanizacion;
    private string _nombreNuevaUrbanizacion = string.Empty;
    private string _mensajeNuevaUrbanizacion = string.Empty;
    private bool _mensajeNuevaUrbanizacionVisible;

    // ---- Asignar contrato ----
    private bool _mostrarFormularioContrato;
    private string _contratoNumPatrullas = "7";
    private string _contratoTiempoRespuesta = "15";
    private string _contratoPenalizacion = "1000";
    private DateTime? _contratoFechaInicio;
    private DateTime? _contratoFechaFin;
    private string _mensajeContrato = string.Empty;
    private bool _mensajeContratoVisible;

    private void InicializarFormularios()
    {
        _contratoFechaInicio = _clock.Today;
        _contratoFechaFin = _clock.Today.AddYears(1);
        AbrirNuevaUrbanizacionCommand = new RelayCommand(AbrirNuevaUrbanizacion);
        CancelarNuevaUrbanizacionCommand = new RelayCommand(CancelarNuevaUrbanizacion);
        GuardarNuevaUrbanizacionCommand = new AsyncRelayCommand(GuardarNuevaUrbanizacionAsync);

        AbrirAsignarContratoCommand = new RelayCommand(AbrirAsignarContrato);
        CancelarAsignarContratoCommand = new RelayCommand(CancelarAsignarContrato);
        GuardarAsignarContratoCommand = new AsyncRelayCommand(GuardarAsignarContratoAsync);

        AbrirHistorialContratosCommand = new AsyncRelayCommand(AbrirHistorialContratosAsync);
        CerrarHistorialContratosCommand = new RelayCommand(() => MostrarHistorialContratos = false);
    }

    public ICommand AbrirHistorialContratosCommand { get; private set; } = null!;
    public ICommand CerrarHistorialContratosCommand { get; private set; } = null!;

    private async Task AbrirHistorialContratosAsync()
    {
        if (Seleccionada == null)
        {
            return;
        }

        OnPropertyChanged(nameof(TituloHistorialContratos));
        ContratosHistorial.Clear();
        MostrarHistorialContratos = true;

        List<ContratoApiDto> contratos = await _api.GetContratosAsync(Seleccionada.Id);

        // Más recientes primero.
        contratos.Sort((a, b) => string.CompareOrdinal(b.FechaContratacion ?? "", a.FechaContratacion ?? ""));

        foreach (ContratoApiDto c in contratos)
        {
            ContratosHistorial.Add(new ContratoHistorialItem(c,_clock.Today));
        }
    }

    public ICommand AbrirNuevaUrbanizacionCommand { get; private set; } = null!;
    public ICommand CancelarNuevaUrbanizacionCommand { get; private set; } = null!;
    public ICommand GuardarNuevaUrbanizacionCommand { get; private set; } = null!;

    public ICommand AbrirAsignarContratoCommand { get; private set; } = null!;
    public ICommand CancelarAsignarContratoCommand { get; private set; } = null!;
    public ICommand GuardarAsignarContratoCommand { get; private set; } = null!;

    // ---- Propiedades: nueva urbanización ----

    public bool MostrarFormularioNuevaUrbanizacion
    {
        get => _mostrarFormularioNuevaUrbanizacion;
        set => SetProperty(ref _mostrarFormularioNuevaUrbanizacion, value);
    }

    public string NombreNuevaUrbanizacion
    {
        get => _nombreNuevaUrbanizacion;
        set => SetProperty(ref _nombreNuevaUrbanizacion, value);
    }

    public string MensajeNuevaUrbanizacion
    {
        get => _mensajeNuevaUrbanizacion;
        set
        {
            if (SetProperty(ref _mensajeNuevaUrbanizacion, value))
            {
                MensajeNuevaUrbanizacionVisible = !string.IsNullOrWhiteSpace(value);
            }
        }
    }

    public bool MensajeNuevaUrbanizacionVisible
    {
        get => _mensajeNuevaUrbanizacionVisible;
        set => SetProperty(ref _mensajeNuevaUrbanizacionVisible, value);
    }

    // ---- Propiedades: contrato ----

    public bool MostrarFormularioContrato
    {
        get => _mostrarFormularioContrato;
        set => SetProperty(ref _mostrarFormularioContrato, value);
    }

    public string ContratoNumPatrullas
    {
        get => _contratoNumPatrullas;
        set => SetProperty(ref _contratoNumPatrullas, value);
    }

    public string ContratoTiempoRespuesta
    {
        get => _contratoTiempoRespuesta;
        set => SetProperty(ref _contratoTiempoRespuesta, value);
    }

    public string ContratoPenalizacion
    {
        get => _contratoPenalizacion;
        set => SetProperty(ref _contratoPenalizacion, value);
    }

    public DateTime? ContratoFechaInicio
    {
        get => _contratoFechaInicio;
        set => SetProperty(ref _contratoFechaInicio, value);
    }

    public DateTime? ContratoFechaFin
    {
        get => _contratoFechaFin;
        set => SetProperty(ref _contratoFechaFin, value);
    }

    public string TituloFormularioContrato =>
        Seleccionada == null ? "Asignar contrato" : $"Asignar contrato a {Seleccionada.Nombre}";

    public string MensajeContrato
    {
        get => _mensajeContrato;
        set
        {
            if (SetProperty(ref _mensajeContrato, value))
            {
                MensajeContratoVisible = !string.IsNullOrWhiteSpace(value);
            }
        }
    }

    public bool MensajeContratoVisible
    {
        get => _mensajeContratoVisible;
        set => SetProperty(ref _mensajeContratoVisible, value);
    }

    // ---- Nueva urbanización ----

    private void AbrirNuevaUrbanizacion()
    {
        NombreNuevaUrbanizacion = string.Empty;
        MensajeNuevaUrbanizacion = string.Empty;
        MostrarFormularioNuevaUrbanizacion = true;
    }

    private void CancelarNuevaUrbanizacion()
    {
        MostrarFormularioNuevaUrbanizacion = false;
        NombreNuevaUrbanizacion = string.Empty;
        MensajeNuevaUrbanizacion = string.Empty;
    }

    private async Task GuardarNuevaUrbanizacionAsync()
    {
        string nombre = NombreNuevaUrbanizacion.Trim();

        if (string.IsNullOrWhiteSpace(nombre))
        {
            MensajeNuevaUrbanizacion = "Introduzca un nombre para la urbanización.";
            return;
        }

        try
        {
            UrbanizacionReferenciaDto? creada = await _api.CrearUrbanizacionAsync(nombre);

            MostrarFormularioNuevaUrbanizacion = false;
            MensajeNuevaUrbanizacion = string.Empty;

            await CargarAsync();

            if (creada != null)
            {
                foreach (UrbanizacionResumen u in Urbanizaciones)
                {
                    if (u.Id == creada.Id)
                    {
                        Seleccionada = u;
                        break;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            MensajeNuevaUrbanizacion = ex.Message;
        }
    }

    // ---- Asignar contrato ----

    private void AbrirAsignarContrato()
    {
        if (Seleccionada == null)
        {
            return;
        }

        OnPropertyChanged(nameof(TituloFormularioContrato));

        ContratoNumPatrullas = Seleccionada.NumMinPatrullas > 0
            ? Seleccionada.NumMinPatrullas.ToString(CultureInfo.InvariantCulture)
            : "7";
        ContratoTiempoRespuesta = Seleccionada.TiempoRespuesta > 0
            ? Seleccionada.TiempoRespuesta.ToString(CultureInfo.InvariantCulture)
            : "15";
        ContratoPenalizacion = "1000";
        ContratoFechaInicio = _clock.Today;
        ContratoFechaFin = _clock.Today.AddYears(1);
        MensajeContrato = string.Empty;

        MostrarFormularioContrato = true;
    }

    private void CancelarAsignarContrato()
    {
        MostrarFormularioContrato = false;
        MensajeContrato = string.Empty;
    }

    private async Task GuardarAsignarContratoAsync()
    {
        if (Seleccionada == null)
        {
            return;
        }

        if (!int.TryParse(ContratoNumPatrullas.Trim(), out int numPatrullas) || numPatrullas <= 0)
        {
            MensajeContrato = "El número mínimo de patrullas semanales debe ser un entero positivo.";
            return;
        }

        if (!int.TryParse(ContratoTiempoRespuesta.Trim(), out int tiempoRespuesta) || tiempoRespuesta <= 0)
        {
            MensajeContrato = "El tiempo de respuesta debe ser un entero positivo (minutos).";
            return;
        }

        if (!double.TryParse(ContratoPenalizacion.Trim().Replace(',', '.'),
                NumberStyles.Float, CultureInfo.InvariantCulture, out double penalizacion) || penalizacion < 0)
        {
            MensajeContrato = "La penalización económica debe ser un número válido.";
            return;
        }

        if (!ContratoFechaInicio.HasValue)
        {
            MensajeContrato = "La fecha de contratación no es válida (formato aaaa-mm-dd).";
            return;
        }

        if (!ContratoFechaFin.HasValue)
        {
            MensajeContrato = "La fecha de fin no es válida (formato aaaa-mm-dd).";
            return;
        }

        DateTime inicio = ContratoFechaInicio.Value.Date;
        DateTime fin = ContratoFechaFin.Value.Date;

        if (fin <= inicio)
        {
            MensajeContrato = "La fecha de fin debe ser posterior a la de contratación.";
            return;
        }

        try
        {
            ContratoCreateApiDto contrato = new ContratoCreateApiDto
            {
                NumMinPatrullasSemanales = numPatrullas,
                TiempoRespuesta = tiempoRespuesta,
                PenalizacionEconomica = penalizacion,
                FechaContratacion = inicio.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                FechaFin = fin.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                UrbanizacionId = Seleccionada.Id
            };

            await _api.AsignarContratoAsync(contrato);

            long urbId = Seleccionada.Id;

            MostrarFormularioContrato = false;
            MensajeContrato = string.Empty;

            await CargarAsync();

            foreach (UrbanizacionResumen u in Urbanizaciones)
            {
                if (u.Id == urbId)
                {
                    Seleccionada = u;
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            MensajeContrato = ex.Message;
        }
    }
}

/// <summary>Fila del historial de contratos de una urbanización.</summary>
public class ContratoHistorialItem
{
    private readonly ContratoApiDto _dto;
    private readonly DateTime _today;

    public ContratoHistorialItem(ContratoApiDto dto,DateTime today)
    {
        _dto = dto;
        _today = today;
    }

    public string Periodo => $"{Fecha(_dto.FechaContratacion)} — {Fecha(_dto.FechaFin)}";
    public string Patrullas => $"{_dto.NumMinPatrullasSemanales ?? 0} patrullas/sem.";
    public string TiempoRespuesta => $"{_dto.TiempoRespuesta ?? 0} min";
    public string Penalizacion => $"{(_dto.PenalizacionEconomica ?? 0):N0} €/sem.";

    public string Estado
    {
        get
        {
            if (EsFuturo(_dto.FechaContratacion))
            {
                return "Futuro";
            }

            return EsActivo(_dto.FechaContratacion, _dto.FechaFin) ? "Vigente" : "Caducado";
        }
    }

    public Avalonia.Media.IBrush EstadoFg => centralita.Paleta.Brocha(Estado switch
    {
        "Vigente" => "#047857",
        "Futuro" => "#1D4ED8",
        _ => "#B91C1C"
    });

    private bool EsActivo(string? inicioIso, string? finIso) =>
        DateTime.TryParse(inicioIso, out DateTime inicio)
        && DateTime.TryParse(finIso, out DateTime fin)
        && inicio.Date <= _today
        && fin.Date >= _today;

    private bool EsFuturo(string? inicioIso) =>
        DateTime.TryParse(inicioIso, out DateTime inicio) && inicio.Date > _today;

    private static string Fecha(string? iso) =>
        !string.IsNullOrWhiteSpace(iso) && DateTime.TryParse(iso, out DateTime f) ? f.ToString("dd/MM/yyyy") : "-";
}
