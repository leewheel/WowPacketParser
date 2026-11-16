using WowPacketParser.Enums;
using WowPacketParser.Misc;
using WowPacketParser.Parsing;

namespace WowPacketParserModule.V1_60_1_69876.Parsers
{
    public static class GuildHandler
    {
        // WoW Forever 1.60.1 SMSG_QUERY_GUILD_INFO_RESPONSE.
        //
        // V8 的 HandleGuildQueryResponse 布局与 Forever 不符（V8 在 rank 名字处错位导致
        // EOS）。经 3 个样本位级解码（Python 模拟器精确消费至包尾）：
        //
        //   PackedGuid128 GuildGuid
        //   bit HasData
        //   若 hasData:
        //     PackedGuid128 GuildGUID（与 GuildGuid 相同，验证锚点）
        //     u32 VirtualRealmAddress
        //     u32 RankCount
        //     i32 EmblemColor, EmblemStyle, BorderColor, BorderStyle, BackgroundColor
        //     i32 EmblemInt32（核心写 0，官方实测 2）
        //     RankCount × {
        //       i32 RankID, i32 RankOrder
        //       bits(7) NameLen + 1 bit 补零 ← 一字节编码 (utf8字节长<<1)|0
        //       WoWString Rank Name（UTF-8，如 会长/官员/公會幹部）
        //     }
        //     bits(7) NameLen + 1 bit 补零, WoWString Guild Name  ← 公会名在尾部
        //       （如 0x2a→21B 二十四桥明月夜、0x1e→15B 人生跑馬燈、0x12→9B 唐人街）
        //
        // 语义锚点：RankID=0 的 rank 名恒为「会长」（公会会长位），3 包一致；
        // GuildGUID 与条目 GuildGuid 相同。3 个样本全部精确消费至包尾。
        [Parser(Opcode.SMSG_QUERY_GUILD_INFO_RESPONSE)]
        public static void HandleGuildQueryResponse(Packet packet)
        {
            packet.ReadPackedGuid128("Guild Guid");

            var hasData = packet.ReadBit("HasData");
            if (hasData)
            {
                packet.ReadPackedGuid128("GuildGUID");
                packet.ReadUInt32("VirtualRealmAddress");
                var rankCount = packet.ReadInt32("RankCount");
                packet.ReadInt32("EmblemColor");
                packet.ReadInt32("EmblemStyle");
                packet.ReadInt32("BorderColor");
                packet.ReadInt32("BorderStyle");
                packet.ReadInt32("BackgroundColor");
                // 核心 Write 里固定写 0 的「第六个纹章整数」，官方服务器实测为 2。
                packet.ReadInt32("EmblemInt32");

                for (var i = 0; i < rankCount; i++)
                {
                    packet.ReadInt32("RankID", i);
                    packet.ReadInt32("RankOrder", i);

                    // SizedString::BitsSize<7> 只占 7 个 bit，第 8 个 bit 是 FlushBits 的
                    // 补零位（不是字段），因此这里只读 7 bit；下一个循环的 ResetBitReader
                    // 会重新按字节对齐，丢掉补零位不影响后续字段。
                    packet.ResetBitReader();
                    var rankNameLen = packet.ReadBits("RankNameLength", 7, i);
                    packet.ReadWoWString("Rank Name", (int)rankNameLen, i);
                }

                packet.ResetBitReader();
                var nameLen = packet.ReadBits("GuildNameLength", 7);
                packet.ReadWoWString("Guild Name", (int)nameLen);
            }
        }
    }
}
