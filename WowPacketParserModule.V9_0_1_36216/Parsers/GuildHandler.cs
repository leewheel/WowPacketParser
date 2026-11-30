using WowPacketParser.Enums;
using WowPacketParser.Misc;
using WowPacketParser.Parsing;

namespace WowPacketParserModule.V9_0_1_36216.Parsers
{
    public static class GuildHandler
    {
        [Parser(Opcode.CMSG_GUILD_INVITE_BY_NAME, ClientVersionBuild.V9_1_0_39185)]
        public static void HandleGuildInviteByName(Packet packet)
        {
            var nameLength = packet.ReadBits(9);
            var hasArenaTeamId = packet.ReadBit("HasArenaTeamId");

            packet.ReadWoWString("Name", nameLength);

            if (hasArenaTeamId)
                packet.ReadInt32("ArenaTeamId");
        }

        // Forever（GuildPackets.cpp GuildRoster::Write / GuildRosterMemberData operator<<）
        private static void ReadGuildRosterMemberDataForever1215(Packet packet, params object[] idx)
        {
            packet.ReadPackedGuid128("Guid", idx);
            packet.ReadUInt32("RankID", idx);
            packet.ReadUInt32<AreaId>("AreaID", idx);
            packet.ReadUInt32("PersonalAchievementPoints", idx);
            packet.ReadUInt32("GuildReputation", idx);
            packet.ReadSingle("LastSave", idx);

            for (var j = 0; j < 2; ++j)
            {
                packet.ReadUInt32("DbID", idx, j);
                packet.ReadUInt32("Rank", idx, j);
                packet.ReadUInt32("Step", idx, j);
            }

            packet.ReadUInt32("VirtualRealmAddress", idx);
            packet.ReadByteE<GuildMemberFlag>("Status", idx);
            packet.ReadByte("Level", idx);
            packet.ReadByteE<Class>("ClassID", idx);
            packet.ReadByteE<Gender>("Gender", idx);

            Substructures.MythicPlusHandler.ReadDungeonScoreSummary(packet, idx, "DungeonScoreSummary");

            packet.ReadUInt64("GuildClubMemberID", idx);
            packet.ReadByte("RaceID", idx);
            packet.ReadUInt64("ClassicUnkAfterRace", idx);
            packet.ReadInt32("TimerunningSeasonID", idx);

            var nameLen = packet.ReadBits(6);
            var surnameLen = packet.ReadBits(9);
            var noteLen = packet.ReadBits(8);
            var officerNoteLen = packet.ReadBits(8);
            packet.ReadBit("Authenticated", idx);

            packet.ReadWoWString("Name", nameLen, idx);
            packet.ReadWoWString("Surname", surnameLen, idx);
            packet.ReadWoWString("Note", noteLen, idx);
            packet.ReadWoWString("OfficerNote", officerNoteLen, idx);
        }

        [Parser(Opcode.SMSG_GUILD_ROSTER, ClientVersionBuild.V9_1_0_39185)]
        public static void HandleGuildRoster(Packet packet)
        {
            if (ClientVersion.IsForeverClientVersionBuild(ClientVersion.Build))
            {
                packet.ReadUInt32("NumAccounts");
                packet.ReadPackedTime("CreateDate");
                packet.ReadUInt32("GuildFlags");
                var memberCount = packet.ReadUInt32("MemberDataCount");

                for (var i = 0; i < memberCount; ++i)
                    ReadGuildRosterMemberDataForever1215(packet, i);

                var welcomeLen = packet.ReadBits(11);
                var infoLen = packet.ReadBits(11);
                packet.ReadWoWString("WelcomeText", welcomeLen);
                packet.ReadWoWString("InfoText", infoLen);
                return;
            }

            packet.ReadUInt32("NumAccounts");
            packet.ReadPackedTime("CreateDate");
            packet.ReadUInt32("GuildFlags");
            var int20 = packet.ReadUInt32("MemberDataCount");

            var welcomeTextLen = 0u;
            var infoTextLen = 0u;
            if (ClientVersion.RemovedInVersion(ClientVersionBuild.V12_1_0_69214))
            {
                packet.ResetBitReader();
                welcomeTextLen = packet.ReadBits(11);
                infoTextLen = packet.ReadBits(11);
            }

            for (var i = 0; i < int20; ++i)
            {
                packet.ReadPackedGuid128("Guid", i);

                packet.ReadUInt32("RankID", i);
                packet.ReadUInt32<AreaId>("AreaID", i);
                packet.ReadUInt32("PersonalAchievementPoints", i);
                packet.ReadUInt32("GuildReputation", i);

                packet.ReadSingle("LastSave", i);

                for (var j = 0; j < 2; ++j)
                {
                    packet.ReadUInt32("DbID", i, "Profession", j);
                    packet.ReadUInt32("Rank", i, "Profession", j);
                    packet.ReadUInt32("Step", i, "Profession", j);
                }

                packet.ReadUInt32("VirtualRealmAddress", i);

                packet.ReadByteE<GuildMemberFlag>("Status", i);
                packet.ReadByte("Level", i);
                packet.ReadByteE<Class>("ClassID", i);
                packet.ReadByteE<Gender>("Gender", i);

                if (ClientVersion.AddedInVersion(ClientVersionBuild.V12_1_0_69214))
                    Substructures.MythicPlusHandler.ReadDungeonScoreSummary(packet, i, "DungeonScoreSummary");

                if (ClientVersion.AddedInVersion(ClientVersionBuild.V9_2_5_43903))
                {
                    packet.ReadUInt64("GuildClubMemberID", i);
                    packet.ReadByteE<Race>("RaceID", i);
                }

                if (ClientVersion.AddedInVersion(ClientVersionBuild.V11_2_5_63506))
                    packet.ReadInt32("TimerunningSeasonID", i);

                packet.ResetBitReader();

                var nameLen = packet.ReadBits(6);
                var noteLen = packet.ReadBits(8);
                var officersNoteLen = packet.ReadBits(8);

                packet.ReadBit("Authenticated", i);
                if (ClientVersion.RemovedInVersion(ClientVersionBuild.V11_1_0_59347))
                    packet.ReadBit("SorEligible", i);

                if (ClientVersion.RemovedInVersion(ClientVersionBuild.V12_1_0_69214))
                    Substructures.MythicPlusHandler.ReadDungeonScoreSummary(packet, i, "DungeonScoreSummary");

                packet.ReadWoWString("Name", nameLen, i);
                packet.ReadWoWString("Note", noteLen, i);
                packet.ReadWoWString("OfficerNote", officersNoteLen, i);
            }

            if (ClientVersion.AddedInVersion(ClientVersionBuild.V12_1_0_69214))
            {
                packet.ResetBitReader();
                welcomeTextLen = packet.ReadBits(11);
                infoTextLen = packet.ReadBits(11);
            }

            packet.ReadWoWString("WelcomeText", welcomeTextLen);
            packet.ReadWoWString("InfoText", infoTextLen);
        }

        [Parser(Opcode.CMSG_PETITION_BUY, ClientVersionBuild.V9_1_0_39185)]
        public static void HandlePetitionBuy(Packet packet)
        {
            var length = packet.ReadBits(7);
            packet.ReadUInt32("Unused910");
            packet.ReadPackedGuid128("Unit");
        }
    }
}
