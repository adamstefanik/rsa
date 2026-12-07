using System.Windows.Input;

namespace RsaCipher.Wpf.Common;

/// <summary>
/// Prepojí tlačidlo s asynchrónnou metódou. Kým metóda beží, tlačidlo je neaktívne,
/// takže sa nedá spustiť dvakrát. Hľadanie veľkých prvočísel tak nezamrazí okno.
/// </summary>
public class AsyncRelayCommand : ICommand
{
    private readonly Func<Task> _execute;
    private readonly Func<bool>? _canExecute;
    private bool _isRunning;

    public AsyncRelayCommand(Func<Task> execute, Func<bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => !_isRunning && (_canExecute == null || _canExecute());

    // async void je tu v poriadku: Execute z ICommand je obsluha udalosti a nemá kam vrátiť Task.
    public async void Execute(object? parameter)
    {
        if (!CanExecute(parameter))
        {
            return;
        }

        _isRunning = true;
        RaiseCanExecuteChanged();
        try
        {
            await _execute();
        }
        finally
        {
            _isRunning = false;
            RaiseCanExecuteChanged();
        }
    }

    public void RaiseCanExecuteChanged() => CommandManager.InvalidateRequerySuggested();
}
