using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Movibe.Shared;

namespace Movibe.Mobile
{
    public class RegisterViewModel : INotifyPropertyChanged
    {
        private readonly ApiService _apiService;

        private string _username = string.Empty;
        private string _fullName = string.Empty;
        private string _ageText = string.Empty;
        private string _email = string.Empty;
        private string _password = string.Empty;
        private string _errorMessage = string.Empty;
        private bool _isPasswordHidden = true;
        private bool _isBusy;

        public event PropertyChangedEventHandler? PropertyChanged;

        public RegisterViewModel(ApiService apiService)
        {
            _apiService = apiService;
            RegisterCommand = new Command(async () => await RegisterAsync(), () => !IsBusy);
            GoToLoginCommand = new Command(async () => await GoToLoginAsync(), () => !IsBusy);
            TogglePasswordVisibilityCommand = new Command(() => IsPasswordHidden = !IsPasswordHidden);
        }

        public string Username
        {
            get => _username;
            set => SetProperty(ref _username, value);
        }

        public string FullName
        {
            get => _fullName;
            set => SetProperty(ref _fullName, value);
        }

        public string AgeText
        {
            get => _ageText;
            set => SetProperty(ref _ageText, value);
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
                    ((Command)RegisterCommand).ChangeCanExecute();
                    ((Command)GoToLoginCommand).ChangeCanExecute();
                }
            }
        }

        public bool IsNotBusy => !IsBusy;

        public ICommand RegisterCommand { get; }
        public ICommand GoToLoginCommand { get; }
        public ICommand TogglePasswordVisibilityCommand { get; }

        public async Task RegisterAsync()
        {
            if (IsBusy)
            {
                return;
            }

            ErrorMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(Username) ||
                string.IsNullOrWhiteSpace(FullName) ||
                string.IsNullOrWhiteSpace(AgeText) ||
                string.IsNullOrWhiteSpace(Email) ||
                string.IsNullOrWhiteSpace(Password))
            {
                ErrorMessage = "Lütfen tüm alanları eksiksiz doldurun.";
                return;
            }

            if (!int.TryParse(AgeText.Trim(), out var age) || age < 1 || age > 120)
            {
                ErrorMessage = "Lütfen 1 ile 120 arasında geçerli bir yaş girin.";
                return;
            }

            if (!Email.Contains('@') || !Email.Contains('.'))
            {
                ErrorMessage = "Lütfen geçerli bir e-posta adresi girin.";
                return;
            }

            try
            {
                IsBusy = true;

                var dto = new RegisterDto
                {
                    Username = Username.Trim(),
                    FullName = FullName.Trim(),
                    Age = age,
                    Email = Email.Trim(),
                    Password = Password
                };

                await _apiService.RegisterAsync(dto);

                if (Shell.Current is not null)
                {
                    await Shell.Current.GoToAsync("GenrePreferencesPage");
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

        public async Task GoToLoginAsync()
        {
            if (Shell.Current is not null)
            {
                await Shell.Current.GoToAsync("//LoginPage");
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
