using System;
using System.Diagnostics;
using OpenTelemetry;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace centralita.Core.Services;

public static class TelemetryApp
{
    public static readonly ActivitySource Source = new("GesSec.Centralita");
    private static TracerProvider? _provider;

    public static void Initialize()
    {
        string? endpoint = Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT");
        if (string.IsNullOrWhiteSpace(endpoint)) return;
        _provider = Sdk.CreateTracerProviderBuilder()
            .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService("gessec-centralita"))
            .AddSource(Source.Name)
            .AddHttpClientInstrumentation(options => options.RecordException = true)
            .AddOtlpExporter(options => options.Endpoint = new Uri(endpoint))
            .Build();
    }
}
