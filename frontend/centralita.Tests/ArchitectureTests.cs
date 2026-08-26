using centralita.Core.Auth;
using centralita.Core.Services;
using Xunit;

namespace centralita.Tests;
public sealed class ArchitectureTests
{
    [Fact]
    public void Sesion_y_buses_son_dependencias_de_instancia()
    {
        Assert.False(typeof(DesktopSessionCoordinator).IsAbstract&&typeof(DesktopSessionCoordinator).IsSealed);
        Assert.False(typeof(NavegacionBus).IsAbstract&&typeof(NavegacionBus).IsSealed);
        Assert.False(typeof(AlarmaActivaBus).IsAbstract&&typeof(AlarmaActivaBus).IsSealed);
        Assert.True(typeof(ISessionCoordinator).IsInterface);Assert.True(typeof(INavigationBus).IsInterface);Assert.True(typeof(IAlarmEventBus).IsInterface);
    }
}
