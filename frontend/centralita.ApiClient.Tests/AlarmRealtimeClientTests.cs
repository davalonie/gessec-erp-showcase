using Centralita.ApiClient;
using Xunit;

namespace Centralita.ApiClient.Tests;

public sealed class AlarmRealtimeClientTests
{
    [Fact]
    public async Task Conexion_stomp_agota_el_tiempo_y_cancela_la_lectura()
    {
        TaskCompletionSource<bool> operationCancelled = new(TaskCreationOptions.RunContinuationsAsynchronously);

        TimeoutException error = await Assert.ThrowsAsync<TimeoutException>(() =>
            AlarmRealtimeClient.RunWithTimeoutAsync(
                async token =>
                {
                    try
                    {
                        await Task.Delay(Timeout.InfiniteTimeSpan, token);
                        return true;
                    }
                    catch (OperationCanceledException)
                    {
                        operationCancelled.TrySetResult(true);
                        throw;
                    }
                },
                TimeSpan.FromMilliseconds(50),
                TimeProvider.System,
                "El servidor no confirmó la conexión STOMP a tiempo.",
                TestContext.Current.CancellationToken));

        Assert.Equal("El servidor no confirmó la conexión STOMP a tiempo.", error.Message);
        Assert.True(await operationCancelled.Task.WaitAsync(TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken));
    }
}
