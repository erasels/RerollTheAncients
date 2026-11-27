using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Game;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using MegaCrit.Sts2.Core.Runs;

namespace RerollTheAncients.RerollTheAncientsCode.Mechanics.Multiplayer;

internal struct AncientRerollVote : INetMessage, IRunLocationTargetedMessage
{
    public RunLocation Location { get; set; }
    public bool ShouldBroadcast => true;
    public bool ShouldBuffer => true;
    public NetTransferMode Mode => NetTransferMode.Reliable;
    public LogLevel LogLevel => LogLevel.VeryDebug;

    public void Serialize(PacketWriter writer)
    {
        writer.Write(Location);
    }

    public void Deserialize(PacketReader reader)
    {
        Location = reader.Read<RunLocation>();
    }
}
