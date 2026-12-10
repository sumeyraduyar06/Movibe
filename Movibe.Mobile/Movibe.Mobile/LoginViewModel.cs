using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Movibe.Shared;

namespace Movibe.Mobile
{
    public class LoginViewModel : INotifyPropertyChanged
    {
        private readonly ApiService _apiService;

        private string _email = string.Empty;
        private string _password = string.Empty;
        private string _errorMessage = string.Empty;
        private bool _isPasswordHidden = true;
        private bool _isBusy;

        public event PropertyChangedEventHandler? PropertyChanged;

        public LoginViewModel(ApiService apiService)
        {
            _apiService = apiService;
            LoginCommand = new Command(async () => await LoginAsync(), () => !IsBusy);
            GoToRegisterCommand = new Command(async () => await GoToRegisterAsync(), () => !IsBusy);
            TogglePasswordVisibilityCommand = new Command(() => IsPasswordHidden = !IsPasswordHidden);
        }

        public string Email
        {
            get => _email;
            set => SetProperty(ref _email, value);
        }

        public string Password
        {
            get => _password;
            set => SetProperty(ref _password, value);
        }

        public string ErrorMessage
        {
            get => _errorMessage;
            set
            {
                if (SetProperty(ref _errorMessage, value))
                {
                    OnPropertyChanged(nameof(HasError));
                }
            }
        }

        public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

        public bool IsPasswordHidden
        {
            get => _isPasswordHidden;
            set
            {
                if (SetProperty(ref _isPasswordHidden, value))
                {
                    OnPropertyChanged(nameof(PasswordToggleText));
                }
            }
        }

        public string PasswordToggleText => IsPasswordHidden ? "Göster" : "Gizle";

        public bool IsBusy
        {
            get => _isBusy;
            set
            {
                if (SetProperty(ref _isBusy, value))
                {
                    OnPropertyChanged(nameof(IsNotBusy));
                    ((Command)LoginCommand).ChangeCanExecute();
                    ((Command)GoToRegisterCommand).ChangeCanExecute();
                }
            }
        }

        public bool IsNotBusy => !IsBusy;

        public ICommand LoginCommand { get; }
        public ICommand GoToRegisterCommand { get; }
        public ICommand TogglePasswordVisibilityCommand { get; }

        public async Task LoginAsync()
        {
            if (IsBusy)
            {
                return;
            }

            ErrorMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
            {
                ErrorMessage = "Lütfen e-posta ve şifre alanlarını doldurun.";
                return;
            }

            try
            {
                IsBusy = true;

                var dto = new LoginDto
                {
                    Email = Email.Trim(),
                    Password = Password
                };

                await _apiService.LoginAsync(dto);

                if (Shell.Current is not null)
                {
                    await Shell.Current.GoToAsync("//MainPage");
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = ex.Message;
            }
            finally
            {
                IsBusy = false;
            }
        }

        public async Task GoToRegisterAsync()
        {
            if (Shell.Current is not null)
            {
                await Shell.Current.GoToAsync("RegisterPage");
            }
        }

        private bool SetProperty<T>(ref T backingStore, T value, [CallerMemberName] string propertyName = "")
        {
            if (EqualityComparer<T>.Default.Equals(backingStore, value))
            {
                return false;
            }

            backingStore = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        private void OnPropertyChanged([CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
