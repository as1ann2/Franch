using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Diagnostics;

namespace FranchaisDesktop.ViewModels
{
    public partial class MainWindowViewModel : ObservableObject
    {
        public string Greeting => "Добро пожаловать в личный кабинет!";
        
        [ObservableProperty]
        private double _sidebarWidth = 200;
        
        [ObservableProperty]
        private bool _isUserMenuOpen = false;

        // Языки
        public ObservableCollection<Language> Languages { get; } = new()
        {
            new Language { Code = "ru", Name = "Русский" },
            new Language { Code = "en", Name = "English" }
        };

        [ObservableProperty]
        private Language _selectedLanguage;

        public MainWindowViewModel()
        {
            SelectedLanguage = Languages[0]; // Русский по умолчанию
        }

        [RelayCommand]
        private void ToggleSidebar()
        {
            SidebarWidth = SidebarWidth == 200 ? 0 : 200;
        }

        [RelayCommand]
        private void ToggleUserMenu()
        {
            IsUserMenuOpen = !IsUserMenuOpen;
        }

        [RelayCommand]
        private void OpenProfile()
        {
            IsUserMenuOpen = false;
            Debug.WriteLine("Открыть профиль пользователя");
            // Здесь логика открытия профиля
        }

        [RelayCommand]
        private void SwitchAccount()
        {
            IsUserMenuOpen = false;
            Debug.WriteLine("Сменить аккаунт");
            // Здесь логика смены аккаунта
        }

        [RelayCommand]
        private void Logout()
        {
            IsUserMenuOpen = false;
            Debug.WriteLine("Выход из системы");
            // Здесь логика выхода
        }
    }

    public class Language
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }
}