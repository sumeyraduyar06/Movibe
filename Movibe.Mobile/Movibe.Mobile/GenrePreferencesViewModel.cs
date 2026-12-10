using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Movibe.Shared;

namespace Movibe.Mobile
{
    public class AvatarOption : INotifyPropertyChanged
    {
        private bool _isSelected;

        public event PropertyChangedEventHandler? PropertyChanged;

        public string FileName { get; init; } = string.Empty;
        public string Label { get; init; } = string.Empty;

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected == value) return;
                _isSelected = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(BorderColor)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CardBackgroundColor)));
            }
        }

        public Color BorderColor => IsSelected ? Color.FromArgb("#E50914") : Color.FromArgb("#333333");
        public Color CardBackgroundColor => IsSelected ? Color.FromArgb("#2B1618") : Color.FromArgb("#1E1E1E");
    }

    public class SelectableGenreItem : INotifyPropertyChanged
    {
        private bool _isSelected;

        public event PropertyChangedEventHandler? PropertyChanged;

        public int GenreId { get; init; }
        public string Name { get; init; } = string.Empty;

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected == value) return;
                _isSelected = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ChipBackgroundColor)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ChipBorderColor)));
            }
        }

        public Color ChipBackgroundColor => IsSelected ? Color.FromArgb("#E50914") : Color.FromArgb("#1E1E1E");
        public Color ChipBorderColor => IsSelected ? Color.FromArgb("#E50914") : Color.FromArgb("#444444");
    }

    public class GenrePreferencesViewModel : INotifyPropertyChanged
    {
        private readonly ApiService _apiService;

        private string? _selectedAvatar = "avatar1.png";
        private string _errorMessage = string.Empty;
        private bool _isBusy;

        public event PropertyChangedEventHandler? PropertyChanged;

        public GenrePreferencesViewModel(ApiService apiService)
        {
            _apiService = apiService;

            Avatars = new ObservableCollection<AvatarOption>
            {
                new() { FileName = "avatar1.png", Label = "Avatar 1", IsSelected = true },
                new() { FileName = "avatar2.png", Label = "Avatar 2" },
                new() { FileName = "avatar3.png", Label = "Avatar 3" },
                new() { FileName = "avatar4.png", Label = "Avatar 4" },
                new() { FileName = "avatar5.png", Label = "Avatar 5" }
            };

            Genres = new ObservableCollection<SelectableGenreItem>();

            SelectAvatarCommand = new Command<string>(SelectAvatar);
            ToggleGenreCommand = new Command<int>(ToggleGenre);
            SavePreferencesCommand = new Command(async () => await SavePreferencesAsync(), () => !IsBusy);
        }

        public ObservableCollection<AvatarOption> Avatars { get; }
        public ObservableCollection<SelectableGenreItem> Genres { get; }

        public string? SelectedAvatar
        {
            get => _selectedAvatar;
            set => SetProperty(ref _selectedAvatar, value);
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

        public bool IsBusy
        {
            get => _isBusy;
            set
            {
                if (SetProperty(ref _isBusy, value))
                {
                    OnPropertyChanged(nameof(IsNotBusy));
                    ((Command)SavePreferencesCommand).ChangeCanExecute();
                }
            }
        }

        public bool IsNotBusy => !IsBusy;

        public ICommand SelectAvatarCommand { get; }
        public ICommand ToggleGenreCommand { get; }
        public ICommand SavePreferencesCommand { get; }

        public async Task LoadGenresAsync()
        {
            if (IsBusy || Genres.Count > 0)
            {
                return;
            }

            ErrorMessage = string.Empty;

            try
            {
                IsBusy = true;

                var genres = await _apiService.GetGenresAsync();
                Genres.Clear();

                foreach (var genre in genres)
                {
                    Genres.Add(new SelectableGenreItem
                    {
                        GenreId = genre.GenreId,
                        Name = genre.Name,
                        IsSelected = false
                    });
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

        public async Task SavePreferencesAsync()
        {
            if (IsBusy)
            {
                return;
            }

            ErrorMessage = string.Empty;

            var selectedGenreIds = Genres
                .Where(g => g.IsSelected)
                .Select(g => g.GenreId)
                .ToArray();

            if (selectedGenreIds.Length == 0)
            {
                ErrorMessage = "Lütfen en az bir film türü seçin.";
                return;
            }

            try
            {
                IsBusy = true;

                if (!string.IsNullOrWhiteSpace(SelectedAvatar))
                {
                    var currentProfile = await _apiService.GetMyProfileAsync();
                    if (currentProfile is not null)
                    {
                        await _apiService.UpdateMyProfileAsync(new UpdateProfileDto
                        {
                            FullName = currentProfile.FullName,
                            Age = currentProfile.Age,
                            ProfilePhotoUrl = SelectedAvatar
                        });
                    }
                }

                await _apiService.UpdateMyPreferencesAsync(new UpdatePreferencesDto
                {
                    GenreIds = selectedGenreIds
                });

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
