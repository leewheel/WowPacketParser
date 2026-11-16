using WowPacketParser.Enums;
using WowPacketParser.Misc;
using WowPacketParser.Parsing;

namespace WowPacketParserModule.V1_60_1_69876.Parsers
{
    public static class SpellHandler
    {
        // WoW Forever 1.60.1 SMSG_SPELL_CHANNEL_UPDATE.
        //
        // 与 V6 handler 结构一致（CasterGUID + TimeRemaining），但尾部的 FailedBy
        // （空 PackedGuid128 = 2 个 0x00 mask 字节）在 Forever 上始终存在。V6/V9 的
        // 分支条件 AddedInVersion(ClientBranch.Retail, V12_0_0_65390) 对 Forever 分支
        // 返回 false 而跳过该字段，导致每个包剩 2 字节未读。
        [Parser(Opcode.SMSG_SPELL_CHANNEL_UPDATE)]
        public static void HandleSpellChannelUpdate(Packet packet)
        {
            packet.ReadPackedGuid128("CasterGUID");
            packet.ReadInt32("TimeRemaining");
            packet.ReadPackedGuid128("FailedBy");
        }

        // WoW Forever 1.60.1 SMSG_CAST_FAILED：结构与 V9 一致，FailedBy 同样始终存在
        // （空 PackedGuid128 = 2 字节尾部），V9 的 Retail 分支条件把它跳过了。
        [Parser(Opcode.SMSG_CAST_FAILED)]
        public static void HandleCastFailed(Packet packet)
        {
            var spellFail = packet.Holder.SpellCastFailed = new();
            spellFail.CastGuid = packet.ReadPackedGuid128("CastID");
            spellFail.Spell = (uint)packet.ReadInt32<SpellId>("SpellID");
            packet.ReadInt32("SpellXSpellVisualID", "Visual");
            packet.ReadInt32("ScriptVisualID", "Visual");
            spellFail.Success = packet.ReadInt32("Reason") == 0;
            packet.ReadInt32("FailedArg1");
            packet.ReadInt32("FailedArg2");
            packet.ReadPackedGuid128("FailedBy");
        }

        // WoW Forever 1.60.1 SMSG_SPELL_FAILURE / SMSG_SPELL_FAILED_OTHER：结构与 V9 一致，
        // 但 FailedBy 在 Forever 上始终存在（空 PackedGuid128 = 2 字节尾部）。V9 handler 的
        // AddedInVersion(ClientBranch.Retail, V12_0_0_65390) 分支条件对 Forever 返回 false
        // 而跳过该字段，导致每个包恒剩 2 字节未读（与上面两个包同因同修）。
        // SPELL_FAILURE 的 Reason 为 Int16、SPELL_FAILED_OTHER 的 Reason 为 Byte（沿 V9 差异）。
        [Parser(Opcode.SMSG_SPELL_FAILURE)]
        public static void HandleSpellFailure(Packet packet)
        {
            var spellFail = packet.Holder.SpellFailure = new();
            spellFail.Caster = packet.ReadPackedGuid128("CasterUnit");
            spellFail.CastGuid = packet.ReadPackedGuid128("CastID");
            spellFail.Spell = (uint)packet.ReadInt32<SpellId>("SpellID");
            V9_0_1_36216.Parsers.SpellHandler.ReadSpellCastVisual(packet, "Visual");
            spellFail.Success = packet.ReadInt16("Reason") == 0;
            packet.ReadPackedGuid128("FailedBy");
        }

        [Parser(Opcode.SMSG_SPELL_FAILED_OTHER)]
        public static void HandleSpellFailedOther(Packet packet)
        {
            var spellFail = packet.Holder.SpellFailure = new();
            spellFail.Caster = packet.ReadPackedGuid128("CasterUnit");
            spellFail.CastGuid = packet.ReadPackedGuid128("CastID");
            spellFail.Spell = packet.ReadUInt32<SpellId>("SpellID");
            V9_0_1_36216.Parsers.SpellHandler.ReadSpellCastVisual(packet, "Visual");
            spellFail.Success = packet.ReadByte("Reason") == 0;
            packet.ReadPackedGuid128("FailedBy");
        }
    }
}
