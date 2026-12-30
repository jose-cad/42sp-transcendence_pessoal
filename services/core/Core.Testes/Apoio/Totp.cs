using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Core.Testes.Apoio;

// O que o aplicativo autenticador faz no celular (RFC 6238): código de 6 dígitos a partir da chave e da hora.
public static class Totp
{
    private const string Alfabeto = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567"; // Base32, RFC 4648

    public static string Codigo(string chaveBase32, DateTimeOffset? quando = null)
    {
        var passo = new byte[8];
        BinaryPrimitives.WriteInt64BigEndian(passo, (quando ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds() / 30);
        var hash = HMACSHA1.HashData(DeBase32(chaveBase32), passo);
        var inicio = hash[^1] & 0xf;
        var numero = BinaryPrimitives.ReadInt32BigEndian(hash.AsSpan(inicio)) & 0x7fffffff;
        return (numero % 1_000_000).ToString("D6");
    }

    private static byte[] DeBase32(string texto)
    {
        var bytes = new List<byte>();
        int acumulado = 0, bits = 0;
        foreach (var c in texto.ToUpperInvariant().Where(c => c != ' '))
        {
            acumulado = (acumulado << 5) | Alfabeto.IndexOf(c);
            bits += 5;
            if (bits < 8) continue;
            bits -= 8;
            bytes.Add((byte)(acumulado >> bits));
            acumulado &= (1 << bits) - 1;
        }
        return [.. bytes];
    }
}
