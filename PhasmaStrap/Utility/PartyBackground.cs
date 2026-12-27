namespace PhasmaStrap.Utility
{
    public static class PartyBackground
    {
        private const string LOG_IDENT = "PartyBackground";
        public const string MutexName = @"Local\PhasmaStrapParty";

        public static bool Wanted => App.Settings.Prop.PartyEnabled && App.Settings.Prop.PartyBackgroundEnabled;

        public static bool Running => _mutex is not null;

        public static bool OwnsPartyHere()
        {
            if (_mutex is not null)
                return true;

            try
            {
                if (Mutex.TryOpenExisting(MutexName, out Mutex? existing))
                {
                    existing.Dispose();
                    return false;
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine(LOG_IDENT, $"Could not check for the party watcher: {ex.Message}");
            }

            return true;
        }

        private static Mutex? _mutex;

        public static void Sync()
        {
            if (!Wanted)
            {
                Stop();
                return;
            }

            if (Running)
                return;

            var mutex = new Mutex(false, MutexName, out bool createdNew);

            if (!createdNew)
            {
                mutex.Dispose();
                return;
            }

            _mutex = mutex;
            App.Logger.WriteLine(LOG_IDENT, "Listening for the party in the background");
            PartyService.Start();
        }

        public static void Stop()
        {
            if (!Running)
                return;

            App.Logger.WriteLine(LOG_IDENT, "No longer listening for the party");
            PartyService.Stop();
            _mutex?.Dispose();
            _mutex = null;
        }
    }
}
