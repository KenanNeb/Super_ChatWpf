using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Super_ChatWpf.Core
{
    /// <summary>Server ilə istifadəçi arasında gedən bir məlumat: 4 bayt uzunluq, sonra JSON.</summary>
    public class ChatPacket
    {
        public const string Hello = "hello";     // istifadəçi -> server: From = istədiyi ad
        public const string Welcome = "welcome"; // server -> istifadəçi: To = verilən ad
        public const string Users = "users";     // server -> hamı: Names
        public const string Message = "message"; // From, To, Text

        private const int MaxSize = 64 * 1024;

        public string Type { get; set; }
        public string From { get; set; }
        public string To { get; set; }
        public string Text { get; set; }
        public string[] Names { get; set; }

        /// <summary>Növbəti paketi oxuyur. Bağlantı bağlananda null qaytarır.</summary>
        public static async Task<ChatPacket> ReadAsync(Stream stream, CancellationToken token = default)
        {
            var header = await ReadExactAsync(stream, 4, token);
            if (header == null)
                return null;

            int size = (header[0] << 24) | (header[1] << 16) | (header[2] << 8) | header[3];
            if (size <= 0 || size > MaxSize)
                throw new InvalidDataException("Paketin ölçüsü düzgün deyil.");

            var body = await ReadExactAsync(stream, size, token);
            return body == null ? null : JsonSerializer.Deserialize<ChatPacket>(body);
        }

        public async Task WriteAsync(Stream stream, CancellationToken token = default)
        {
            var body = JsonSerializer.SerializeToUtf8Bytes(this);
            if (body.Length > MaxSize)
                throw new InvalidDataException("Paket çox böyükdür.");

            var data = new byte[body.Length + 4];
            data[0] = (byte)(body.Length >> 24);
            data[1] = (byte)(body.Length >> 16);
            data[2] = (byte)(body.Length >> 8);
            data[3] = (byte)body.Length;
            Buffer.BlockCopy(body, 0, data, 4, body.Length);
            await stream.WriteAsync(data, 0, data.Length, token);
        }

        private static async Task<byte[]> ReadExactAsync(Stream stream, int count, CancellationToken token)
        {
            var buffer = new byte[count];
            int offset = 0;
            while (offset < count)
            {
                int read = await stream.ReadAsync(buffer, offset, count - offset, token);
                if (read == 0)
                    return null;
                offset += read;
            }
            return buffer;
        }
    }
}
