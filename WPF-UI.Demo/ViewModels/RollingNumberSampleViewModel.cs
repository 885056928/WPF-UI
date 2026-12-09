using System;
using System.ComponentModel;
using System.Windows.Input;

namespace WpfControls.Demo.ViewModels;

public class RollingNumberSampleViewModel : INotifyPropertyChanged
{
    public RollingNumberSampleViewModel()
    {
        IncreaseCommand = new ChangeNumberCommand(IncreaseValue);
        DecreaseCommand = new ChangeNumberCommand(DecreaseValue);
    }

    private const decimal Step = 17.25m;
    private decimal value = 128.50m;

    public event PropertyChangedEventHandler? PropertyChanged;

    #region 属性

    public decimal Value
    {
        get => value;
        private set
        {
            this.value = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
        }
    }

    #endregion

    #region 命令

    public ICommand IncreaseCommand { get; }

    public ICommand DecreaseCommand { get; }

    #endregion

    #region 方法

    private void IncreaseValue() => Value += Step;

    private void DecreaseValue() => Value -= Step;

    #endregion

    private sealed class ChangeNumberCommand : ICommand
    {
        public ChangeNumberCommand(Action execute)
        {
            this.execute = execute;
        }

        private readonly Action execute;

        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) => execute();
    }
}
