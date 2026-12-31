using System.IO;

namespace Rosemary.Vanity;

partial class ModImpl
{
    public override void HandlePacket(BinaryReader reader, int whoAmI)
    {
        PacketHandler.Handle(this, reader, whoAmI);
    }
}