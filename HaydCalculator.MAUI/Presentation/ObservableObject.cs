using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace HaydCalculator.Presentation;

/// <summary>
/// Base class for view models: tells the bindings when a property value has changed.
/// </summary>
public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    /// <summary>
    /// Sets the backing field and raises <see cref="PropertyChanged"/>, unless the value is the same as before.
    /// </summary>
    /// <returns>
    /// Whether the value has changed.
    /// </returns>
    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}
