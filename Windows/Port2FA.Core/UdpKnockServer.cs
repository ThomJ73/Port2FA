using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace Port2FA.Core
{
    public class UdpKnockServer
    {
        private readonly KnockProcessor _processor;
        private readonly ILog _log;
        private Socket _sock;
        private Thread _thread;
        private volatile bool _stopping;

        public UdpKnockServer(KnockProcessor processor, ILog log)
        {
            _processor = processor;
            _log = log;
        }

        public int Port => _sock == null ? 0 : ((IPEndPoint)_sock.LocalEndPoint).Port;

        public void Start(int port)
        {
            Stop();
            _stopping = false;
            try
            {
                var s = new Socket(AddressFamily.InterNetworkV6, SocketType.Dgram, ProtocolType.Udp) { DualMode = true };
                s.Bind(new IPEndPoint(IPAddress.IPv6Any, port));
                _sock = s;
            }
            catch (SocketException)
            {
                _sock = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                _sock.Bind(new IPEndPoint(IPAddress.Any, port));
            }
            try
            {
                _sock.IOControl((IOControlCode)unchecked((int)2550136844u), new byte[] { 0, 0, 0, 0 }, null);
            }
            catch { }
            _thread = new Thread(ReceiveLoop) { IsBackground = true, Name = "Port2FA-UDP" };
            _thread.Start();
            _log.Info("Port2FA lauscht auf UDP-Port " + Port + ".");
        }

        public void Stop()
        {
            _stopping = true;
            var s = _sock;
            _sock = null;
            if (s != null)
            {
                try { s.Close(); } catch { }
            }
            if (_thread != null && _thread != Thread.CurrentThread)
                _thread.Join(3000);
            _thread = null;
        }

        private void ReceiveLoop()
        {
            var sock = _sock;
            var buf = new byte[2048];
            while (!_stopping)
            {
                try
                {
                    EndPoint ep = new IPEndPoint(sock.AddressFamily == AddressFamily.InterNetworkV6 ? IPAddress.IPv6Any : IPAddress.Any, 0);
                    int n = sock.ReceiveFrom(buf, ref ep);
                    if (n == Protocol.RequestLength)
                    {
                        var data = new byte[n];
                        Buffer.BlockCopy(buf, 0, data, 0, n);
                        var reply = _processor.Process(data, ((IPEndPoint)ep).Address);
                        if (reply != null) sock.SendTo(reply, ep);
                    }
                }
                catch (SocketException) { if (_stopping) break; }
                catch (ObjectDisposedException) { break; }
                catch (Exception ex)
                {
                    if (_stopping) break;
                    _log.Error("UDP-Empfang: " + ex.Message);
                }
            }
        }
    }
}
