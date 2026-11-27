using System;
using System.Net;
using System.Net.Sockets;

namespace Port2FA.Core
{
    public enum KnockOutcome
    {
        Ok,
        NewSecret,
        ClockSkew,
        Disabled,
        NoReply,
        Error
    }

    public sealed class KnockResult
    {
        public KnockOutcome Outcome;
        public byte[] NewSecret;
        public long ServerTime;
        public string Message = "";
    }

    public static class KnockClient
    {
        public static KnockResult Knock(string host, int port, uint leaseId, byte[] secret, int timeoutMs = 3000, int attempts = 3)
        {
            var res = new KnockResult { Outcome = KnockOutcome.NoReply, Message = I18n.T("No reply from server.", "Keine Antwort vom Server.") };
            IPAddress addr = null;
            try
            {
                var all = Dns.GetHostAddresses(host);
                foreach (var a in all)
                {
                    if (a.AddressFamily == AddressFamily.InterNetwork) { addr = a; break; }
                }
                if (addr == null && all.Length > 0) addr = all[0];
            }
            catch (Exception ex)
            {
                res.Outcome = KnockOutcome.Error;
                res.Message = I18n.T("Cannot resolve host: ", "Servername nicht auflösbar: ") + ex.Message;
                return res;
            }
            if (addr == null)
            {
                res.Outcome = KnockOutcome.Error;
                res.Message = I18n.T("Cannot resolve host.", "Servername nicht auflösbar.");
                return res;
            }

            for (int attempt = 1; attempt <= attempts; attempt++)
            {
                var nonce = Protocol.NewNonce();
                var pkt = Protocol.BuildRequest(leaseId, secret, Protocol.UnixSeconds(DateTime.UtcNow), nonce);
                using (var s = new Socket(addr.AddressFamily, SocketType.Dgram, ProtocolType.Udp))
                {
                    s.ReceiveTimeout = timeoutMs;
                    try
                    {
                        s.SendTo(pkt, new IPEndPoint(addr, port));
                        var buf = new byte[2048];
                        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
                        while (DateTime.UtcNow < deadline)
                        {
                            EndPoint ep = new IPEndPoint(addr.AddressFamily == AddressFamily.InterNetworkV6 ? IPAddress.IPv6Any : IPAddress.Any, 0);
                            int n = s.ReceiveFrom(buf, ref ep);
                            var data = new byte[n];
                            Buffer.BlockCopy(buf, 0, data, 0, n);
                            if (Protocol.TryParseResponse(data, secret, nonce, out var resp))
                            {
                                res.ServerTime = resp.ServerTime;
                                switch (resp.Status)
                                {
                                    case ResponseStatus.Ok:
                                        res.Outcome = KnockOutcome.Ok;
                                        res.Message = I18n.T("Unlocked (unchanged).", "Freigeschaltet (unverändert).");
                                        break;
                                    case ResponseStatus.NewSecret:
                                        res.Outcome = KnockOutcome.NewSecret;
                                        res.NewSecret = resp.NewSecret;
                                        res.Message = I18n.T("Unlocked, received new key.", "Freigeschaltet, neuer Schlüssel erhalten.");
                                        break;
                                    case ResponseStatus.ClockSkew:
                                        res.Outcome = KnockOutcome.ClockSkew;
                                        res.Message = I18n.T("This device's clock differs too much from the server.", "Die Uhrzeit dieses Geräts weicht zu stark vom Server ab.");
                                        break;
                                    case ResponseStatus.Disabled:
                                        res.Outcome = KnockOutcome.Disabled;
                                        res.Message = I18n.T("This access is disabled.", "Dieser Zugang ist deaktiviert.");
                                        break;
                                }
                                return res;
                            }
                        }
                    }
                    catch (SocketException ex)
                    {
                        if (ex.SocketErrorCode != SocketError.TimedOut && ex.SocketErrorCode != SocketError.ConnectionReset)
                        {
                            res.Outcome = KnockOutcome.Error;
                            res.Message = "Netzwerkfehler: " + ex.Message;
                        }
                    }
                }
            }
            return res;
        }
    }
}
