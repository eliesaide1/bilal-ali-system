using System.Collections.ObjectModel;
using System.Globalization;
using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Salon.Contracts;
using Salon.Desktop.Services;

namespace Salon.Desktop.ViewModels;

public enum FieldType
{
    Text,
    Multiline,
    Int,
    Money,
    Percent,
    Bool,
}

/// <summary>One column of a list and one input of its form. Key is the property name on the record.</summary>
public record FieldDef(string Key, string LabelKey, FieldType Type, bool Required = false, bool AdminOnly = false);

public partial class FieldInput(FieldDef def) : ObservableObject
{
    public FieldDef Def { get; } = def;
    public string Label => Loc.T(Def.LabelKey) + (Def.Required ? " *" : "");
    public bool IsBool => Def.Type == FieldType.Bool;
    public bool IsMultiline => Def.Type == FieldType.Multiline;
    public bool IsSingleLine => !IsBool && !IsMultiline;

    [ObservableProperty]
    private string _text = "";

    [ObservableProperty]
    private bool _flag = true;
}

/// <summary>
/// A list with search and an add/edit form. The same page serves stylists, services, products and clients:
/// only the list of fields differs.
/// </summary>
public abstract partial class CrudViewModel(string titleKey, bool canEdit, IEnumerable<FieldDef> fields) : ViewModelBase
{
    public string Title => Loc.T(titleKey);
    public bool CanEdit { get; } = canEdit;

    /// <summary>Staff neither see nor send the admin-only fields (cost, commission).</summary>
    public IReadOnlyList<FieldDef> Fields { get; } = fields.Where(f => App.Api.IsAdmin || !f.AdminOnly).ToList();

    public ObservableCollection<FieldInput> Inputs { get; } = [];

    [ObservableProperty]
    private IReadOnlyList<object> _rows = [];

    [ObservableProperty]
    private string _search = "";

    [ObservableProperty]
    private bool _isEditing;

    [ObservableProperty]
    private string _editorTitle = "";

    public bool IsEmpty => Rows.Count == 0;

    partial void OnSearchChanged(string value) => ApplyFilter();

    partial void OnRowsChanged(IReadOnlyList<object> value) => OnPropertyChanged(nameof(IsEmpty));

    protected abstract void ApplyFilter();
    protected abstract void BeginEdit(object? row);
    protected abstract Task SaveCoreAsync();

    [RelayCommand]
    private void Add() => BeginEdit(null);

    [RelayCommand]
    private void Edit(object row) => BeginEdit(row);

    [RelayCommand]
    private void CancelEdit() => IsEditing = false;

    [RelayCommand]
    private Task SaveAsync() => SaveCoreAsync();
}

public class CrudViewModel<T>(string endpoint, string titleKey, bool canEdit, IEnumerable<FieldDef> fields)
    : CrudViewModel(titleKey, canEdit, fields) where T : class, IHasId, new()
{
    private static readonly PropertyInfo[] Properties = typeof(T).GetProperties().Where(p => p.CanRead && p.CanWrite).ToArray();
    private List<T> _all = [];
    private T? _editing;

    public override Task LoadAsync() => RunAsync(async () =>
    {
        _all = await App.Api.GetAsync<List<T>>(endpoint);
        ApplyFilter();
    });

    protected override void ApplyFilter()
    {
        string query = Search.Trim();
        Rows = query.Length == 0 ? _all : _all.Where(r => $"{Get(r, "Name")} {Get(r, "Phone")}".Contains(query, StringComparison.CurrentCultureIgnoreCase)).ToList();
    }

    protected override void BeginEdit(object? row)
    {
        _editing = row as T;
        EditorTitle = $"{Loc.T(_editing is null ? "addTitle" : "editTitle")}: {Title}";
        Inputs.Clear();
        foreach (var field in Fields)
        {
            object? value = _editing is null ? null : Get(_editing, field.Key);
            var input = new FieldInput(field);
            if (field.Type == FieldType.Bool) input.Flag = _editing is null || value is true;
            else input.Text = value switch
            {
                null => "",
                decimal d => d.ToString(field.Type == FieldType.Money ? "0.00" : "0.##", CultureInfo.InvariantCulture),
                _ => value.ToString() ?? "",
            };
            Inputs.Add(input);
        }
        IsEditing = true;
    }

    protected override async Task SaveCoreAsync()
    {
        // Start from the record as it was read (keeps its id and row version), then apply the form.
        var record = new T();
        if (_editing is not null)
            foreach (var property in Properties) property.SetValue(record, property.GetValue(_editing));

        foreach (var input in Inputs)
        {
            var property = Properties.First(p => p.Name == input.Def.Key);
            Type type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
            string text = input.Text.Trim();
            if (input.Def.Required && !input.IsBool && text.Length == 0)
            {
                Toast.Error(Loc.T("requiredField", Loc.T(input.Def.LabelKey)));
                return;
            }

            object? value;
            if (type == typeof(bool)) value = input.Flag;
            else if (type == typeof(string)) value = text;
            else if (text.Length == 0) value = Activator.CreateInstance(type); // empty number = 0
            else if (type == typeof(int) && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int whole)) value = whole;
            else if (type == typeof(decimal) && Fmt.TryParseDecimal(text, out decimal amount)) value = amount;
            else
            {
                Toast.Error(Loc.T("invalidNumber", Loc.T(input.Def.LabelKey)));
                return;
            }
            property.SetValue(record, value);
        }

        bool saved = await RunAsync(async () =>
        {
            if (_editing is null) await App.Api.PostAsync<T>(endpoint, record);
            else await App.Api.PutAsync<T>($"{endpoint}/{_editing.Id}", record);
        });
        if (!saved) return;
        IsEditing = false;
        await LoadAsync();
    }

    private static object? Get(T record, string key) => Properties.FirstOrDefault(p => p.Name == key)?.GetValue(record);
}
