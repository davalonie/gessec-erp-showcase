using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace centralita.Core.Controls;

public sealed class StatusBanner : Border
{
    public static readonly StyledProperty<string> MessageProperty =
        AvaloniaProperty.Register<StatusBanner, string>(nameof(Message), string.Empty);
    public static readonly StyledProperty<bool> IsErrorProperty =
        AvaloniaProperty.Register<StatusBanner, bool>(nameof(IsError));

    private readonly TextBlock _text;

    public StatusBanner()
    {
        CornerRadius = new CornerRadius(10);
        Padding = new Thickness(14, 9);
        _text = new TextBlock { FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap };
        Child = _text;
        Actualizar();
    }

    public string Message { get => GetValue(MessageProperty); set => SetValue(MessageProperty, value); }
    public bool IsError { get => GetValue(IsErrorProperty); set => SetValue(IsErrorProperty, value); }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == MessageProperty || change.Property == IsErrorProperty) Actualizar();
    }

    private void Actualizar()
    {
        if (_text == null) return;
        _text.Text = Message;
        Background = Recurso(IsError ? "DangerSurfaceBrush" : "SuccessSurfaceBrush", IsError ? "#FEF2F2" : "#ECFDF5");
        BorderBrush = Recurso(IsError ? "DangerBorderBrush" : "SuccessBorderBrush", IsError ? "#FECACA" : "#A7F3D0");
        BorderThickness = new Thickness(1);
        _text.Foreground = Recurso(IsError ? "DangerTextBrush" : "SuccessTextBrush", IsError ? "#B91C1C" : "#047857");
    }

    private static IBrush Brocha(string color) => new SolidColorBrush(Color.Parse(color));

    private static IBrush Recurso(string clave, string respaldo) =>
        Application.Current?.TryFindResource(clave, out object? valor) == true && valor is IBrush brocha
            ? brocha
            : Brocha(respaldo);
}
