using System;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Threading.Tasks;
using System.Text.RegularExpressions;

namespace centralita.Core.Services;

/// <summary>Registro técnico local; nunca contiene contraseñas ni tokens.</summary>
public static class AppLog
{
    private static readonly SemaphoreSlim Bloqueo = new SemaphoreSlim(1, 1);

    private static string Directorio => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "davalonie",
        "GESSEC",
        "logs");

    private static string Ruta => Path.Combine(Directorio, $"centralita-{DateTime.Now:yyyy-MM-dd}.log");

    public static async Task<string> ExportarAsync()
    {
        await Bloqueo.WaitAsync();
        try
        {
            Directory.CreateDirectory(Directorio);
            string descargas = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            Directory.CreateDirectory(descargas);
            string destino = Path.Combine(descargas, $"gessec-registros-{DateTime.Now:yyyyMMdd-HHmmss}.zip");

            using ZipArchive zip = ZipFile.Open(destino, ZipArchiveMode.Create);
            foreach (string archivo in Directory.EnumerateFiles(Directorio, "*.log"))
            {
                zip.CreateEntryFromFile(archivo, Path.GetFileName(archivo), CompressionLevel.Optimal);
            }

            return destino;
        }
        finally
        {
            Bloqueo.Release();
        }
    }

    public static void Error(string contexto, Exception excepcion) =>
        _ = EscribirAsync("ERROR", contexto, excepcion.ToString());

    public static void Aviso(string contexto, string detalle) =>
        _ = EscribirAsync("WARN", contexto, detalle);

    private static async Task EscribirAsync(string nivel, string contexto, string detalle)
    {
        bool bloqueoAdquirido = false;
        try
        {
            await Bloqueo.WaitAsync();
            bloqueoAdquirido = true;
            Directory.CreateDirectory(Directorio);
            LimpiarLogsAntiguos();
            if (File.Exists(Ruta) && new FileInfo(Ruta).Length > 10 * 1024 * 1024) return;
            detalle = Sanitizar(detalle);
            string linea = $"{DateTimeOffset.Now:O} [{nivel}] {contexto}{Environment.NewLine}{detalle}{Environment.NewLine}";
            await File.AppendAllTextAsync(Ruta, linea);
        }
        catch
        {
            // El registro es auxiliar y nunca debe interrumpir la aplicación.
        }
        finally
        {
            if (bloqueoAdquirido)
            {
                Bloqueo.Release();
            }
        }
    }

    private static string Sanitizar(string texto)
    {
        string limpio = Regex.Replace(texto, "(?i)(authorization|token|password|contraseña)[=: ]+[^\\s,;]+", "$1=[OCULTO]");
        limpio = Regex.Replace(limpio, "(?i)(nif|telefono|teléfono|busqueda|búsqueda)=([^&\\s]+)", "$1=[OCULTO]");
        return limpio;
    }

    private static void LimpiarLogsAntiguos()
    {
        DateTime limite = DateTime.UtcNow.AddDays(-14);
        foreach (string archivo in Directory.EnumerateFiles(Directorio, "centralita-*.log"))
        {
            try { if (File.GetLastWriteTimeUtc(archivo) < limite) File.Delete(archivo); }
            catch { }
        }
    }
}
