using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Movibe.Shared;

namespace Movibe.Mobile
{
    public class ProfileViewModel : INotifyPropertyChanged
    {
        private readonly ApiService _apiService;

        private string _username = string.Empty;
        private string _rawUsername = string.Empty;
        private string _email = string.Empty;
        private string _fullName = string.Empty;
        private string _ageText = string.Empty;
        private string? _selectedAvatar;
        private string _statusMessage = string.Empty;
        private string _errorMessage = string.Empty;
        private bool _isEditingProfile;
        private bool _isEditingGenres;
        private bool _isBusy;

        public event PropertyChangedEventHandler? PropertyChanged;

        public ProfileViewModel(ApiService apiService)
        {
            _apiService = apiService;

            Avatars = new ObservableCollection<AvatarOption>
            {
                new() { FileName = "avatar1.png", Label = "Avatar 1" },
                new() { FileName = "avatar2.png", Label = "Avatar 2" },
                new() { FileName = "avatar3.png", Label = "Avatar 3" },
                new() { FileName = "avatar4.png", Label = "Avatar 4" },
                new() { FileName = "avatar5.png", Label = "Avatar 5" }
            };

            Genres = new ObservableCollection<SelectableGenreItem>();
            SelectedGenres = new ObservableCollection<SelectableGenreItem>();

            SelectAvatarCommand = new Command<string>(SelectAvatar);
            ToggleGenreCommand = new Command<int>(ToggleGenre);
            ToggleEditProfileCommand = new Command(() => IsEditingProfile = !IsEditingProfile);
            ToggleEditGenresCommand = new Command(() => IsEditingGenres = !IsEditingGenres);
            SaveProfileCommand = new Command(async () => await SaveProfileAsync(), () => !IsBusy);
            SavePreferencesCommand = new Command(async () => await SavePreferencesAsync(), () => !IsBusy);
            LogoutCommand = new Command(async () => await LogoutAsync(), () => !IsBusy);
        }

        public ObservableCollection<AvatarOption> Avatars { get; }
        public ObservableCollection<SelectableGenreItem> Genres { get; }
        public ObservableCollection<SelectableGenreItem> SelectedGenres { get; }

        public string Username
        {
            get => _username;
            set => SetProperty(ref _username, value);
        }

        public string RawUsername
        {
            get => _rawUsername;
            set => SetProperty(ref _rawUsername, value);
        }

        public string Email
        {
            get => _email;
            set => SetProperty(ref _email, value);
        }

        public string FullName
        {
            get => _fullName;
            set => SetProperty(ref _fullName, value);
        }

        public string AgeText
        {
            get => _ageText;
            set
            {
                if (SetProperty(ref _ageText, value))
                {
                    OnPropertyChanged(nameof(ProfileSubtitle));
                }
            }
        }

        public string ProfileSubtitle => string.IsNullOrWhiteSpace(AgeText)
            ? Username
            : $"{Username}  ·  {AgeText} yaş";

        public string? SelectedAvatar
        {
            get => _selectedAvatar;
            set => SetProperty(ref _selectedAvatar, value);
        }

        public bool IsEditingProfile
        {
            get => _isEditingProfile;
            set
            {
                if (SetProperty(ref _isEditingProfile, value))
                {
                    OnPropertyChanged(nameof(EditProfileButtonText));
                }
            }
        }

        public string EditProfileButtonText => IsEditingProfile ? "Kapat" : "Düzenle";

        public bool IsEditingGenres
        {
            get => _isEditingGenres;
            set
            {
                if (SetProperty(ref _isEditingGenres, value))
                {
                    OnPropertyChanged(nameof(EditGenresButtonText));
                    OnPropertyChanged(nameof(IsNotEditingGenres));
                }
            }
        }

        public bool IsNotEditingGenres => !IsEditingGenres;

        public string EditGenresButtonText => IsEditingGenres ? "Kapat" : "Düzenle";

        public bool HasNoSelectedGenres => SelectedGenres.Count == 0;

        public string StatusMessage
        {
            get => _statusMessage;
            set
            {
                if (SetProperty(ref _statusMessage, value))
                {
                    OnPropertyChanged(nameof(HasStatus));
                }
            }
        }

        public bool HasStatus => !string.IsNullOrWhiteSpace(StatusMessage);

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

        public bool IsBusy
        {
            get => _isBusy;
            set
            {
                if (SetProperty(ref _isBusy, value))
                {
                    OnPropertyChanged(nameof(IsNotBusy));
                    ((Command)SaveProfileCommand).ChangeCanExecute();
                    ((Command)SavePreferencesCommand).ChangeCanExecute();
                    ((Command)LogoutCommand).ChangeCanExecute();
                }
            }
        }

        public bool IsNotBusy => !IsBusy;

        public ICommand SelectAvatarCommand { get; }
        public ICommand ToggleGenreCommand { get; }
        public ICommand ToggleEditProfileCommand { get; }
        public ICommand ToggleEditGenresCommand { get; }
        public ICommand SaveProfileCommand { get; }
        public ICommand SavePreferencesCommand { get; }
        public ICommand LogoutCommand { get; }

        public async Task LoadProfileAsync()
        {
            if (IsBusy)
            {
                return;
            }

            ErrorMessage = string.Empty;
            StatusMessage = string.Empty;

            try
            {
                IsBusy = true;

                var profile = await _apiService.GetMyProfileAsync();
                if (profile is not null)
                {
                    RawUsername = profile.Username;
                    Username = "@" + profile.Username;
                    Email = profile.Email;
                    FullName = profile.FullName;
                    AgeText = profile.Age.ToString();
                    OnPropertyChanged(nameof(ProfileSubtitle));

                    if (!string.IsNullOrWhiteSpace(profile.ProfilePhotoUrl))
                    {
                        SelectAvatar(profile.ProfilePhotoUrl);
                    }
                }

                var savedGenreIds = await _apiService.GetMyPreferencesAsync();
                var savedSet = new HashSet<int>(savedGenreIds);

                var allGenres = await _apiService.GetGenresAsync();
                Genres.Clear();

                foreach (var genre in allGenres)
                {
                    Genres.Add(new SelectableGenreItem
                    {
                        GenreId = genre.GenreId,
                        Name = genre.Name,
                        IsSelected = savedSet.Contains(genre.GenreId)
                    });
                }

                RefreshSelectedGenres();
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

        public void SelectAvatar(string avatarFileName)
        {
            if (string.IsNullOrWhiteSpace(avatarFileName))
            {
                return;
            }

            SelectedAvatar = avatarFileName;

            foreach (var avatar in Avatars)
            {
                avatar.IsSelected = string.Equals(avatar.FileName, avatarFileName, StringComparison.OrdinalIgnoreCase);
            }
        }

        public void ToggleGenre(int genreId)
        {
            var item = Genres.FirstOrDefault(g => g.GenreId == genreId);
            if (item is not null)
            {
                item.IsSelected = !item.IsSelected;
            }
        }

        public async Task SaveProfileAsync()
        {
            if (IsBusy)
            {
                return;
            }

            ErrorMessage = string.Empty;
            StatusMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(FullName))
            {
                ErrorMessage = "Ad soyad boş bırakılamaz.";
                return;
            }

            if (!int.TryParse(AgeText.Trim(), out var age) || age < 1 || age > 120)
            {
                ErrorMessage = "Lütfen 1 ile 120 arasında geçerli bir yaş girin.";
                return;
            }

            try
            {
                IsBusy = true;

                await _apiService.UpdateMyProfileAsync(new UpdateProfileDto
                {
                    FullName = FullName.Trim(),
                    Age = age,
                    ProfilePhotoUrl = SelectedAvatar
                });

                IsEditingProfile = false;
                StatusMessage = "Profil bilgilerin güncellendi.";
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

        public async Task SavePreferencesAsync()
        {
            if (IsBusy)
            {
                return;
            }

            ErrorMessage = string.Empty;
            StatusMessage = string.Empty;

            var selectedGenreIds = Genres
                .Where(g => g.IsSelected)
                .Select(g => g.GenreId)
                .ToArray();

            try
            {
                IsBusy = true;

                await _apiService.UpdateMyPreferencesAsync(new UpdatePreferencesDto
                {
                    GenreIds = selectedGenreIds
                });

                RefreshSelectedGenres();
                IsEditingGenres = false;
                StatusMessage = "Tür tercihlerin güncellendi.";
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

        public async Task LogoutAsync()
        {
            _apiService.ClearToken();

            if (Shell.Current is not null)
            {
                await Shell.Current.GoToAsync("//LoginPage");
            }
        }

        private void RefreshSelectedGenres()
        {
            SelectedGenres.Clear();
            foreach (var genre in Genres.Where(g => g.IsSelected))
            {
                SelectedGenres.Add(genre);
            }

            OnPropertyChanged(nameof(HasNoSelectedGenres));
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
