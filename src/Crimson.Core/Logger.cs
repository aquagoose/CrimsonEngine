using System.Runtime.CompilerServices;
using System.Text;

namespace Crimson.Core;

/// <summary>
/// Log events and messages to the <see cref="Console"/>. and an optional file.
/// </summary>
public static class Logger
{
    /// <summary>
    /// Invoked whenever a new message is logged.
    /// </summary>
    public static event OnMessageLogged MessageLogged;
    
    private static StringBuilder _sb;

    /// <summary>
    /// Enable logging to the <see cref="Console"/>. When compiling with DEBUG, this is enabled by default.
    /// </summary>
    public static bool LogToConsole
    {
        get => field;
        set
        {
            // do not enable/disable more than once.
            // doing so can result in errors or strange behaviour (such as double logs)
            if (value == field)
                return;

            field = value;

            if (field)
                MessageLogged += LogMessageToConsole;
            else
                MessageLogged -= LogMessageToConsole;
        }
    }

    private static void LogMessageToConsole(string message, Severity severity, DateTime time)
    {
        string ansiColor = severity switch
        {
            Severity.Trace =>   "90", // gray
            Severity.Debug =>   "0", // default terminal color
            Severity.Info =>    "96", // cyan
            Severity.Warning => "93", // yellow
            Severity.Error =>   "91", // red
            Severity.Fatal =>   "31", // dark red
            _ => throw new ArgumentOutOfRangeException(nameof(severity), severity, null)
        };
        
        Console.WriteLine($"\e[{ansiColor}m{message}\e[0m");
    }

    static Logger()
    {
        MessageLogged = delegate { };
        _sb = new StringBuilder();
#if DEBUG
        LogToConsole = true;
#endif
    }
    
    /// <summary>
    /// Log a message.
    /// </summary>
    /// <param name="severity">The message's <see cref="Severity"/>.</param>
    /// <param name="message">The message to log.</param>
    /// <param name="line">The line number at which this method was called.</param>
    /// <param name="path">The source file at which this method was called.</param>
    public static void Log(Severity severity, string message, [CallerLineNumber] int line = 0, [CallerFilePath] string path = "")
    {
        _sb.Clear();

        DateTime time = DateTime.Now;
        string fileName = Path.GetFileName(path);
        
        _sb.Append(time.ToString("yyyy-MM-dd HH:mm:ss.fff "));
        _sb.Append(severity switch
        {
            Severity.Trace =>   "[Trace] ",
            Severity.Debug =>   "[Debug] ",
            Severity.Info =>    "[Info]  ",
            Severity.Warning => "[Warn]  ",
            Severity.Error =>   "[Error] ",
            Severity.Fatal =>   "[FATAL] ",
            _ => throw new ArgumentOutOfRangeException(nameof(severity), severity, null)
        });
        
        _sb.Append('(');
        _sb.Append(fileName);
        _sb.Append(':');
        _sb.Append(line);
        _sb.Append(')');
        _sb.Append(' ');

        _sb.Append(message);

        MessageLogged(_sb.ToString(), severity, time);
    }

    /// <summary>
    /// Log a <see cref="Severity.Trace"/> message.
    /// </summary>
    /// <param name="message">The message to log.</param>
    /// <param name="line">The line number at which this method was called.</param>
    /// <param name="path">The source file at which this method was called.</param>
    public static void Trace(string message, [CallerLineNumber] int line = 0, [CallerFilePath] string path = "")
        => Log(Severity.Trace, message, line, path);
    
    /// <summary>
    /// Log a <see cref="Severity.Debug"/> message.
    /// </summary>
    /// <param name="message">The message to log.</param>
    /// <param name="line">The line number at which this method was called.</param>
    /// <param name="path">The source file at which this method was called.</param>
    public static void Debug(string message, [CallerLineNumber] int line = 0, [CallerFilePath] string path = "")
        => Log(Severity.Debug, message, line, path);
    
    /// <summary>
    /// Log a <see cref="Severity.Info"/> message.
    /// </summary>
    /// <param name="message">The message to log.</param>
    /// <param name="line">The line number at which this method was called.</param>
    /// <param name="path">The source file at which this method was called.</param>
    public static void Info(string message, [CallerLineNumber] int line = 0, [CallerFilePath] string path = "")
        => Log(Severity.Info, message, line, path);
    
    /// <summary>
    /// Log a <see cref="Severity.Warning"/> message.
    /// </summary>
    /// <param name="message">The message to log.</param>
    /// <param name="line">The line number at which this method was called.</param>
    /// <param name="path">The source file at which this method was called.</param>
    public static void Warn(string message, [CallerLineNumber] int line = 0, [CallerFilePath] string path = "")
        => Log(Severity.Warning, message, line, path);
    
    /// <summary>
    /// Log a <see cref="Severity.Error"/> message.
    /// </summary>
    /// <param name="message">The message to log.</param>
    /// <param name="line">The line number at which this method was called.</param>
    /// <param name="path">The source file at which this method was called.</param>
    public static void Error(string message, [CallerLineNumber] int line = 0, [CallerFilePath] string path = "")
        => Log(Severity.Error, message, line, path);
    
    /// <summary>
    /// Log a <see cref="Severity.Fatal"/> message.
    /// </summary>
    /// <param name="message">The message to log.</param>
    /// <param name="line">The line number at which this method was called.</param>
    /// <param name="path">The source file at which this method was called.</param>
    public static void Fatal(string message, [CallerLineNumber] int line = 0, [CallerFilePath] string path = "")
        => Log(Severity.Fatal, message, line, path);
    
    /// <summary>
    /// Defines various severities of log message.
    /// </summary>
    public enum Severity
    {
        /// <summary>
        /// Verbose messages tracing exact code paths. These are typically removed in release builds.
        /// </summary>
        Trace,
        
        /// <summary>
        /// Debug information and messages.
        /// </summary>
        Debug,
        
        /// <summary>
        /// Useful information.
        /// </summary>
        Info,
        
        /// <summary>
        /// Something unexpected or incorrect happened, but it was handled.
        /// </summary>
        Warning,
        
        /// <summary>
        /// An error has occurred, but program execution may continue.
        /// </summary>
        Error,
        
        /// <summary>
        /// An unrecoverable error has occurred and the program must terminate.
        /// </summary>
        Fatal
    }

    /// <summary>
    /// Delegate for message logging events.
    /// </summary>
    /// <param name="message">The fully-formatted log message.</param>
    /// <param name="severity">The message's <see cref="Severity"/>.</param>
    /// <param name="time">The time at which the message was logged.</param>
    public delegate void OnMessageLogged(string message, Severity severity, DateTime time);
}