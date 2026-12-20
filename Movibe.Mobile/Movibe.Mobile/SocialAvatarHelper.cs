using System.Collections.Concurrent;
using System.Globalization;

namespace Movibe.Mobile
{
    public static class SocialAvatarHelper //ProfilePhotoUrl boş veya görsel henüz pakette yoksa baş harfli yedek avatar üretir
    {
        private static readonly CultureInfo TurkishCulture = CultureInfo.GetCultureInfo("tr-TR");

        //koyu-mor Movibe temasına (#100E14 / #211C28) uyumlu avatar arka plan renkleri
        private static readonly Color[] AvatarPalette =
        [
            Color.FromArgb("#6D4AFF"),
            Color.FromArgb("#8B5CF6"),
            Color.FromArgb("#7C3AED"),
            Color.FromArgb("#9333EA"),
            Color.FromArgb("#4F46E5"),
            Color.FromArgb("#5B21B6"),
            Color.FromArgb("#6366F1"),
            Color.FromArgb("#A855F7")
        ];

        private static readonly ConcurrentDictionary<string, bool> BundledAvatarCache =
            new(StringComparer.OrdinalIgnoreCase);

        public static string GetInitials(string? fullName, string? username)
        {
            if (!string.IsNullOrWhiteSpace(fullName))
            {
                var parts = fullName.Trim()
                    .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

                if (parts.Length >= 2)
                {
                    var first = parts[0][0].ToString().ToUpper(TurkishCulture);
                    var last = parts[^1][0].ToString().ToUpper(TurkishCulture);
                    return string.Concat(first, last);
                }

                if (parts.Length == 1 && parts[0].Length > 0)
                {
                    return parts[0][0].ToString().ToUpper(TurkishCulture);
                }
            }

            if (!string.IsNullOrWhiteSpace(username))
            {
                return username.Trim()[0].ToString().ToUpper(TurkishCulture);
            }

            return "?";
        }

        public static Color GetAvatarColor(string? seed)
        {
            if (string.IsNullOrWhiteSpace(seed))
            {
                return AvatarPalette[0];
            }

            //oturumlar arasında aynı kullanıcıya her zaman aynı rengi üreten deterministik hash
            unchecked
            {
                uint hash = 2166136261;
                foreach (var ch in seed.Trim().ToLowerInvariant())
                {
                    hash ^= ch;
                    hash *= 16777619;
                }

                return AvatarPalette[(int)(hash % (uint)AvatarPalette.Length)];
            }
        }

        public static async Task<bool> HasBundledAvatarAsync(string? profilePhotoUrl)
        {
            if (string.IsNullOrWhiteSpace(profilePhotoUrl))
            {
                return false;
            }

            var fileName = profilePhotoUrl.Trim();

            //uzak URL değilse uygulama paketinde / drawable kaynaklarında gerçek dosya var mı kontrol et
            if (Uri.TryCreate(fileName, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            {
                return true;
            }

            if (BundledAvatarCache.TryGetValue(fileName, out var cached))
            {
                return cached;
            }

            var exists = await CheckLocalBundleAsync(fileName);
            BundledAvatarCache[fileName] = exists;
            return exists;
        }

        private static async Task<bool> CheckLocalBundleAsync(string fileName)
        {
            try
            {
#if ANDROID
                var context = Android.App.Application.Context;
                var resourceName = Path.GetFileNameWithoutExtension(fileName).ToLowerInvariant();
                if (context?.Resources is not null && !string.IsNullOrWhiteSpace(resourceName))
                {
                    var resourceId = context.Resources.GetIdentifier(resourceName, "drawable", context.PackageName);
                    if (resourceId != 0)
                    {
                        return true;
                    }
                }
#endif
                return await FileSystem.Current.AppPackageFileExistsAsync(fileName);
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
