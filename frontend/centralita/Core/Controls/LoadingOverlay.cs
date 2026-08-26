using Avalonia;
using Avalonia.Controls;

namespace centralita.Core.Controls;

public sealed class LoadingOverlay : StackPanel
{
    public static readonly StyledProperty<bool> IsActiveProperty =
        AvaloniaProperty.Register<LoadingOverlay, bool>(nameof(IsActive));
    public static readonly StyledProperty<string> MessageProperty =
        AvaloniaProperty.Register<LoadingOverlay, string>(nameof(Message), "Cargando…");

    private readonly TextBlock _text;

    public LoadingOverlay()
    {
        Spacing = 8;
        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center;
        Children.Add(new ProgressBar { IsIndeterminate = true, Width = 180, Height = 5 });
        _text = new TextBlock { HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center };
        Children.Add(_text);
        Actualizar();
    }

    public bool IsActive { get => GetValue(IsActiveProperty); set => SetValue(IsActiveProperty, value); }
    public string Message { get => GetValue(MessageProperty); set => SetValue(MessageProperty, value); }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsActiveProperty || change.Property == MessageProperty) Actualizar();
    }

    private void Actualizar()
    {
        if (_text == null) return;
        IsVisible = IsActive;
        _text.Text = Message;
    }
}
