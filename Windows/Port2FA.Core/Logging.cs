using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Port2FA.Core
{
    public interface ILog
    {
        void Info(string message);
        void Warn(string message);
        void Error(string message);
    }

    public class NullLog : ILog
    {
        public void Info(string message) { }
        public void Warn(string message) { }
        public void Error(string message) { }
    }

    public class ConsoleLog : ILog
    {
        public void Info(string message) => Console.WriteLine("{0:HH:mm:ss} INFO  {1}", DateTime.Now, message);
        public void Warn(string message) => Console.WriteLine("{0:HH:mm:ss} WARN  {1}", DateTime.Now, message);
        public void Error(string message) => Console.WriteLine("{0:HH:mm:ss} ERROR {1}", DateTime.Now, message);
    }

    public class ListLog : ILog
    {
        public readonly List<string> Lines = new List<string>();
        public void Info(string message) { lock (Lines) Lines.Add("INFO " + message); }
        public void Warn(string message) { lock (Lines) Lines.Add("WARN " + message); }
        public void Error(string message) { lock (Lines) Lines.Add("ERROR " + message); }
    }

    public class EventLogLog : ILog
    {
        public const string SourceName = "Port2FA";
        public const string LogName = "Port2FA";

        public static void EnsureSource()
        {
            if (!EventLog.SourceExists(SourceName))
                EventLog.CreateEventSource(new EventSourceCreationData(SourceName, LogName));
        }

        private static void Write(string message, EventLogEntryType kind)
        {
            try
            {
                if (message.Length > 30000) message = message.Substring(0, 30000);
                EventLog.WriteEntry(SourceName, message, kind);
            }
            catch { }
        }

        public void Info(string message) => Write(message, EventLogEntryType.Information);
        public void Warn(string message) => Write(message, EventLogEntryType.Warning);
        public void Error(string message) => Write(message, EventLogEntryType.Error);
    }

    public class MultiLog : ILog
    {
        private readonly ILog[] _logs;
        public MultiLog(params ILog[] logs) => _logs = logs;
        public void Info(string message) { foreach (var l in _logs) l.Info(message); }
        public void Warn(string message) { foreach (var l in _logs) l.Warn(message); }
        public void Error(string message) { foreach (var l in _logs) l.Error(message); }
    }
}
