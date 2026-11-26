using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;

namespace Port2FA.Client
{
    /// <summary>
    /// Einzelinstanz-Kanal: die erste Instanz lauscht auf einer benannten Pipe (nur fuer den aktuellen Benutzer),
    /// weitere Instanzen schicken ihr "SHOW" oder "IMPORT&lt;TAB&gt;Argument".
    /// </summary>
    internal sealed class InstanceChannel
    {
        private readonly Action<string> _onMessage;
        private volatile bool _stop;

        public InstanceChannel(Action<string> onMessage)
        {
            _onMessage = onMessage;
        }

        private static string PipeName()
        {
            int sid = 0;
            try
            {
                sid = Process.GetCurrentProcess().SessionId;
            }
            catch
            {
            }
            return "Port2FA.Client." + sid.ToString() + "." + Environment.UserName;
        }

        public void StartListening()
        {
            var t = new Thread(ListenLoop)
            {
                IsBackground = true,
                Name = "Port2FA.InstanceChannel"
            };
            t.Start();
        }

        public void StopListening()
        {
            _stop = true;
        }

        private void ListenLoop()
        {
            while (!_stop)
            {
                try
                {
                    var ps = new PipeSecurity();
                    ps.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User, PipeAccessRights.FullControl, AccessControlType.Allow));
                    using (var server = new NamedPipeServerStream(PipeName(), PipeDirection.In, 1, PipeTransmissionMode.Byte,
                                                                  PipeOptions.None, 4096, 4096, ps))
                    {
                        server.WaitForConnection();
                        using (var r = new StreamReader(server, Encoding.UTF8))
                        {
                            string line = r.ReadLine();
                            if (line != null && line.Length < 8192 && !_stop) _onMessage(line);
                        }
                    }
                }
                catch
                {
                    if (!_stop) Thread.Sleep(1000);
                }
            }
        }

        /// <summary>Schickt eine Zeile an die laufende Instanz. False, wenn keine erreichbar ist.</summary>
        public static bool Send(string line)
        {
            try
            {
                using (var c = new NamedPipeClientStream(".", PipeName(), PipeDirection.Out))
                {
                    c.Connect(3000);
                    using (var w = new StreamWriter(c, new UTF8Encoding(false)))
                    {
                        w.WriteLine(line);
                        w.Flush();
                    }
                }
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
