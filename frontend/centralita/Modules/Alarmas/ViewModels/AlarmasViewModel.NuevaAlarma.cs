using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Media;
using centralita.Core.Services;
using centralita.Models;

namespace centralita.ViewModels;

public partial class AlarmasViewModel
{
    private const string UrbanizacionesEndpoint = "urbanizaciones";

    private bool _mostrarFormularioNuevaAlarma;

    private bool _esEdicionAlarma;

    private long? _alarmaEnEdicionId;

    private UrbanizacionDto? _urbanizacionNuevaSeleccionada;

    private ZonaDto? _zonaNuevaSeleccionada;

    private string _tipoNuevaSeleccionado = "Pánico";

    private string _activacionNuevaSeleccionada = "Manual";

    private string _latitudNueva = string.Empty;

    private string _longitudNueva = string.Empty;

    private string _mensajeFormularioNuevaAlarma = string.Empty;

    private bool _mensajeFormularioVisible;

    private IBrush _colorMensajeFormulario = ColorError;

    public ObservableCollection<UrbanizacionDto> UrbanizacionesNuevaAlarma { get; } = new();

    public ObservableCollection<ZonaDto> ZonasNuevaAlarma { get; } = new();

    public ObservableCollection<string> TiposNuevaAlarma { get; } =
    new()
    {
        "Pánico",
        "Incendio",
        "Humo",
        "Intrusión",
        "Asistencia médica",
        "Avería técnica",
        "Caída",
        "Inactividad",
        "Sensor",
        "Test"
    };

    public ObservableCollection<string> ActivacionesNuevaAlarma { get; } =
        new() { "Manual", "Automática" };

    public ICommand AbrirNuevaAlarmaCommand { get; private set; } = null!;

    public ICommand AbrirEditarAlarmaCommand { get; private set; } = null!;

    public ICommand CancelarNuevaAlarmaCommand { get; private set; } = null!;

    public ICommand GuardarNuevaAlarmaCommand { get; private set; } = null!;

    private void InicializarNuevaAlarma()
    {
        AbrirNuevaAlarmaCommand = new AsyncRelayCommand(AbrirNuevaAlarmaAsync);
        AbrirEditarAlarmaCommand = new AsyncRelayCommand(AbrirEditarAlarmaAsync);
        CancelarNuevaAlarmaCommand = new RelayCommand(CancelarNuevaAlarma);
        GuardarNuevaAlarmaCommand = new AsyncRelayCommand(GuardarNuevaAlarmaAsync, PuedeGuardarNuevaAlarma);
    }

    public bool EsEdicionAlarma
    {
        get => _esEdicionAlarma;
        private set
        {
            if (SetProperty(ref _esEdicionAlarma, value))
            {
                OnPropertyChanged(nameof(TituloFormularioAlarma));
                OnPropertyChanged(nameof(SubtituloFormularioAlarma));
                OnPropertyChanged(nameof(TextoBotonGuardarAlarma));
            }
        }
    }

    public string TituloFormularioAlarma => EsEdicionAlarma ? "Editar alarma" : "Nueva alarma";

    public string SubtituloFormularioAlarma => EsEdicionAlarma
        ? "Modifique los datos de la alarma seleccionada"
        : "Complete los datos para registrar la alarma";

    public string TextoBotonGuardarAlarma => EsEdicionAlarma ? "Guardar cambios" : "Guardar alarma";

    public bool MostrarFormularioNuevaAlarma
    {
        get => _mostrarFormularioNuevaAlarma;
        set => SetProperty(ref _mostrarFormularioNuevaAlarma, value);
    }

    public UrbanizacionDto? UrbanizacionNuevaSeleccionada
    {
        get => _urbanizacionNuevaSeleccionada;
        set
        {
            if (SetProperty(ref _urbanizacionNuevaSeleccionada, value))
            {
                ZonasNuevaAlarma.Clear();
                ZonaNuevaSeleccionada = null;

                OnPropertyChanged(nameof(HayUrbanizacionNuevaSeleccionada));

                RefrescarGuardarNuevaAlarma();

                if (value != null)
                {
                    _ = CargarZonasNuevaAlarmaAsync(value.Id);
                }
            }
        }
    }

    public ZonaDto? ZonaNuevaSeleccionada
    {
        get => _zonaNuevaSeleccionada;
        set
        {
            if (SetProperty(ref _zonaNuevaSeleccionada, value))
            {
                RefrescarGuardarNuevaAlarma();
            }
        }
    }

    public string TipoNuevaSeleccionado
    {
        get => _tipoNuevaSeleccionado;
        set
        {
            if (SetProperty(ref _tipoNuevaSeleccionado, value))
            {
                RefrescarGuardarNuevaAlarma();
            }
        }
    }

    public string ActivacionNuevaSeleccionada
    {
        get => _activacionNuevaSeleccionada;
        set
        {
            if (SetProperty(ref _activacionNuevaSeleccionada, value))
            {
                RefrescarGuardarNuevaAlarma();
            }
        }
    }

    public string LatitudNueva
    {
        get => _latitudNueva;
        set
        {
            if (SetProperty(ref _latitudNueva, value))
            {
                RefrescarGuardarNuevaAlarma();
            }
        }
    }

    public string LongitudNueva
    {
        get => _longitudNueva;
        set
        {
            if (SetProperty(ref _longitudNueva, value))
            {
                RefrescarGuardarNuevaAlarma();
            }
        }
    }

    public bool HayUrbanizacionNuevaSeleccionada
    {
        get => UrbanizacionNuevaSeleccionada != null;
    }

    public string MensajeFormularioNuevaAlarma
    {
        get => _mensajeFormularioNuevaAlarma;
        set => SetProperty(ref _mensajeFormularioNuevaAlarma, value);
    }

    public bool MensajeFormularioVisible
    {
        get => _mensajeFormularioVisible;
        set => SetProperty(ref _mensajeFormularioVisible, value);
    }

    public IBrush ColorMensajeFormulario
    {
        get => _colorMensajeFormulario;
        set => SetProperty(ref _colorMensajeFormulario, value);
    }

    private async Task AbrirNuevaAlarmaAsync()
    {
        EsEdicionAlarma = false;
        _alarmaEnEdicionId = null;

        LimpiarFormularioNuevaAlarma();

        MostrarFormularioNuevaAlarma = true;

        await CargarUrbanizacionesNuevaAlarmaAsync();
    }

    private async Task AbrirEditarAlarmaAsync()
    {
        AlarmaDto? alarma = AlarmaSeleccionada;

        if (alarma == null)
        {
            return;
        }

        EsEdicionAlarma = true;
        _alarmaEnEdicionId = alarma.Id;

        LimpiarFormularioNuevaAlarma();

        // Volvemos a marcar el modo edición: LimpiarFormulario no lo toca, pero por claridad.
        EsEdicionAlarma = true;

        MostrarFormularioNuevaAlarma = true;

        TipoNuevaSeleccionado = alarma.TipoVisual;
        ActivacionNuevaSeleccionada = alarma.ActivacionManual ? "Manual" : "Automática";
        LatitudNueva = alarma.Latitud?.ToString("0.000000", CultureInfo.InvariantCulture) ?? string.Empty;
        LongitudNueva = alarma.Longitud?.ToString("0.000000", CultureInfo.InvariantCulture) ?? string.Empty;

        await CargarUrbanizacionesNuevaAlarmaAsync();

        // Preseleccionamos la urbanización y la zona de la alarma sin disparar la cascada
        // (evitamos que el setter recargue las zonas de forma asíncrona y pise la selección).
        long? urbanizacionId = alarma.Zona?.Urbanizacion?.Id;
        long? zonaId = alarma.Zona?.Id;

        if (urbanizacionId != null)
        {
            UrbanizacionDto? urbanizacion = null;

            foreach (UrbanizacionDto candidata in UrbanizacionesNuevaAlarma)
            {
                if (candidata.Id == urbanizacionId)
                {
                    urbanizacion = candidata;
                    break;
                }
            }

            if (urbanizacion != null)
            {
                _urbanizacionNuevaSeleccionada = urbanizacion;
                OnPropertyChanged(nameof(UrbanizacionNuevaSeleccionada));
                OnPropertyChanged(nameof(HayUrbanizacionNuevaSeleccionada));

                await CargarZonasNuevaAlarmaAsync(urbanizacion.Id);

                if (zonaId != null)
                {
                    foreach (ZonaDto zona in ZonasNuevaAlarma)
                    {
                        if (zona.Id == zonaId)
                        {
                            ZonaNuevaSeleccionada = zona;
                            break;
                        }
                    }
                }
            }
        }

        RefrescarGuardarNuevaAlarma();
    }

    private void CancelarNuevaAlarma()
    {
        MostrarFormularioNuevaAlarma = false;

        LimpiarFormularioNuevaAlarma();
    }

    private async Task CargarUrbanizacionesNuevaAlarmaAsync()
    {
        try
        {
            UrbanizacionesNuevaAlarma.Clear();
            ZonasNuevaAlarma.Clear();

            Centralita.Shared.Urbanizaciones.UrbanizacionListadoResponse page = await _urbanizacionesApiClientPage();
            List<UrbanizacionDto> urbanizaciones = page.Content.ConvertAll(x=>new UrbanizacionDto{Id=x.Id,Nombre=x.Nombre});

            if (urbanizaciones != null)
            {
                foreach (UrbanizacionDto urbanizacion in urbanizaciones)
                {
                    UrbanizacionesNuevaAlarma.Add(urbanizacion);
                }
            }

            if (UrbanizacionesNuevaAlarma.Count == 0)
            {
                MostrarMensajeFormulario(
                    "No hay urbanizaciones disponibles.",
                    ColorAviso);

                return;
            }

            UrbanizacionNuevaSeleccionada = UrbanizacionesNuevaAlarma[0];
        }
        catch (Exception ex)
        {
            MostrarMensajeFormulario(
                $"No se pudieron cargar las urbanizaciones: {ex.Message}",
                ColorError);
        }
    }

    private async Task CargarZonasNuevaAlarmaAsync(long urbanizacionId)
    {
        try
        {
            ZonasNuevaAlarma.Clear();
            ZonaNuevaSeleccionada = null;

            List<centralita.Modules.Urbanizaciones.Services.ZonaListadoApiDto> source=await _urbanizacionesApi.GetZonasAsync(urbanizacionId);
            List<ZonaDto> zonas=source.ConvertAll(x=>new ZonaDto{Id=x.Id,Direccion=x.Tipo=="RESIDENCIA"?x.Texto:null,Descripcion=x.Tipo=="RESIDENCIA"?null:x.Texto,Urbanizacion=UrbanizacionNuevaSeleccionada});

            if (UrbanizacionNuevaSeleccionada == null ||
                UrbanizacionNuevaSeleccionada.Id != urbanizacionId)
            {
                return;
            }

            if (zonas != null)
            {
                foreach (ZonaDto zona in zonas)
                {
                    ZonasNuevaAlarma.Add(zona);
                }
            }

            if (ZonasNuevaAlarma.Count > 0)
            {
                ZonaNuevaSeleccionada = ZonasNuevaAlarma[0];
            }
            else
            {
                MostrarMensajeFormulario(
                    "La urbanización seleccionada no tiene zonas disponibles.",
                    ColorAviso);
            }

            RefrescarGuardarNuevaAlarma();
        }
        catch (Exception ex)
        {
            MostrarMensajeFormulario(
                $"No se pudieron cargar las zonas de la urbanización: {ex.Message}",
                ColorError);
        }
    }

    private async Task<Centralita.Shared.Urbanizaciones.UrbanizacionListadoResponse> _urbanizacionesApiClientPage()
    {
        centralita.Modules.Urbanizaciones.Services.UrbanizacionListadoRespuesta value=await _urbanizacionesApi.GetListadoAsync(0,100);
        return new(){Content=value.Content.ConvertAll(x=>new Centralita.Shared.Urbanizaciones.UrbanizacionListadoDto{Id=x.Id,Nombre=x.Nombre})};
    }

    private bool PuedeGuardarNuevaAlarma()
    {
        if (UrbanizacionNuevaSeleccionada == null)
        {
            return false;
        }

        if (ZonaNuevaSeleccionada == null)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(TipoNuevaSeleccionado))
        {
            return false;
        }

        if (!CoordenadasValidas())
        {
            return false;
        }

        return true;
    }

    private async Task GuardarNuevaAlarmaAsync()
    {
        if (UrbanizacionNuevaSeleccionada == null || ZonaNuevaSeleccionada == null)
        {
            MostrarMensajeFormulario(
                "Seleccione una urbanización y una zona.",
                ColorAviso);

            return;
        }

        if (!CoordenadasValidas())
        {
            MostrarMensajeFormulario(
                "Las coordenadas deben estar vacías o completas. Use formato numérico, por ejemplo 42.343992.",
                ColorError);

            return;
        }

        ObtenerCoordenadas(out double? latitud, out double? longitud);

        try
        {
            EstaCargando = true;

            AlarmaCreateDto datosAlarma = new AlarmaCreateDto
            {
                ZonaId = ZonaNuevaSeleccionada.Id,
                Tipo = MapearTipoAlarma(TipoNuevaSeleccionado),
                ActivacionManual = ActivacionNuevaSeleccionada == "Manual",
                Latitud = latitud,
                Longitud = longitud
            };

            if (EsEdicionAlarma && _alarmaEnEdicionId != null)
            {
                AlarmaDto? alarmaActualizada =
                    await _apiService.UpdateAlarmaAsync(_alarmaEnEdicionId.Value, datosAlarma);

                if (alarmaActualizada != null)
                {
                    // Recarga desde servidor (repuebla lista, combo y estadísticas).
                    await CargarAlarmasAsync();
                }

                MostrarFormularioNuevaAlarma = false;
                LimpiarFormularioNuevaAlarma();

                await MostrarMensajeTemporalAsync(
                    "Alarma actualizada correctamente",
                    ColorCorrecto);

                return;
            }

            AlarmaDto? alarmaCreada = await _apiService.CreateAlarmaAsync(datosAlarma);

            if (alarmaCreada != null)
            {
                // Recarga desde servidor (repuebla lista, combo y estadísticas).
                await CargarAlarmasAsync();
            }

            MostrarFormularioNuevaAlarma = false;

            LimpiarFormularioNuevaAlarma();

            await MostrarMensajeTemporalAsync(
                "Alarma creada correctamente",
                ColorCorrecto);
        }
        catch (Exception ex)
        {
            NotificationService.Error("No se pudo guardar la alarma", ex.Message);
        }
        finally
        {
            EstaCargando = false;
        }
    }

    private void ReemplazarAlarmaEnLista(long id, AlarmaDto alarmaActualizada)
    {
        for (int i = 0; i < Alarmas.Count; i++)
        {
            if (Alarmas[i].Id == id)
            {
                Alarmas[i] = alarmaActualizada;
                return;
            }
        }
    }

    private void LimpiarFormularioNuevaAlarma()
    {
        UrbanizacionNuevaSeleccionada = null;
        ZonaNuevaSeleccionada = null;

        ZonasNuevaAlarma.Clear();

        TipoNuevaSeleccionado = "Pánico";
        ActivacionNuevaSeleccionada = "Manual";

        LatitudNueva = string.Empty;
        LongitudNueva = string.Empty;

        MensajeFormularioVisible = false;
        MensajeFormularioNuevaAlarma = string.Empty;
    }

    private void MostrarMensajeFormulario(string mensaje, IBrush color)
    {
        MensajeFormularioNuevaAlarma = mensaje;
        ColorMensajeFormulario = color;
        MensajeFormularioVisible = true;
    }

    private void RefrescarGuardarNuevaAlarma()
    {
        if (GuardarNuevaAlarmaCommand is AsyncRelayCommand guardarCommand)
        {
            guardarCommand.RaiseCanExecuteChanged();
        }
    }

    private static string MapearTipoAlarma(string display)
    {
        return display switch
        {
            "Pánico" => "PANICO",
            "Incendio" => "INCENDIO",
            "Humo" => "HUMO",
            "Intrusión" => "INTRUSION",
            "Asistencia médica" => "ASISTENCIA_MEDICA",
            "Avería técnica" => "AVERIA_TECNICA",
            "Caída" => "CAIDA",
            "Inactividad" => "INACTIVIDAD",
            "Sensor" => "SENSOR",
            "Test" => "TEST",
            _ => display.ToUpperInvariant()
        };
    }

    private bool CoordenadasValidas()
    {
        bool latitudVacia = string.IsNullOrWhiteSpace(LatitudNueva);
        bool longitudVacia = string.IsNullOrWhiteSpace(LongitudNueva);

        if (latitudVacia && longitudVacia)
        {
            return true;
        }

        if (latitudVacia || longitudVacia)
        {
            return false;
        }

        if (!TryParseCoordenada(LatitudNueva, out double latitud))
        {
            return false;
        }

        if (!TryParseCoordenada(LongitudNueva, out double longitud))
        {
            return false;
        }

        if (latitud < -90 || latitud > 90)
        {
            return false;
        }

        if (longitud < -180 || longitud > 180)
        {
            return false;
        }

        return true;
    }

    private void ObtenerCoordenadas(out double? latitud, out double? longitud)
    {
        latitud = null;
        longitud = null;

        if (string.IsNullOrWhiteSpace(LatitudNueva) &&
            string.IsNullOrWhiteSpace(LongitudNueva))
        {
            return;
        }

        if (TryParseCoordenada(LatitudNueva, out double latitudParseada))
        {
            latitud = latitudParseada;
        }

        if (TryParseCoordenada(LongitudNueva, out double longitudParseada))
        {
            longitud = longitudParseada;
        }
    }

    private static bool TryParseCoordenada(string texto, out double valor)
    {
        valor = 0;

        if (string.IsNullOrWhiteSpace(texto))
        {
            return false;
        }

        string normalizado = texto.Trim().Replace(',', '.');

        return double.TryParse(
            normalizado,
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out valor);
    }
}
