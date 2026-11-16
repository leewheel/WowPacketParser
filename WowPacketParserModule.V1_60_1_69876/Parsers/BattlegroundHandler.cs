using WowPacketParser.Enums;
using WowPacketParser.Misc;
using WowPacketParser.Parsing;

namespace WowPacketParserModule.V1_60_1_69876.Parsers
{
    public static class BattlegroundHandler
    {
        // WoW Forever 1.60.1 SMSG_SEASON_INFO：37 字节 = 9×u32 + 3 bits。
        // V9 handler（含 10.2.7 条件字段）读 7×u32 + 3bits = 29 字节，Forever 尾部多 2 个 u32
        // （位于 3 个 bit 之前）。样本 u32 序列：0, 0, 29, 105, 0, 0, 0, 36, 0，末字节 0x00。
        [Parser(Opcode.SMSG_SEASON_INFO)]
        public static void HandleSeasonInfo(Packet packet)
        {
            packet.ReadInt32("MythicPlusDisplaySeasonID");
            packet.ReadInt32("MythicPlusMilestoneSeasonID");
            packet.ReadInt32("CurrentArenaSeason");
            packet.ReadInt32("PreviousArenaSeason");
            packet.ReadInt32("ConquestWeeklyProgressCurrencyID");
            packet.ReadInt32("PvpSeasonID");
            packet.ReadInt32("Unknown1027_1");
            packet.ReadInt32("Unknown1601_1");
            packet.ReadInt32("Unknown1601_2");

            packet.ReadBit("WeeklyRewardChestsEnabled");
            packet.ReadBit("Unknown1027_2");
            packet.ReadBit("Unknown1027_3");
        }

        // WoW Forever 1.60.1 SMSG_RATED_PVP_INFO：固定 666 字节 = 9 个 Bracket × 74 字节。
        // 结构以服务端 BattlegroundPackets.h 的 `RatedPvpInfo::BracketInfo` 为准
        // （Write() 就是 `for (bracket : Bracket) << bracket`，Bracket[9]）：
        //   18 个 i32：PersonalRating / Ranking / SeasonPlayed / SeasonWon /
        //     SeasonFactionPlayed / SeasonFactionWon / WeeklyPlayed / WeeklyWon /
        //     RoundsSeasonPlayed / RoundsSeasonWon / RoundsWeeklyPlayed / RoundsWeeklyWon /
        //     BestWeeklyRating / LastWeeksBestRating / BestSeasonRating / PvpTierID /
        //     SeasonPvpTier / BestWeeklyPvpTier
        //   u8 BestSeasonPvpTierEnum
        //   bool Disqualified
        //   74 × 9 = 666，与 70532（5 个样本）+ 70862（2 个样本）的包长完全吻合。
        // 旧 handler 只读 1 个 bracket（14 个 i32 + 1 bit = 65 字节）剩下 601 字节当 Unk 兜底，
        // 现按 9 个 bracket 完整展开，8/9 的数据不再进 hexdump。
        [Parser(Opcode.SMSG_RATED_PVP_INFO)]
        public static void HandleRatedPvPInfo(Packet packet)
        {
            for (var bracket = 0; bracket < 9; ++bracket)
            {
                if (packet.Position + 74 > packet.Length)
                    break;

                packet.ReadInt32("PersonalRating", bracket);
                packet.ReadInt32("Ranking", bracket);
                packet.ReadInt32("SeasonPlayed", bracket);
                packet.ReadInt32("SeasonWon", bracket);
                packet.ReadInt32("SeasonFactionPlayed", bracket);
                packet.ReadInt32("SeasonFactionWon", bracket);
                packet.ReadInt32("WeeklyPlayed", bracket);
                packet.ReadInt32("WeeklyWon", bracket);
                packet.ReadInt32("RoundsSeasonPlayed", bracket);
                packet.ReadInt32("RoundsSeasonWon", bracket);
                packet.ReadInt32("RoundsWeeklyPlayed", bracket);
                packet.ReadInt32("RoundsWeeklyWon", bracket);
                packet.ReadInt32("BestWeeklyRating", bracket);
                packet.ReadInt32("LastWeeksBestRating", bracket);
                packet.ReadInt32("BestSeasonRating", bracket);
                packet.ReadInt32("PvpTierID", bracket);
                packet.ReadInt32("SeasonPvpTier", bracket);
                packet.ReadInt32("BestWeeklyPvpTier", bracket);
                packet.ReadByte("BestSeasonPvpTierEnum", bracket);
                packet.ReadBool("Disqualified", bracket);
            }

            var rest = (int)(packet.Length - packet.Position);
            if (rest > 0)
                packet.ReadBytes("Unk", rest);
        }
    }
}
