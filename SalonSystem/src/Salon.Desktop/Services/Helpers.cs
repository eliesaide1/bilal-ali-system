using System.Globalization;
using System.Windows;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Salon.Desktop.Services;

/// <summary>Short messages shown at the top of the main window from anywhere in the program.</summary>
public static class Toast
{
    public static event Action<string, bool>? Shown;

    public static void Error(string message) => Shown?.Invoke(message, true);
    public static void Info(string message) => Shown?.Invoke(message, false);
}

public static class Fmt
{
    public static string Currency { get; set; } = "$";

    public static string Money(decimal amount) => Currency + amount.ToString("N2", CultureInfo.InvariantCulture);

    /// <summary>Accepts "12.5" and "12,5".</summary>
    public static bool TryParseDecimal(string? text, out decimal value) =>
        decimal.TryParse((text ?? "").Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value);
}

/// <summary>A choice in a drop-down list.</summary>
public record Option<T>(T Value, string Label)
{
    public override string ToString() => Label;
}

/// <summary>Base of every screen: runs server calls, shows their errors, and tracks "busy".</summary>
public abstract partial class ViewModelBase : ObservableObject
{
    private int _running;

    [ObservableProperty]
    private bool _isBusy;

    public virtual Task LoadAsync() => Task.CompletedTask;

    /// <summary>Runs a server call. An error is shown to the user and false is returned, so the caller just stops.</summary>
    protected async Task<bool> RunAsync(Func<Task> action)
    {
        _running++;
        IsBusy = true;
        try
        {
            await action();
            return true;
        }
        catch (ApiException ex)
        {
            // 401 = the session ended: the program is already going back to the login window.
            if (ex.Status != 401) Toast.Error(ex.Message);
            return false;
        }
        finally
        {
            if (--_running == 0) IsBusy = false;
        }
    }
}

// ---------- XAML converters ----------

/// <summary>true -> Visible. ConverterParameter=invert flips it.</summary>
public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool visible = value is true;
        if (parameter as string == "invert") visible = !visible;
        return visible ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>Something (not null, not empty text, not zero) -> Visible. ConverterParameter=invert flips it.</summary>
public class HasValueToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool visible = value switch { null => false, string s => s.Length > 0, int n => n != 0, _ => true };
        if (parameter as string == "invert") visible = !visible;
        return visible ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}

public class MoneyConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value switch { decimal d => Fmt.Money(d), null => "", _ => value.ToString() ?? "" };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}

public class YesNoConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => Loc.T(value is true ? "yes" : "no");

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>An HTTP status code below 400 -> true.</summary>
public class IsSuccessConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is int status && status < 400;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
