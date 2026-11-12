namespace TentmanStudios.DevConsole {
    /// <summary>
    /// Lowest log severity that opens the console by itself. Ordered most severe first after Never,
    /// so a message opens the console when its level is at or before the setting.
    /// </summary>
    public enum OpenOnLogLevel {
        Never,
        Exception,
        Error,
        Warning
    }
}
