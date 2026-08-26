using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Media;
using centralita.Core.Services;
using centralita.Modules.Urbanizaciones.Services;
using centralita.ViewModels;

namespace centralita.Modules.Urbanizaciones.ViewModels;

public partial class UrbanizacionesViewModel
{
    private bool _mostrarZonas;
    private bool _mostrarFormularioZona;
    private string _tipoZonaNueva = "Residencia";
    private string _textoZonaNueva = string.Empty;
    private string _mensajeZona = string.Empty;
    private bool _mensajeZonaVisible;
    private string _busquedaZona = string.Empty;

    public ObservableCollection<ZonaItem> ZonasLista { get; } = new();
    public ObservableCollection<ZonaItem> ZonasFiltradas { get; } = new();
    public ObservableCollection<string> TiposZona { get; } = new() { "Residencia", "Zona Comun" };

    public ICommand AbrirZonasCommand { get; private set; } = null!;
    public ICommand CerrarZonasCommand { get; private set; } = null!;
    public ICommand AbrirFormularioZonaCommand { get; private set; } = null!;
    public ICommand CancelarFormularioZonaCommand { get; private set; } = null!;
    public ICommand GuardarZonaCommand { get; private set; } = null!;

    private void InicializarZonas()
    {
        AbrirZonasCommand = new AsyncRelayCommand(AbrirZonasAsync);
        CerrarZonasCommand = new RelayCommand(() => MostrarZonas = false);
        AbrirFormularioZonaCommand = new RelayCommand(AbrirFormularioZona);
        CancelarFormularioZonaCommand = new RelayCommand(CancelarFormularioZona);
        GuardarZonaCommand = new AsyncRelayCommand(GuardarZonaAsync);
    }

    public bool MostrarZonas
    {
        get => _mostrarZonas;
        set => SetProperty(ref _mostrarZonas, value);
    }

    public bool MostrarFormularioZona
    {
        get => _mostrarFormularioZona;
        set => SetProperty(ref _mostrarFormularioZona, value);
    }

    public string TipoZonaNueva
    {
        get => _tipoZonaNueva;
        set => SetProperty(ref _tipoZonaNueva, value);
    }

    public string TextoZonaNueva
    {
        get => _textoZonaNueva;
        set => SetProperty(ref _textoZonaNueva, value);
    }

    public string MensajeZona
    {
        get => _mensajeZona;
        set
        {
            if (SetProperty(ref _mensajeZona, value))
                MensajeZonaVisible = !string.IsNullOrWhiteSpace(value);
        }
    }

    public bool MensajeZonaVisible
    {
        get => _mensajeZonaVisible;
        set => SetProperty(ref _mensajeZonaVisible, value);
    }

    public string BusquedaZona
    {
        get => _busquedaZona;
        set { if (SetProperty(ref _busquedaZona, value)) FiltrarZonas(); }
    }

    public string TituloZonas =>
        Seleccionada == null ? "Zonas" : Seleccionada.Nombre;

    public int TotalZonasModal => ZonasLista.Count;

    private async Task AbrirZonasAsync()
    {
        if (Seleccionada == null) return;

        OnPropertyChanged(nameof(TituloZonas));
        ZonasLista.Clear();
        ZonasFiltradas.Clear();
        BusquedaZona = string.Empty;
        MostrarZonas = true;

        try
        {
            List<ZonaListadoApiDto> zonas = await _api.GetZonasAsync(Seleccionada.Id);
            foreach (ZonaListadoApiDto z in zonas)
                ZonasLista.Add(new ZonaItem { Id = z.Id, Tipo = z.Tipo, Texto = z.Texto });

            OnPropertyChanged(nameof(TotalZonasModal));
            FiltrarZonas();
        }
        catch (Exception ex)
        {
            AppLog.Error("Carga de zonas de la urbanización", ex);
            MensajeZona = ex.Message;
            NotificationService.Error("No se pudieron cargar las zonas", ex.Message);
        }
    }

    private void FiltrarZonas()
    {
        ZonasFiltradas.Clear();
        string busqueda = (BusquedaZona ?? string.Empty).Trim();

        foreach (ZonaItem z in ZonasLista)
        {
            if (!string.IsNullOrEmpty(busqueda) &&
                !z.Texto.Contains(busqueda, StringComparison.OrdinalIgnoreCase) &&
                !z.Tipo.Contains(busqueda, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            ZonasFiltradas.Add(z);
        }
    }

    private void AbrirFormularioZona()
    {
        TipoZonaNueva = "Residencia";
        TextoZonaNueva = string.Empty;
        MensajeZona = string.Empty;
        MostrarFormularioZona = true;
    }

    private void CancelarFormularioZona()
    {
        MostrarFormularioZona = false;
        MensajeZona = string.Empty;
    }

    private async Task GuardarZonaAsync()
    {
        if (Seleccionada == null) return;

        string texto = TextoZonaNueva.Trim();
        if (string.IsNullOrWhiteSpace(texto))
        {
            MensajeZona = TipoZonaNueva == "Residencia"
                ? "Introduzca la dirección de la residencia."
                : "Introduzca la descripción de la zona común.";
            return;
        }

        try
        {
            if (TipoZonaNueva == "Residencia")
            {
                await _api.CrearResidenciaAsync(Seleccionada.Id, texto);
            }
            else
            {
                await _api.CrearZonaComunAsync(Seleccionada.Id, texto);
            }

            MostrarFormularioZona = false;
            MensajeZona = string.Empty;

            await AbrirZonasAsync();
            await CargarAsync();
        }
        catch (Exception ex)
        {
            MensajeZona = ex.Message;
        }
    }
}

public class ZonaItem
{
    public long Id { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public string Texto { get; set; } = string.Empty;

    public IBrush TipoFg => Paleta.Brocha(Tipo == "Residencia" ? "#10B981" : "#60A5FA");
    public IBrush TipoBg => Paleta.Brocha(Tipo == "Residencia" ? "#3310B981" : "#3360A5FA");
    public IBrush TipoBorde => Paleta.Brocha(Tipo == "Residencia" ? "#9910B981" : "#9960A5FA");
}
