using System;
using System.Globalization;
using System.Linq;
using System.Text;
using CredencialVirtualWeb.Shared;

namespace CredencialVirtualWeb.Services
{
    /// <summary>
    /// Implementación 100% administrada (sin dependencias nativas de System.Security.Cryptography.Algorithms)
    /// de SHA-256, HMAC-SHA256 y PBKDF2-HMAC-SHA256 para total compatibilidad con .NET 6 Blazor WebAssembly.
    /// </summary>
    public static class PasswordHasher
    {
        private const int DefaultIterations = 10_000;
        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const string Prefix = "pbkdf2";

        public static string HashPassword(string password)
        {
            if (string.IsNullOrEmpty(password))
                throw new ArgumentException("La contraseña no puede estar vacía.", nameof(password));

            byte[] salt = GenerateRandomBytes(SaltSize);
            byte[] hash = Pbkdf2HmacSha256(Encoding.UTF8.GetBytes(password), salt, DefaultIterations, HashSize);

            return $"{Prefix}${DefaultIterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
        }

        public static bool VerifyPassword(string password, string? storedHash)
        {
            if (string.IsNullOrEmpty(password) || string.IsNullOrWhiteSpace(storedHash))
                return false;

            var parts = storedHash.Split('$');
            if (parts.Length != 4 || !string.Equals(parts[0], Prefix, StringComparison.Ordinal))
                return false;

            if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int iterations) || iterations < 1_000)
                return false;

            try
            {
                byte[] salt = Convert.FromBase64String(parts[2]);
                byte[] expectedHash = Convert.FromBase64String(parts[3]);

                byte[] actualHash = Pbkdf2HmacSha256(Encoding.UTF8.GetBytes(password), salt, iterations, expectedHash.Length);
                return FixedTimeEquals(actualHash, expectedHash);
            }
            catch
            {
                return false;
            }
        }

        public static string NormalizeDni(string? dni)
        {
            if (string.IsNullOrWhiteSpace(dni)) return string.Empty;
            return new string(dni.Where(char.IsDigit).ToArray());
        }

        public static string MaskEmail(string? email)
        {
            if (string.IsNullOrWhiteSpace(email)) return string.Empty;
            var trimmed = email.Trim();
            int at = trimmed.IndexOf('@');
            if (at <= 0 || at >= trimmed.Length - 1) return "***";

            string local = trimmed.Substring(0, at);
            string domain = trimmed.Substring(at + 1);
            string visible = local.Length <= 2 ? local.Substring(0, 1) : local.Substring(0, 2);
            return $"{visible}***@{domain}";
        }

        public static string GenerateActivationToken()
        {
            byte[] bytes = GenerateRandomBytes(24);
            var sb = new StringBuilder(bytes.Length * 2);
            foreach (byte b in bytes)
            {
                sb.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        public static string FormatUtcExpiry(DateTime utcExpiry) =>
            utcExpiry.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);

        public static bool IsTokenValid(string? storedToken, string? providedToken, string? expiresIsoUtc, DateTime? nowUtc = null)
        {
            if (string.IsNullOrWhiteSpace(storedToken) || string.IsNullOrWhiteSpace(providedToken))
                return false;

            if (!string.Equals(storedToken.Trim(), providedToken.Trim(), StringComparison.Ordinal))
                return false;

            if (string.IsNullOrWhiteSpace(expiresIsoUtc))
                return false;

            if (!DateTime.TryParse(
                expiresIsoUtc,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
                out var exp))
            {
                return false;
            }

            var current = (nowUtc ?? DateTime.UtcNow).ToUniversalTime();
            return current <= exp;
        }

        private static byte[] GenerateRandomBytes(int length)
        {
            // Usa entropía combinada de Guid + ticks + SHA-256 administrado (sin APIs nativas bloqueadas en .NET 6 WASM)
            var result = new byte[length];
            int offset = 0;
            int counter = 0;
            while (offset < length)
            {
                var seedMaterial = Encoding.UTF8.GetBytes(
                    $"{Guid.NewGuid():N}:{Guid.NewGuid():N}:{DateTime.UtcNow.Ticks}:{Environment.TickCount64}:{counter++}");
                var digest = ComputeSha256(seedMaterial);
                int toCopy = Math.Min(digest.Length, length - offset);
                Buffer.BlockCopy(digest, 0, result, offset, toCopy);
                offset += toCopy;
            }
            return result;
        }

        private static bool FixedTimeEquals(byte[] left, byte[] right)
        {
            if (left == null || right == null || left.Length != right.Length) return false;
            int diff = 0;
            for (int i = 0; i < left.Length; i++)
            {
                diff |= left[i] ^ right[i];
            }
            return diff == 0;
        }

        internal static byte[] Pbkdf2HmacSha256(byte[] password, byte[] salt, int iterations, int outputBytes)
        {
            const int hashLen = 32;
            int blockCount = (outputBytes + hashLen - 1) / hashLen;
            var derived = new byte[blockCount * hashLen];
            var saltBlock = new byte[salt.Length + 4];
            Buffer.BlockCopy(salt, 0, saltBlock, 0, salt.Length);

            for (int block = 1; block <= blockCount; block++)
            {
                saltBlock[salt.Length] = (byte)(block >> 24);
                saltBlock[salt.Length + 1] = (byte)(block >> 16);
                saltBlock[salt.Length + 2] = (byte)(block >> 8);
                saltBlock[salt.Length + 3] = (byte)block;

                byte[] u = ComputeHmacSha256(password, saltBlock);
                byte[] t = (byte[])u.Clone();

                for (int iter = 1; iter < iterations; iter++)
                {
                    u = ComputeHmacSha256(password, u);
                    for (int i = 0; i < hashLen; i++)
                    {
                        t[i] ^= u[i];
                    }
                }

                Buffer.BlockCopy(t, 0, derived, (block - 1) * hashLen, hashLen);
            }

            if (derived.Length == outputBytes) return derived;
            var trimmed = new byte[outputBytes];
            Buffer.BlockCopy(derived, 0, trimmed, 0, outputBytes);
            return trimmed;
        }

        internal static byte[] ComputeHmacSha256(byte[] key, byte[] message)
        {
            const int blockSize = 64;
            byte[] k = key.Length > blockSize ? ComputeSha256(key) : key;
            var oKeyPad = new byte[blockSize + 32];
            var iKeyPad = new byte[blockSize + message.Length];

            for (int i = 0; i < blockSize; i++)
            {
                byte kb = i < k.Length ? k[i] : (byte)0;
                oKeyPad[i] = (byte)(kb ^ 0x5c);
                iKeyPad[i] = (byte)(kb ^ 0x36);
            }

            Buffer.BlockCopy(message, 0, iKeyPad, blockSize, message.Length);
            byte[] innerHash = ComputeSha256(iKeyPad);
            Buffer.BlockCopy(innerHash, 0, oKeyPad, blockSize, 32);
            return ComputeSha256(oKeyPad);
        }

        private static readonly uint[] Sha256K =
        {
            0x428a2f98u, 0x71374491u, 0xb5c0fbcfu, 0xe9b5dba5u, 0x3956c25bu, 0x59f111f1u, 0x923f82a4u, 0xab1c5ed5u,
            0xd807aa98u, 0x12835b01u, 0x243185beu, 0x550c7dc3u, 0x72be5d74u, 0x80deb1feu, 0x9bdc06a7u, 0xc19bf174u,
            0xe49b69c1u, 0xefbe4786u, 0x0fc19dc6u, 0x240ca1ccu, 0x2de92c6fu, 0x4a7484aau, 0x5cb0a9dcu, 0x76f988dau,
            0x983e5152u, 0xa831c66du, 0xb00327c8u, 0xbf597fc7u, 0xc6e00bf3u, 0xd5a79147u, 0x06ca6351u, 0x14292967u,
            0x27b70a85u, 0x2e1b2138u, 0x4d2c6dfcu, 0x53380d13u, 0x650a7354u, 0x766a0abbu, 0x81c2c92eu, 0x92722c85u,
            0xa2bfe8a1u, 0xa81a664bu, 0xc24b8b70u, 0xc76c51a3u, 0xd192e819u, 0xd6990624u, 0xf40e3585u, 0x106aa070u,
            0x19a4c116u, 0x1e376c08u, 0x2748774cu, 0x34b0bcb5u, 0x391c0cb3u, 0x4ed8aa4au, 0x5b9cca4fu, 0x682e6ff3u,
            0x748f82eeu, 0x78a5636fu, 0x84c87814u, 0x8cc70208u, 0x90befffau, 0xa4506cebu, 0xbef9a3f7u, 0xc67178f2u
        };

        internal static byte[] ComputeSha256(byte[] data)
        {
            uint h0 = 0x6a09e667u;
            uint h1 = 0xbb67ae85u;
            uint h2 = 0x3c6ef372u;
            uint h3 = 0xa54ff53au;
            uint h4 = 0x510e527fu;
            uint h5 = 0x9b05688cu;
            uint h6 = 0x1f83d9abu;
            uint h7 = 0x5be0cd19u;

            ulong bitLen = (ulong)data.Length * 8UL;
            int paddedLen = ((data.Length + 9 + 63) / 64) * 64;
            var padded = new byte[paddedLen];
            Buffer.BlockCopy(data, 0, padded, 0, data.Length);
            padded[data.Length] = 0x80;

            for (int i = 0; i < 8; i++)
            {
                padded[paddedLen - 1 - i] = (byte)(bitLen >> (8 * i));
            }

            var w = new uint[64];
            for (int chunk = 0; chunk < paddedLen; chunk += 64)
            {
                for (int i = 0; i < 16; i++)
                {
                    int idx = chunk + (i * 4);
                    w[i] = ((uint)padded[idx] << 24)
                         | ((uint)padded[idx + 1] << 16)
                         | ((uint)padded[idx + 2] << 8)
                         | padded[idx + 3];
                }

                for (int i = 16; i < 64; i++)
                {
                    uint s0 = RotateRight(w[i - 15], 7) ^ RotateRight(w[i - 15], 18) ^ (w[i - 15] >> 3);
                    uint s1 = RotateRight(w[i - 2], 17) ^ RotateRight(w[i - 2], 19) ^ (w[i - 2] >> 10);
                    w[i] = w[i - 16] + s0 + w[i - 7] + s1;
                }

                uint a = h0, b = h1, c = h2, d = h3, e = h4, f = h5, g = h6, h = h7;

                for (int i = 0; i < 64; i++)
                {
                    uint S1 = RotateRight(e, 6) ^ RotateRight(e, 11) ^ RotateRight(e, 25);
                    uint ch = (e & f) ^ ((~e) & g);
                    uint temp1 = h + S1 + ch + Sha256K[i] + w[i];
                    uint S0 = RotateRight(a, 2) ^ RotateRight(a, 13) ^ RotateRight(a, 22);
                    uint maj = (a & b) ^ (a & c) ^ (b & c);
                    uint temp2 = S0 + maj;

                    h = g;
                    g = f;
                    f = e;
                    e = d + temp1;
                    d = c;
                    c = b;
                    b = a;
                    a = temp1 + temp2;
                }

                h0 += a; h1 += b; h2 += c; h3 += d;
                h4 += e; h5 += f; h6 += g; h7 += h;
            }

            var output = new byte[32];
            WriteUInt32BigEndian(output, 0, h0);
            WriteUInt32BigEndian(output, 4, h1);
            WriteUInt32BigEndian(output, 8, h2);
            WriteUInt32BigEndian(output, 12, h3);
            WriteUInt32BigEndian(output, 16, h4);
            WriteUInt32BigEndian(output, 20, h5);
            WriteUInt32BigEndian(output, 24, h6);
            WriteUInt32BigEndian(output, 28, h7);
            return output;
        }

        private static uint RotateRight(uint value, int bits) => (value >> bits) | (value << (32 - bits));

        private static void WriteUInt32BigEndian(byte[] buffer, int offset, uint value)
        {
            buffer[offset] = (byte)(value >> 24);
            buffer[offset + 1] = (byte)(value >> 16);
            buffer[offset + 2] = (byte)(value >> 8);
            buffer[offset + 3] = (byte)value;
        }
    }

    public static class SocioAprobacionRules
    {
        public static (bool Ok, string Error) AplicarAprobacionAlta(
            Socio socio,
            string nuevoCodigo,
            string categoria,
            string actividad,
            bool codigoYaExiste,
            bool aprobarFotoPendiente,
            string adminUsuario)
        {
            if (socio == null) return (false, "Socio inválido.");
            var codigoLimpio = (nuevoCodigo ?? string.Empty).Trim();
            var categoriaLimpia = (categoria ?? string.Empty).Trim();
            var actividadLimpia = (actividad ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(codigoLimpio))
                return (false, "Debés ingresar un Código de Socio válido.");
            if (string.IsNullOrWhiteSpace(categoriaLimpia))
                return (false, "Debés asignar una Categoría al socio.");
            if (string.IsNullOrWhiteSpace(actividadLimpia))
                return (false, "Debés asignar una Actividad al socio.");
            if (codigoYaExiste)
                return (false, $"El Código de Socio {codigoLimpio} ya pertenece a otro socio.");

            socio.Codigo = codigoLimpio;
            socio.Categoria = categoriaLimpia;
            socio.Actividad = actividadLimpia;
            if (aprobarFotoPendiente && !string.IsNullOrWhiteSpace(socio.FotoPendiente))
            {
                socio.Foto = socio.FotoPendiente;
                socio.FotoPendiente = string.Empty;
            }
            socio.Usuario = (adminUsuario ?? string.Empty).Trim();
            socio.FModificacion = Helpers.DtoS(DateTime.Now);
            return (true, string.Empty);
        }

        public static bool AprobarFotoPendiente(Socio socio, string adminUsuario)
        {
            if (socio == null || string.IsNullOrWhiteSpace(socio.FotoPendiente))
                return false;

            socio.Foto = socio.FotoPendiente;
            socio.FotoPendiente = string.Empty;
            socio.Usuario = (adminUsuario ?? string.Empty).Trim();
            socio.FModificacion = Helpers.DtoS(DateTime.Now);
            return true;
        }

        public static bool RechazarFotoPendiente(Socio socio, string adminUsuario)
        {
            if (socio == null || string.IsNullOrWhiteSpace(socio.FotoPendiente))
                return false;

            socio.FotoPendiente = string.Empty;
            socio.Usuario = (adminUsuario ?? string.Empty).Trim();
            socio.FModificacion = Helpers.DtoS(DateTime.Now);
            return true;
        }

        public static string BuildInstallUrl(string baseUrl, string socioKey)
        {
            var cleanBase = (baseUrl ?? string.Empty).TrimEnd('/');
            var cleanKey = Uri.EscapeDataString((socioKey ?? string.Empty).Trim());
            return $"{cleanBase}/{cleanKey}";
        }

        public static string BuildActivationUrl(string baseUrl, string socioKey, string token)
        {
            var cleanBase = (baseUrl ?? string.Empty).TrimEnd('/');
            var cleanKey = Uri.EscapeDataString((socioKey ?? string.Empty).Trim());
            var cleanToken = Uri.EscapeDataString((token ?? string.Empty).Trim());
            return $"{cleanBase}/activar-cuenta/{cleanKey}/{cleanToken}";
        }

        public static string NormalizeWhatsAppPhone(string? rawPhone)
        {
            var digits = PasswordHasher.NormalizeDni(rawPhone);
            if (string.IsNullOrEmpty(digits)) return string.Empty;

            // Quita prefijo 0 nacional (ej. 011 5555-1234 -> 1155551234)
            while (digits.StartsWith("0", StringComparison.Ordinal))
            {
                digits = digits.Substring(1);
            }

            // Celular argentino de 10 dígitos -> antepone 549
            if (digits.Length == 10)
            {
                return "549" + digits;
            }

            // Si viene con 54 + 10 dígitos sin el 9 móvil -> agrega 9
            if (digits.StartsWith("54", StringComparison.Ordinal) && digits.Length == 12 && !digits.StartsWith("549", StringComparison.Ordinal))
            {
                return "549" + digits.Substring(2);
            }

            return digits;
        }

        public static string BuildWhatsAppApprovalUrl(string? telefono, string nombre, string codigo, string installUrl)
        {
            var phone = NormalizeWhatsAppPhone(telefono);
            var cleanNombre = string.IsNullOrWhiteSpace(nombre) ? "Socio/a" : nombre.Trim();
            var message = $"¡Hola {cleanNombre}! Tu Credencial Virtual fue aprobada (Socio N.° {codigo}). Abrí este link para instalarla en tu celular: {installUrl}";
            var encoded = Uri.EscapeDataString(message);
            return string.IsNullOrEmpty(phone)
                ? $"https://wa.me/?text={encoded}"
                : $"https://wa.me/{phone}?text={encoded}";
        }
    }
}
