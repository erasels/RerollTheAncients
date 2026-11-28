using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Game;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using MegaCrit.Sts2.Core.Runs;

namespace RerollTheAncients.RerollTheAncientsCode.Mechanics.Multiplayer;

internal enum BallotAction
{
    Select,
    Accepted,
    Keep,
    Replace,
    Cancel
}

/// <summary>
/// Carries a player's choice to the host and the host's vote updates back to the party.
/// </summary>
internal struct AncientRerollVote : INetMessage, IRunLocationTargetedMessage
{
    public RunLocation Location { get; set; }
    public BallotAction Action;
    public ulong PlayerId;

    public int Choice;

    // Clients submit to the host. Only the host sends accepted changes and decisions to peers.
    public bool ShouldBroadcast => false;
    public bool ShouldBuffer => true;
    public NetTransferMode Mode => NetTransferMode.Reliable;
    public LogLevel LogLevel => LogLevel.VeryDebug;

    public void Serialize(PacketWriter writer)
    {
        writer.Write(Location);
        writer.WriteEnum(Action);
        writer.WriteULong(PlayerId);
        writer.WriteInt(Choice);
    }

    public void Deserialize(PacketReader reader)
    {
        Location = reader.Read<RunLocation>();
        Action = reader.ReadEnum<BallotAction>();
        PlayerId = reader.ReadULong();
        Choice = reader.ReadInt();
    }
}