using System.ComponentModel;

namespace WpfControls.Demo.ViewModels;

public class NumericUpDownSampleViewModel : INotifyPropertyChanged
{
    private double currentValue = 1.25d;

    #region 属性

    public event PropertyChangedEventHandler? PropertyChanged;

    public double Value
    {
        get => currentValue;
        set
        {
            if (currentValue == value)
            {
                return;
            }

            currentValue = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
        }
    }

    #endregion
}
