namespace PhasmaStrap
{
    public class Logger
    {
        private readonly object _writeLock = new();
        private FileStream? _filestream;

        public readonly List<string> History = new();
        public bool Initialized = false;
        public bool NoWriteMode = false;
        public string? FileLocation;

        private int _errorCount;

        public int ErrorCount => Volatile.Read(ref _errorCount);

        public event EventHandler? ProblemsChanged;

        public void ClearProblems()
        {
            Interlocked.Exchange(ref _errorCount, 0);
            ProblemsChanged?.Invoke(this, EventArgs.Empty);
        }

        public string AsDocument
        {
            get
            {
                lock (History)
                    return String.Join('\n', History);
            }
        }

        public void Initialize(bool useTempDir = false)
        {
            const string LOG_IDENT = "Logger::Initialize";

            string directory = useTempDir ? Path.Combine(Paths.TempLogs) : Path.Combine(Paths.Base, "Logs");
            string timestamp = DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss'Z'");

            string filename = $"{App.ProjectName}_{timestamp}_{Environment.ProcessId}.log";
            string location = Path.Combine(directory, filename);

            WriteLine(LOG_IDENT, $"Initializing at {location}");

            if (Initialized)
            {
                WriteLine(LOG_IDENT, "Failed to initialize because logger is already initialized");
                return;
            }

            Directory.CreateDirectory(directory);

            if (File.Exists(location))
            {
                WriteLine(LOG_IDENT, "Failed to initialize because log file already exists");
                return;
            }

            try
            {
                _filestream = File.Open(location, FileMode.Create, FileAccess.Write, FileShare.Read);
            }
            catch (IOException)
            {
                WriteLine(LOG_IDENT, "Failed to initialize because log file already exists");
                return;
            }
            catch (UnauthorizedAccessException)
            {
                if (NoWriteMode)
                    return;

                WriteLine(LOG_IDENT, $"Failed to initialize because PhasmaStrap cannot write to {directory}");

                Frontend.ShowMessageBox(
                    String.Format(Strings.Logger_NoWriteMode, directory),
                    System.Windows.MessageBoxImage.Warning,
                    System.Windows.MessageBoxButton.OK
                );

                NoWriteMode = true;

                return;
            }

            Initialized = true;

            string earlier;

            lock (History)
                earlier = string.Join("\r\n", History);

            if (earlier.Length > 0)
                WriteToLog(earlier);

            WriteLine(LOG_IDENT, "Finished initializing!");

            FileLocation = location;

            if (Paths.Initialized && Directory.Exists(Paths.Logs))
            {
                const int maxLogs = 15;
                FileInfo[] logs = new DirectoryInfo(Paths.Logs).GetFiles();

                if (logs.Length <= maxLogs)
                    return;

                foreach (FileInfo log in logs.OrderByDescending(log => log.LastWriteTimeUtc).Skip(maxLogs))
                {
                    WriteLine(LOG_IDENT, $"Cleaning up old log file '{log.Name}'");

                    try
                    {
                       log.Delete();
                    }
                    catch (Exception ex)
                    {
                        WriteLine(LOG_IDENT, "Failed to delete log!");
                        WriteException(LOG_IDENT, ex);
                    }
                }
            }
        }

        private void WriteLine(string message)
        {
            string timestamp = DateTime.UtcNow.ToString("s") + "Z";
            string outcon = $"{timestamp} {message}";
            string outlog = outcon.Replace(Paths.UserProfile, "%UserProfile%", StringComparison.InvariantCultureIgnoreCase);

            Debug.WriteLine(outcon);
            WriteToLog(outlog);

            lock (History)
            {
                History.Add(outlog);

                if (History.Count > 6000)
                    History.RemoveRange(0, History.Count - 5000);
            }
        }

        public void WriteLine(string identifier, string message) => WriteLine($"[{identifier}] {message}");

        public void WriteException(string identifier, Exception ex)
        {
            Thread.CurrentThread.CurrentUICulture = CultureInfo.InvariantCulture;

            string hresult = "0x" + ex.HResult.ToString("X8");

            WriteLine($"[{identifier}] ({hresult}) {ex}");

            Interlocked.Increment(ref _errorCount);
            ProblemsChanged?.Invoke(this, EventArgs.Empty);

            Thread.CurrentThread.CurrentUICulture = Locale.CurrentCulture;
        }

        private void WriteToLog(string message)
        {
            if (!Initialized)
                return;

            lock (_writeLock)
            {
                try
                {
                    _filestream!.Write(Encoding.UTF8.GetBytes($"{message}\r\n"));
                    _filestream.Flush();
                }
                catch (Exception)
                {
                }
            }
        }
    }
}
