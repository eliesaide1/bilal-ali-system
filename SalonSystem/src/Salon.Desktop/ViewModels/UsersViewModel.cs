using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Salon.Contracts;
using Salon.Desktop.Services;
using Salon.Domain;

namespace Salon.Desktop.ViewModels;

public class UserRow(UserDto dto)
{
    public UserDto Dto { get; } = dto;
    public string Name => Dto.Name;
    public string Username => Dto.Username;
    public string Role => Loc.T("role_" + Dto.Role);
    public string Active => Loc.T(Dto.IsActive ? "yes" : "no");
    public bool IsActive => Dto.IsActive;
}

public partial class UserEditor : ObservableObject
{
    public int? Id { get; init; }

    /// <summary>The admin cannot disable or demote their own account.</summary>
    public bool IsSelf { get; init; }
    public bool CanChangeAccess => !IsSelf;
    public bool CanDisable => Id is not null && !IsSelf;
    public string Title => Loc.T(Id is null ? "usr_addTitle" : "usr_editTitle");
    public string PasswordLabel => Loc.T(Id is null ? "auth_password8" : "usr_newPassword");
    public List<Option<UserRole>> Roles { get; } = Enum.GetValues<UserRole>().Select(r => new Option<UserRole>(r, Loc.T("role_" + r))).ToList();

    [ObservableProperty]
    private string _name = "";

    [ObservableProperty]
    private string _username = "";

    [ObservableProperty]
    private Option<UserRole>? _role;

    [ObservableProperty]
    private bool _isActive = true;

    /// <summary>Filled by the password box of the page (a password box cannot be data-bound).</summary>
    public string Password { get; set; } = "";
}

/// <summary>Admin only: the people who can log in.</summary>
public partial class UsersViewModel : ViewModelBase
{
    [ObservableProperty]
    private List<UserRow> _rows = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEditing))]
    private UserEditor? _editor;

    public bool IsEditing => Editor is not null;

    public override Task LoadAsync() => RunAsync(async () =>
        Rows = (await App.Api.GetAsync<List<UserDto>>("users")).Select(u => new UserRow(u)).ToList());

    [RelayCommand]
    private void Add()
    {
        var editor = new UserEditor();
        editor.Role = editor.Roles.First(r => r.Value == UserRole.Staff);
        Editor = editor;
    }

    [RelayCommand]
    private void Edit(UserRow row)
    {
        var editor = new UserEditor { Id = row.Dto.Id, IsSelf = row.Dto.Id == App.Api.User?.Id, Name = row.Dto.Name, Username = row.Dto.Username, IsActive = row.Dto.IsActive };
        editor.Role = editor.Roles.First(r => r.Value == row.Dto.Role);
        Editor = editor;
    }

    [RelayCommand]
    private void CancelEdit() => Editor = null;

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (Editor is not { } form) return;
        var request = new SaveUserRequest
        {
            Name = form.Name,
            Username = form.Username,
            Password = form.Password.Length == 0 ? null : form.Password,
            Role = form.Role?.Value ?? UserRole.Staff,
            IsActive = form.IsActive,
        };
        bool saved = await RunAsync(async () =>
        {
            if (form.Id is { } id) await App.Api.PutAsync<UserDto>($"users/{id}", request);
            else await App.Api.PostAsync<UserDto>("users", request);
        });
        if (!saved) return;
        Editor = null;
        await LoadAsync();
    }
}
