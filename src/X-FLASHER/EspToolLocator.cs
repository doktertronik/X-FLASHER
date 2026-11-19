namespace XFlasher
{
    public sealed class EspToolCommand
    {
        public string Executable { get; }
        public string InitialArguments { get; }
        public bool RequiresExecutablePrefix { get; }

        public EspToolCommand(string executable, string initialArguments = "", bool requiresExecutablePrefix = true)
        {
            Executable = executable;
            InitialArguments = initialArguments;
            RequiresExecutablePrefix = requiresExecutablePrefix;
        }
    }

    public static class EspToolLocator
    {
        public static EspToolCommand? Find()
        {
            foreach (var name in new[] { "esptool.exe", "esptool.py", "esptool" })
            {
                var path = FindOnPath(name);
                if (path is not null)
                    return new EspToolCommand(path);
            }

            var bundled = Path.Combine(AppContext.BaseDirectory, "esptool.exe");
            if (File.Exists(bundled))
                return new EspToolCommand(bundled);

            return null;
        }

        private static string? FindOnPath(string fileName)
        {
            var paths = Environment.GetEnvironmentVariable("PATH")?.Split(Path.PathSeparator) ?? Array.Empty<string>();
            foreach (var directory in paths)
            {
                try
                {
                    var candidate = Path.Combine(directory.Trim(), fileName);
                    if (File.Exists(candidate)) return candidate;
                }
                catch { }
            }
            return null;
        }
    }
}
