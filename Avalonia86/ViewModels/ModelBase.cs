using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Avalonia86.ViewModels;

/// <summary>
/// Base class for classes that must tell the UI when a property has changed.
/// </summary>
public abstract class ModelBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler PropertyChanged;

    /// <summary>
    /// Tells the UI that a property has changed.
    /// </summary>
    /// <param name="property_name">Leave out to use the name of the property that makes the call.</param>
    public void RaisePropertyChanged([CallerMemberName] string property_name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property_name));
    }

    /// <summary>
    /// Sets the field, and tells the UI about it if the value is different from before.
    /// </summary>
    protected void RaiseAndSetIfChanged<T>(ref T field, T value, [CallerMemberName] string property_name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return;

        field = value;
        RaisePropertyChanged(property_name);
    }
}
