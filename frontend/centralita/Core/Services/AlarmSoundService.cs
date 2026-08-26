using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace centralita.Core.Services;

public static class AlarmSoundService
{
    private static readonly object Sync = new();
    private static DateTime _ultimoAviso = DateTime.MinValue;

    public static void ReproducirSiProcede()
    {
        if (!ConfiguracionApp.Cargar().AvisosSonoros) return;

        lock (Sync)
        {
            if (DateTime.UtcNow - _ultimoAviso < TimeSpan.FromSeconds(2)) return;
            _ultimoAviso = DateTime.UtcNow;
        }

        _ = Task.Run(Reproducir);
    }

    private static void Reproducir()
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                MessageBeep(0x00000030);
            }
            else
            {
                // Campana del terminal: no depende de APIs exclusivas de Windows.
                Console.Write("\a");
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("Aviso sonoro", ex);
        }
    }

    [DllImport("user32.dll")]
    private static extern bool MessageBeep(uint type);
}
