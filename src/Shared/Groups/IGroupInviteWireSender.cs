using System.Threading;
using System.Threading.Tasks;

namespace TorgLink.Groups;

/// <summary>Delivers a signed GroupInvite (0x34) frame 1:1 to a known contact.</summary>
public interface IGroupInviteWireSender
{
    Task SendAsync(byte[] frame, string targetNetworkIdShort, CancellationToken ct = default);
}
