using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;

namespace centralita.Core.Services;

public static class AppearanceService
{
    public static void Aplicar(ConfiguracionData configuracion)
    {
        if (Application.Current == null) return;

        bool oscuro = configuracion.Tema == "Oscuro";
        Application.Current.RequestedThemeVariant = oscuro ? ThemeVariant.Dark : ThemeVariant.Light;

        Establecer("AppBackgroundBrush", oscuro ? "#0F172A" : "#F4F7FB");
        Establecer("SurfaceBrush", oscuro ? "#172033" : "#FFFFFF");
        Establecer("SurfaceSecondaryBrush", oscuro ? "#1E293B" : "#F9FAFB");
        Establecer("TextPrimaryBrush", oscuro ? "#F1F5F9" : "#1F2937");
        Establecer("TextSecondaryBrush", oscuro ? "#CBD5E1" : "#6B7280");
        Establecer("TextMutedBrush", oscuro ? "#94A3B8" : "#9CA3AF");
        Establecer("AppBorderBrush", oscuro ? "#334155" : "#E5E7EB");
        Establecer("SelectionBackgroundBrush", oscuro ? "#1E3A5F" : "#DBEAFE");
        Establecer("SelectionBorderBrush", oscuro ? "#60A5FA" : "#2563EB");
        Establecer("SelectionForegroundBrush", oscuro ? "#F8FAFC" : "#1F2937");
        Establecer("SecondaryButtonBackgroundBrush", oscuro ? "#1E293B" : "#EEF2FF");
        Establecer("SecondaryButtonForegroundBrush", oscuro ? "#BFDBFE" : "#1E3A8A");
        Establecer("SecondaryButtonBorderBrush", oscuro ? "#475569" : "#C7D2FE");
        Establecer("WarningSurfaceBrush", oscuro ? "#422006" : "#FFFBEB");
        Establecer("WarningBorderBrush", oscuro ? "#92400E" : "#FDE68A");
        Establecer("WarningTextBrush", oscuro ? "#FCD34D" : "#92400E");
        Establecer("DangerSurfaceBrush", oscuro ? "#B4232D" : "#FEF2F2");
        Establecer("DangerBorderBrush", oscuro ? "#E05260" : "#FECACA");
        Establecer("DangerTextBrush", oscuro ? "#FFFFFF" : "#B91C1C");
        Establecer("DetailHeaderSurfaceBrush", oscuro ? "#172D4D" : "#EFF6FF");
        Establecer("DetailHeaderBorderBrush", oscuro ? "#315B8A" : "#BFDBFE");
        Establecer("DetailHeaderTitleBrush", oscuro ? "#BFDBFE" : "#1D4ED8");
        Establecer("DetailHeaderSubtitleBrush", oscuro ? "#93C5FD" : "#2563EB");
        Establecer("SuccessSurfaceBrush", oscuro ? "#12362F" : "#ECFDF5");
        Establecer("SuccessBorderBrush", oscuro ? "#18735F" : "#A7F3D0");
        Establecer("SuccessTextBrush", oscuro ? "#6EE7B7" : "#047857");
    }

    private static void Establecer(string clave, string color) =>
        Application.Current!.Resources[clave] = new SolidColorBrush(Color.Parse(color));
}
