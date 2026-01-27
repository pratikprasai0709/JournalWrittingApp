using System;
using Microsoft.Maui.Storage;

namespace JournalApp.Services
{
    public class JournalSecurityService
    {
        private const string PIN_KEY = "user_pin";
        
        // Event to notify when authentication state changes
        public event Action OnAuthenticationStateChanged;

        public bool IsPinEnabled => Preferences.ContainsKey(PIN_KEY);
        
        // If PIN is enabled, we start locked. Otherwise, we are authenticated.
        public bool IsAuthenticated { get; private set; }

        public JournalSecurityService()
        {
            // If no PIN is set, valid by default. If PIN is set, invalid until unlocked.
            IsAuthenticated = !IsPinEnabled;
        }

        public void SetPin(string pin)
        {
            if (string.IsNullOrWhiteSpace(pin))
                return;

            Preferences.Set(PIN_KEY, pin);
            IsAuthenticated = true; // Auto-auth when setting for the first time
            NotifyStateChanged();
        }

        public bool CheckPin(string pin)
        {
            if (!IsPinEnabled)
            {
                IsAuthenticated = true;
                NotifyStateChanged();
                return true;
            }

            var storedPin = Preferences.Get(PIN_KEY, string.Empty);
            if (storedPin == pin)
            {
                IsAuthenticated = true;
                NotifyStateChanged();
                return true;
            }

            return false;
        }

        public void RemovePin()
        {
            Preferences.Remove(PIN_KEY);
            IsAuthenticated = true;
            NotifyStateChanged();
        }

        public void Lock()
        {
            if (IsPinEnabled)
            {
                IsAuthenticated = false;
                NotifyStateChanged();
            }
        }
        
        private void NotifyStateChanged() => OnAuthenticationStateChanged?.Invoke();
    }
}
