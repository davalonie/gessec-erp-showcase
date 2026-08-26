using System;
using System.Windows.Input;

namespace centralita.ViewModels;

/// <summary>Versión con parámetro tipado de <see cref="RelayCommand"/>.</summary>
public class RelayCommand<T> : ICommand
{
    private readonly Action<T?> _execute;
    private readonly Func<T?, bool>? _canExecute;

    public RelayCommand(Action<T?> execute, Func<T?, bool>? canExecute = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter)
    {
        if (_canExecute == null)
        {
            return true;
        }

        return _canExecute(parameter is T valor ? valor : default);
    }

    public void Execute(object? parameter)
    {
        _execute(parameter is T valor ? valor : default);
    }

    public void RaiseCanExecuteChanged()
    {
        CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
