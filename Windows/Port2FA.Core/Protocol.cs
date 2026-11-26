using System;
using System.Security.Cryptography;
using System.Text;

namespace Port2FA.Core
{
    public enum ResponseStatus : byte
    {
        Ok = 0,
        NewSecret = 1,
        ClockSkew = 2,
        Disabled = 3
    }

    public sealed class KnockRequest
    {
        public uint LeaseId;
        public long Timestamp;
        public byte[] Nonce;
    }

    public sealed class KnockResponse
    {
        public ResponseStatus Status;
        public long ServerTime;
        /// <summary>Nur bei Status NewSecret gesetzt (bereits entschlüsselt).</summary>
        public byte[] NewSecret;
    }

    /// <summary>Port2FA v2 Paketformat, siehe docs/PROTOCOL.md.</summary>
    public static class Protocol
    {
        public const byte Version = 0xA2;
        public const int SecretLength = 32;
        public const int NonceLength = 16;
        public const int TagLength = 32;
        public const int RequestLength = 62;
        public const int RequestHeadLength = 30;
        public const long MaxClockSkewSeconds = 120;
        public const byte KnockType = 1;
        public const int DefaultServicePort = 3390;

        private const string LabelRequest = "P2FA2-REQ";
        private const string LabelResponse = "P2FA2-RSP";
        private const string LabelStream = "P2FA2-ENC";

        public static byte[] RandomBytes(int count)
        {
            var b = new byte[count];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(b);
            }
            return b;
        }

        public static byte[] NewSecret() => RandomBytes(SecretLength);
        public static byte[] NewNonce() => RandomBytes(NonceLength);

        public static byte[] Hmac(byte[] key, string label, byte[] data, int offset, int count)
        {
            var lb = Encoding.ASCII.GetBytes(label);
            var buf = new byte[lb.Length + count];
            Buffer.BlockCopy(lb, 0, buf, 0, lb.Length);
            Buffer.BlockCopy(data, offset, buf, lb.Length, count);
            using (var h = new HMACSHA256(key))
            {
                return h.ComputeHash(buf);
            }
        }

        public static bool ConstantTimeEquals(byte[] a, int aOff, byte[] b, int bOff, int count)
        {
            int diff = 0;
            for (int i = 0; i < count; i++)
                diff |= a[aOff + i] ^ b[bOff + i];
            return diff == 0;
        }

        private static void PutUInt32(byte[] buf, int off, uint v)
        {
            buf[off] = (byte)((v >> 24) & 0xFFu);
            buf[off + 1] = (byte)((v >> 16) & 0xFFu);
            buf[off + 2] = (byte)((v >> 8) & 0xFFu);
            buf[off + 3] = (byte)(v & 0xFFu);
        }

        private static uint GetUInt32(byte[] buf, int off) =>
            ((uint)buf[off] << 24) | ((uint)buf[off + 1] << 16) | ((uint)buf[off + 2] << 8) | buf[off + 3];

        private static void PutInt64(byte[] buf, int off, long v)
        {
            for (int i = 0; i < 8; i++)
                buf[off + i] = (byte)((v >> (56 - 8 * i)) & 0xFFL);
        }

        private static long GetInt64(byte[] buf, int off)
        {
            long r = 0;
            for (int i = 0; i < 8; i++)
                r = (r << 8) | buf[off + i];
            return r;
        }

        public static string ToHex(byte[] b)
        {
            var sb = new StringBuilder(b.Length * 2);
            foreach (byte x in b)
                sb.Append(x.ToString("x2"));
            return sb.ToString();
        }

        public static byte[] FromHex(string s)
        {
            var b = new byte[s.Length / 2];
            for (int i = 0; i < b.Length; i++)
                b[i] = Convert.ToByte(s.Substring(i * 2, 2), 16);
            return b;
        }

        public static byte[] BuildRequest(uint leaseId, byte[] secret, long timestamp, byte[] nonce)
        {
            if (secret == null || secret.Length != SecretLength) throw new ArgumentException("secret");
            if (nonce == null || nonce.Length != NonceLength) throw new ArgumentException("nonce");
            var p = new byte[RequestLength];
            p[0] = Version;
            PutUInt32(p, 1, leaseId);
            PutInt64(p, 5, timestamp);
            Buffer.BlockCopy(nonce, 0, p, 13, NonceLength);
            p[29] = KnockType;
            var tag = Hmac(secret, LabelRequest, p, 0, RequestHeadLength);
            Buffer.BlockCopy(tag, 0, p, RequestHeadLength, TagLength);
            return p;
        }

        public static bool HasRequestShape(byte[] data) =>
            data != null && data.Length == RequestLength && data[0] == Version && data[29] == KnockType;

        public static uint PeekLeaseId(byte[] data) => GetUInt32(data, 1);

        public static bool VerifyRequest(byte[] data, byte[] secret, out KnockRequest req)
        {
            req = null;
            if (!HasRequestShape(data) || secret == null || secret.Length != SecretLength) return false;
            var expected = Hmac(secret, LabelRequest, data, 0, RequestHeadLength);
            if (!ConstantTimeEquals(expected, 0, data, RequestHeadLength, TagLength)) return false;
            var n = new byte[NonceLength];
            Buffer.BlockCopy(data, 13, n, 0, NonceLength);
            req = new KnockRequest
            {
                LeaseId = GetUInt32(data, 1),
                Timestamp = GetInt64(data, 5),
                Nonce = n
            };
            return true;
        }

        public static byte[] BuildResponse(ResponseStatus status, byte[] requestNonce, long serverTime, byte[] key, byte[] newSecret)
        {
            bool withSecret = status == ResponseStatus.NewSecret;
            if (withSecret && (newSecret == null || newSecret.Length != SecretLength)) throw new ArgumentException("newSecret");
            int payloadLen = 26 + (withSecret ? SecretLength : 0);
            var p = new byte[payloadLen + TagLength];
            p[0] = Version;
            p[1] = (byte)status;
            Buffer.BlockCopy(requestNonce, 0, p, 2, NonceLength);
            PutInt64(p, 18, serverTime);
            if (withSecret)
            {
                var ks = Hmac(key, LabelStream, requestNonce, 0, NonceLength);
                for (int i = 0; i < SecretLength; i++)
                    p[26 + i] = (byte)(newSecret[i] ^ ks[i]);
            }
            var tag = Hmac(key, LabelResponse, p, 0, payloadLen);
            Buffer.BlockCopy(tag, 0, p, payloadLen, TagLength);
            return p;
        }

        public static bool TryParseResponse(byte[] data, byte[] key, byte[] requestNonce, out KnockResponse resp)
        {
            resp = null;
            if (data == null || (data.Length != 58 && data.Length != 90) || data[0] != Version) return false;
            int payloadLen = data.Length - TagLength;
            var expected = Hmac(key, LabelResponse, data, 0, payloadLen);
            if (!ConstantTimeEquals(expected, 0, data, payloadLen, TagLength)) return false;
            if (!ConstantTimeEquals(data, 2, requestNonce, 0, NonceLength)) return false;
            int st = data[1];
            if (st > 3) return false;
            var r = new KnockResponse
            {
                Status = (ResponseStatus)st,
                ServerTime = GetInt64(data, 18)
            };
            if (r.Status == ResponseStatus.NewSecret)
            {
                if (data.Length != 90) return false;
                var ks = Hmac(key, LabelStream, requestNonce, 0, NonceLength);
                var s = new byte[SecretLength];
                for (int i = 0; i < SecretLength; i++)
                    s[i] = (byte)(data[26 + i] ^ ks[i]);
                r.NewSecret = s;
            }
            else if (data.Length != 58)
            {
                return false;
            }
            resp = r;
            return true;
        }

        public static long UnixSeconds(DateTime utc) =>
            (long)Math.Floor((utc.ToUniversalTime() - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds);
    }
}
