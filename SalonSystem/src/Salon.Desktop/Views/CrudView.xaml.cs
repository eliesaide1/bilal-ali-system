using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Salon.Desktop.Services;
using Salon.Desktop.ViewModels;

namespace Salon.Desktop.Views;

/// <summary>The shared list page. Its table columns are built from the fields of the view model.</summary>
public partial class CrudView : UserControl
{
    public CrudView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => BuildColumns();
    }

    private void BuildColumns()
    {
        Table.Columns.Clear();
        if (DataContext is not CrudViewModel vm) return;

        foreach (var field in vm.Fields)
        {
            var binding = new Binding(field.Key);
            bool number = field.Type is FieldType.Int or FieldType.Money or FieldType.Percent;
            switch (field.Type)
            {
                case FieldType.Money: binding.Converter = (IValueConverter)FindResource("Money"); break;
                case FieldType.Bool: binding.Converter = (IValueConverter)FindResource("YesNo"); break;
                case FieldType.Percent: binding.StringFormat = "{0:0.##}%"; break;
            }
            Table.Columns.Add(new DataGridTextColumn
            {
                Header = Loc.T(field.LabelKey),
                Binding = binding,
                ElementStyle = (Style)FindResource(number ? "CellNumber" : "CellText"),
                // Names and notes take the free space; numbers and yes/no stay narrow.
                Width = field.Type is FieldType.Text or FieldType.Multiline ? new DataGridLength(1, DataGridLengthUnitType.Star) : new DataGridLength(1, DataGridLengthUnitType.Auto),
                MinWidth = 90,
            });
        }
        if (vm.CanEdit) Table.Columns.Add(new DataGridTemplateColumn { CellTemplate = (DataTemplate)FindResource("EditCell"), Width = DataGridLength.Auto });
    }

    private void Table_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is CrudViewModel { CanEdit: true } vm && Table.SelectedItem is { } row) vm.EditCommand.Execute(row);
    }
}
