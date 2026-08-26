using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using System.Threading;
using System.Windows.Input;
using centralita.Core.Services;
using Avalonia.Media;
using centralita.Modules.Informes.Services;
using centralita.ViewModels;

namespace centralita.Modules.Informes.ViewModels;

public class InformesViewModel : ViewModelBase, IDisposable
{
    private readonly InformesApiService _api;

    private InformeItem? _seleccionado;
    private string _tipoFiltro = "Todos";
    private string _fechaDesde = string.Empty;
    private string _fechaHasta = string.Empty;
    private bool _cargando;
    private string _mensajeEstado = string.Empty;
    private bool _mostrarMensaje;
    private bool _mensajeEsError;
    private double _progresoDescarga;

    public InformesViewModel(InformesApiService api)
    {
        _api = api;
        Informes = new ObservableCollection<InformeItem>();
        InformesFiltrados = new ObservableCollection<InformeItem>();

        TiposFiltro = new ObservableCollection<string> { "Todos", "semanal" };

        RefrescarCommand = new AsyncRelayCommand(CargarAsync);
        GenerarCommand = new AsyncRelayCommand(GenerarInformeAsync);
        DescargarCommand = new AsyncRelayCommand(DescargarSeleccionadoAsync);
    }

    public ObservableCollection<InformeItem> Informes { get; }
    public ObservableCollection<InformeItem> InformesFiltrados { get; }
    public ObservableCollection<string> TiposFiltro { get; }

    public ICommand RefrescarCommand { get; }
    public ICommand GenerarCommand { get; }
    public ICommand DescargarCommand { get; }
    public Func<Task<string?>>? SeleccionarCarpetaAsync { get; set; }

    public InformeItem? Seleccionado
    {
        get => _seleccionado;
        set
        {
            if (SetProperty(ref _seleccionado, value))
            {
                OnPropertyChanged(nameof(HaySeleccion));
            }
        }
    }

    public bool HaySeleccion => Seleccionado != null;

    public string TipoFiltro
    {
        get => _tipoFiltro;
        set { if (SetProperty(ref _tipoFiltro, value)) AplicarFiltros(); }
    }

    public string FechaDesde
    {
        get => _fechaDesde;
        set => SetProperty(ref _fechaDesde, value);
    }

    public string FechaHasta
    {
        get => _fechaHasta;
        set => SetProperty(ref _fechaHasta, value);
    }

    public bool Cargando
    {
        get => _cargando;
        set => SetProperty(ref _cargando, value);
    }

    public string MensajeEstado
    {
        get => _mensajeEstado;
        set => SetProperty(ref _mensajeEstado, value);
    }

    public bool MostrarMensaje
    {
        get => _mostrarMensaje;
        set => SetProperty(ref _mostrarMensaje, value);
    }

    public bool MensajeEsError
    {
        get => _mensajeEsError;
        set => SetProperty(ref _mensajeEsError, value);
    }

    public double ProgresoDescarga
    {
        get => _progresoDescarga;
        set => SetProperty(ref _progresoDescarga, value);
    }

    public int TotalInformes => Informes.Count;

    public async Task CargarAsync()
    {
        Cargando = true;
        try
        {
            List<InformeListadoDto> lista = await _api.ListarInformesAsync();

            Informes.Clear();
            int idx = 1;
            foreach (InformeListadoDto dto in lista)
            {
                Informes.Add(InformeItem.DesdeApi(idx++, dto));
            }

            AplicarFiltros();
            Seleccionado = InformesFiltrados.Count > 0 ? InformesFiltrados[0] : null;
            MostrarEstado($"{Informes.Count} informes cargados", false);
        }
        catch (Exception ex)
        {
            Informes.Clear();
            InformesFiltrados.Clear();
            MostrarEstado($"Error conectando con el servicio de informes: {ex.Message}", true);
        }
        finally
        {
            Cargando = false;
            OnPropertyChanged(nameof(TotalInformes));
        }
    }

    private async Task GenerarInformeAsync()
    {
        Cargando = true;
        try
        {
            if (!TryObtenerRango(out string? desde, out string? hasta, out string? error))
            {
                MostrarEstado(error!, true);
                return;
            }

            InformeGeneradoResponse? resp = await _api.GenerarSemanalAsync(desde, hasta);

            if (resp != null && resp.Ok)
            {
                MostrarEstado($"Informe generado: {resp.Archivo}", false);
                await CargarAsync();
            }
            else
            {
                MostrarEstado("No se pudo generar el informe", true);
            }
        }
        catch (Exception ex)
        {
            MostrarEstado($"Error generando informe: {ex.Message}", true);
        }
        finally
        {
            Cargando = false;
        }
    }

    private async Task DescargarSeleccionadoAsync()
    {
        if (Seleccionado == null) return;

        Cargando = true;
        ProgresoDescarga = 0;
        try
        {
            string? carpeta = SeleccionarCarpetaAsync == null ? null : await SeleccionarCarpetaAsync();
            if (string.IsNullOrWhiteSpace(carpeta))
            {
                MostrarEstado("Descarga cancelada.", false);
                return;
            }

            Progress<double> progreso = new(valor => ProgresoDescarga = valor);
            byte[] datos = await _api.DescargarInformeAsync(Seleccionado.NombreArchivo, progreso);

            string nombreSeguro = Path.GetFileName(Seleccionado.NombreArchivo);
            string destino = Path.Combine(carpeta, nombreSeguro);
            await File.WriteAllBytesAsync(destino, datos);
            MostrarEstado($"Descargado en: {destino}", false);
            NotificationService.Exito("Informe descargado", destino);
        }
        catch (Exception ex)
        {
            MostrarEstado($"Error descargando: {ex.Message}", true);
            NotificationService.Error("No se pudo descargar el informe", ex.Message);
        }
        finally
        {
            Cargando = false;
        }
    }

    private bool TryObtenerRango(out string? desde, out string? hasta, out string? error)
    {
        desde = ParseFechaIso(FechaDesde);
        hasta = ParseFechaIso(FechaHasta);
        error = null;
        bool hayDesde = !string.IsNullOrWhiteSpace(FechaDesde);
        bool hayHasta = !string.IsNullOrWhiteSpace(FechaHasta);
        if (hayDesde != hayHasta)
        {
            error = "Indique las dos fechas o deje ambas vacías.";
            return false;
        }
        if ((hayDesde && desde == null) || (hayHasta && hasta == null))
        {
            error = "Use el formato dd/mm/aaaa para las fechas.";
            return false;
        }
        if (desde != null && hasta != null && string.CompareOrdinal(desde, hasta) > 0)
        {
            error = "La fecha inicial no puede ser posterior a la final.";
            return false;
        }
        return true;
    }

    private void AplicarFiltros()
    {
        InformesFiltrados.Clear();

        foreach (InformeItem item in Informes)
        {
            if (TipoFiltro != "Todos" && item.Tipo != TipoFiltro) continue;
            InformesFiltrados.Add(item);
        }

        if (Seleccionado != null && !InformesFiltrados.Contains(Seleccionado))
        {
            Seleccionado = InformesFiltrados.Count > 0 ? InformesFiltrados[0] : null;
        }
    }

    private CancellationTokenSource? _mensajeCts;

    public void Dispose()
    {
        _mensajeCts?.Cancel();
        _mensajeCts?.Dispose();
        _mensajeCts = null;
        GC.SuppressFinalize(this);
    }

    private void MostrarEstado(string mensaje, bool esError)
    {
        _mensajeCts?.Cancel();
        _mensajeCts?.Dispose();
        _mensajeCts = new CancellationTokenSource();
        MensajeEstado = mensaje;
        MensajeEsError = esError;
        MostrarMensaje = true;
        _ = OcultarEstadoAsync(_mensajeCts.Token);
    }

    private async Task OcultarEstadoAsync(CancellationToken token)
    {
        try { await Task.Delay(5000, token); if (!token.IsCancellationRequested) MostrarMensaje = false; }
        catch (OperationCanceledException) { }
    }

    private static string? ParseFechaIso(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;

        string trimmed = input.Trim();

        // Try dd/MM/yyyy first
        if (DateTime.TryParseExact(trimmed, "dd/MM/yyyy", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out DateTime fecha))
        {
            return fecha.ToString("yyyy-MM-dd");
        }

        // Try yyyy-MM-dd
        if (DateTime.TryParseExact(trimmed, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out fecha))
        {
            return trimmed;
        }

        return null;
    }
}

public class InformeItem
{
    public int Indice { get; set; }
    public string NombreArchivo { get; set; } = string.Empty;
    public string Tipo { get; set; } = "semanal";
    public string PeriodoInicio { get; set; } = string.Empty;
    public string PeriodoFin { get; set; } = string.Empty;
    public string FechaGeneracion { get; set; } = string.Empty;
    public long TamanoBytes { get; set; }

    public string Codigo => $"INF-{Indice:000}";
    public string PeriodoVisual => $"{FechaCorta(PeriodoInicio)} — {FechaCorta(PeriodoFin)}";
    public string TamanoVisual => TamanoBytes > 1024 * 1024
        ? $"{TamanoBytes / (1024.0 * 1024.0):F1} MB"
        : $"{TamanoBytes / 1024.0:F0} KB";

    public IBrush TipoFg => Paleta.Brocha("#60A5FA");
    public IBrush TipoBg => Paleta.Brocha("#3360A5FA");
    public IBrush TipoBorde => Paleta.Brocha("#9960A5FA");

    public static InformeItem DesdeApi(int indice, InformeListadoDto dto)
    {
        // Filename format: informe_semanal_2026-07-14_2026-07-20.pdf
        string nombre = dto.Archivo;
        string inicio = string.Empty;
        string fin = string.Empty;

        string[] partes = nombre.Replace("informe_semanal_", "").Replace(".pdf", "").Split('_');
        if (partes.Length >= 2)
        {
            inicio = partes[0];
            fin = partes[1];
        }

        return new InformeItem
        {
            Indice = indice,
            NombreArchivo = nombre,
            Tipo = "semanal",
            PeriodoInicio = inicio,
            PeriodoFin = fin,
            FechaGeneracion = FechaCorta(dto.Modificado),
            TamanoBytes = dto.TamanoBytes
        };
    }

    private static string FechaCorta(string? iso)
    {
        if (string.IsNullOrWhiteSpace(iso)) return "-";
        if (DateTime.TryParse(iso, out DateTime f)) return f.ToString("dd/MM/yyyy");
        return iso;
    }
}
