using System.Threading.Tasks;

namespace centralita.ViewModels;

public interface INavigationViewModel
{
    Task OnNavigatedToAsync();

    Task OnNavigatedFromAsync();
}