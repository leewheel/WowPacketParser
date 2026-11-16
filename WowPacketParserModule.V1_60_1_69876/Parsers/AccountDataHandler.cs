using WowPacketParser.Enums;
using WowPacketParser.Misc;
using WowPacketParser.Parsing;

namespace WowPacketParserModule.V1_60_1_69876.Parsers
{
    public static class AccountDataHandler
    {
        // WoW Forever 1.60.1 SMSG_GET_ACCOUNT_CHARACTER_LIST_RESULT：201 字节载荷逐字节验证（4 角色）。
        // Layout: [u32 Token][u32 CharactersCount]，每条目：
        //   [PackedGuid128 WowAccount][PackedGuid128 Guid][u32 VirtualRealmAddress]
        //   [u8 Race][u8 Class][u8 Sex][u8 Level][Time64 LastActiveTime][i32 ContentSetID]
        //   [u16 RealmNameLength×4][u8 CharacterNameLength][Name][RealmName]（名字+领地名连续存储）
        // 尾部 1 字节位段：ConsoleCommand bit。
        // 与 V8/V12 布局差异：Forever 名字长度不用位段（ResetBitReader+ReadBits(6)/(9)），而是字节对齐
        // 的 u16+u8；u16 实测恒为 4×领地名长（16/12/20/24 → "gLee"/"han"/"Hands"/"lfgang"）。
        // 字节锚点（4 角色载荷）：条目 45/45/49/53B，末条目字符串止 0xC7，ConsoleCommand 位段 @0xC8。
        [Parser(Opcode.SMSG_GET_ACCOUNT_CHARACTER_LIST_RESULT)]
        public static void HandleGetAccountCharacterListResult(Packet packet)
        {
            packet.ReadUInt32("Token");
            var count = packet.ReadUInt32("CharactersCount");

            for (var i = 0u; i < count; ++i)
                ReadForeverAccountCharacterData(packet, "Characters", i);

            packet.ResetBitReader();
            packet.ReadBit("ConsoleCommand");
        }

        private static void ReadForeverAccountCharacterData(Packet packet, params object[] idx)
        {
            packet.ReadPackedGuid128("WowAccount", idx);
            packet.ReadPackedGuid128("Guid", idx);
            packet.ReadUInt32("VirtualRealmAddress", idx);
            packet.ReadByteE<Race>("RaceID", idx);
            packet.ReadByteE<Class>("ClassID", idx);
            packet.ReadByteE<Gender>("SexID", idx);
            packet.ReadByte("ExperienceLevel", idx);
            packet.ReadTime64("LastActiveTime", idx);
            packet.ReadInt32("ContentSetID", idx);

            var realmNameLength = (int)packet.ReadUInt16("RealmNameLengthX4", idx) / 4;
            var characterNameLength = (int)packet.ReadByte("CharacterNameLength", idx);
            packet.ReadWoWString("Name", characterNameLength, idx);
            packet.ReadWoWString("RealmName", realmNameLength, idx);
        }
    }
}
