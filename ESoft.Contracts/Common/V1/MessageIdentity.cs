using System.Security.Cryptography;
using System.Text;

namespace ESoft.Contracts.Common.V1;

public static class MessageIdentity
{
    public static Guid Create(Guid workflowId, string step)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(step);
        var input = Encoding.UTF8.GetBytes($"{workflowId:N}:{step.Trim().ToLowerInvariant()}");
        Span<byte> hash = stackalloc byte[32];
        SHA256.HashData(input, hash);
        Span<byte> value = stackalloc byte[16];
        hash[..16].CopyTo(value);
        value[7] = (byte)((value[7] & 0x0f) | 0x50);
        value[8] = (byte)((value[8] & 0x3f) | 0x80);
        return new Guid(value);
    }
}
