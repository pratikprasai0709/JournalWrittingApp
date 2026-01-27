using Microsoft.Maui.Storage;
using System;

namespace JournalApp.Services
{
    public class JournalThemeService
    {
        public event Action OnChange;

        // Default to "light-theme" if nothing saved
        private const string ThemeKey = "selected_theme";
        
        public string CurrentTheme { get; private set; } = "light-theme";

        public JournalThemeService()
        {
            // Load saved theme
            CurrentTheme = Preferences.Get(ThemeKey, "light-theme");
        }

        public void SetTheme(string themeName)
        {
            if (CurrentTheme != themeName)
            {
                CurrentTheme = themeName;
                Preferences.Set(ThemeKey, themeName);
                NotifyStateChanged();
            }
        }

        private void NotifyStateChanged() => OnChange?.Invoke();
    }
}
