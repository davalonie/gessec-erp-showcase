using Avalonia.Controls;
using Avalonia.Platform.Storage;
using centralita.Modules.Informes.ViewModels;

namespace centralita.Modules.Informes.Views;

public partial class InformesView : UserControl
{
    public InformesView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => ConectarSelectorCarpeta();
    }

    private void ConectarSelectorCarpeta()
    {
        if (DataContext is InformesViewModel vm)
        {
            vm.SeleccionarCarpetaAsync = SeleccionarCarpetaAsync;
        }
    }

    private async System.Threading.Tasks.Task<string?> SeleccionarCarpetaAsync()
    {
        TopLevel? nivelSuperior = TopLevel.GetTopLevel(this);
        if (nivelSuperior?.StorageProvider == null) return null;
        System.Collections.Generic.IReadOnlyList<IStorageFolder> carpetas =
            await nivelSuperior.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = "Seleccionar carpeta para el informe",
                AllowMultiple = false
            });
        return carpetas.Count == 0 ? null : carpetas[0].TryGetLocalPath();
    }
}
