using centralita.Core.Services;
using centralita.Core.ViewModels;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace centralita.Tests;

public sealed class ListadoPaginadoViewModelTests
{
    [Fact]
    public async Task Debounce_solo_publica_la_ultima_busqueda()
    {
        ManualScheduler scheduler = new();
        using TestViewModel vm = new(scheduler);
        vm.Search();
        vm.Search();
        scheduler.Release();
        await vm.WaitForReloadAsync(TestContext.Current.CancellationToken);
        Assert.Equal(1, vm.Reloads);
    }

    [Fact]
    public async Task Refrescar_no_permite_doble_ejecucion()
    {
        using TestViewModel vm = new(new ManualScheduler());
        TaskCompletionSource gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        vm.NextReload = gate.Task;
        vm.RefrescarCommand.Execute(null);
        vm.RefrescarCommand.Execute(null);
        Assert.Equal(1, vm.Reloads);
        Assert.False(vm.RefrescarCommand.CanExecute(null));
        gate.SetResult();
        await Task.Delay(20, TestContext.Current.CancellationToken);
        Assert.True(vm.RefrescarCommand.CanExecute(null));
    }

    [Fact]
    public async Task Navegacion_restaura_pagina_si_falla_la_carga()
    {
        using TestViewModel vm = new(new ManualScheduler());
        vm.ConfigurePagination(0, 2);
        vm.FailReload = true;
        vm.PaginaSiguienteCommand.Execute(null);
        await Task.Delay(20, TestContext.Current.CancellationToken);
        Assert.Equal(0, vm.Page);
    }

    [Fact]
    public async Task Carga_fallida_conserva_datos_y_expone_error()
    {
        using TestViewModel vm = new(new ManualScheduler());
        vm.Items.Add(7);
        await vm.LoadFailing();
        Assert.Equal(new[] { 7 }, vm.Items);
        Assert.True(vm.HayErrorCarga);
        Assert.NotNull(vm.ErrorCarga);
    }

    private sealed class TestViewModel(IAsyncScheduler scheduler) : ListadoPaginadoViewModel<int>(scheduler)
    {
        private readonly TaskCompletionSource _reloadCompleted =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public int Reloads { get; private set; }
        public int Page => _paginaActual;
        public System.Collections.Generic.List<int> Items { get; } = new();
        public Task NextReload { get; set; } = Task.CompletedTask;
        public bool FailReload { get; set; }
        public void Search() => DispararBusquedaConRetardo();
        public Task WaitForReloadAsync(CancellationToken token) =>
            _reloadCompleted.Task.WaitAsync(TimeSpan.FromSeconds(1), token);
        public void ConfigurePagination(int page, int total) { _paginaActual = page; _totalPaginas = total; RefrescarPaginacion(); }
        public Task LoadFailing() => EjecutarCargaAsync(
            () => throw new InvalidOperationException("fallo temporal"), _ => { });
        protected override async Task RecargarAsync()
        {
            Reloads++;
            _reloadCompleted.TrySetResult();
            await NextReload;
            if (FailReload) throw new InvalidOperationException("fallo");
        }
    }

    private sealed class ManualScheduler : IAsyncScheduler
    {
        private TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public async Task Delay(TimeSpan _, CancellationToken token) => await _gate.Task.WaitAsync(token);
        public void Release() => _gate.TrySetResult();
    }
}
