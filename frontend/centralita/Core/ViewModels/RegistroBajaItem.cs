using System;
using System.Threading.Tasks;
using System.Windows.Input;
using centralita.Core.Services;
using centralita.ViewModels;

namespace centralita.Core.ViewModels;

public sealed class RegistroBajaItem(long id,string titulo,string detalle,Func<long,Task> reactivar)
{
    public long Id{get;}=id;public string Titulo{get;}=titulo;public string Detalle{get;}=detalle;
    public ICommand ReactivarCommand{get;}=new AsyncRelayCommand(()=>reactivar(id));
}
