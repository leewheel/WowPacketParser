using WowPacketParser.Enums;
using WowPacketParser.Misc;
using WowPacketParser.Parsing;


namespace WowPacketParserModule.V3_80_2_69137.Parsers
{
    public static class PetHandler
    {
        public static void ReadPetFlags(Packet packet, params object[] idx)
        {
            packet.ReadByteE<CommandState>("CommandState");
            packet.ReadByte("Flag");
            packet.ReadByteE<ReactState>("ReactState");
        }

        public static void ReadPetRenameData(Packet packet)
        {
            // 国服 5.5.4.70579 / 3.80.2.70522：SMSG_PET_NAME_INVALID 短包（5 字节）
            // Result 之后无 GUID，直接是 4 字节数据
            var cnRemaining = packet.Length - packet.Position;
            if ((ClientVersion.Build == ClientVersionBuild.V5_5_4_70579 ||
                 ClientVersion.Build == ClientVersionBuild.V3_80_2_70522) && cnRemaining <= 4)
            {
                if (cnRemaining >= 4)
                    packet.ReadInt32("PetNumber");
                else if (cnRemaining >= 1)
                    packet.ReadBytes("UnkData", (int)cnRemaining);
                return;
            }
            packet.ReadPackedGuid128("PetGUID");
            // 国服 5.5.4.70579 / 3.80.2.70522：PetNumber 可能不足 4 字节
            var renameRemaining = packet.Length - packet.Position;
            if (renameRemaining >= 4)
                packet.ReadInt32("PetNumber");
            else if (renameRemaining >= 1)
            {
                packet.ReadBytes("UnkData", (int)renameRemaining);
                return;
            }
            else
                return;

            packet.ResetBitReader();
            var bits20 = packet.ReadBits(8);

            var bit149 = packet.ReadBit("HasDeclinedNames");
            if (bit149)
            {
                var count = new int[5];
                for (var i = 0; i < 5; ++i)
                    count[i] = (int)packet.ReadBits(7);

                for (var i = 0; i < 5; ++i)
                    packet.ReadWoWString("DeclinedNames", count[i], i);
            }

            packet.ReadWoWString("NewName", bits20);
        }

        [Parser(Opcode.SMSG_PET_NEWLY_TAMED)]
        public static void HandlePetNewlyTamed(Packet packet)
        {
            packet.ReadPackedGuid128("GUID");
            packet.ResetBitReader();
            packet.ReadBit("SuppressLevelUpAnim");
        }

        [Parser(Opcode.SMSG_PET_MODE)]
        public static void HandlePetMode(Packet packet)
        {
            packet.ReadPackedGuid128("PetGUID");
            ReadPetFlags(packet, "PetModeAndOrders");
        }

        [Parser(Opcode.SMSG_PET_STABLE_RESULT)]
        public static void HandlePetStableResult(Packet packet)
        {
            packet.ReadUInt32E<PetStableResult>("Result");
        }

        [Parser(Opcode.SMSG_SET_PET_SPECIALIZATION)]
        public static void HandleSetPetSpecialization(Packet packet)
        {
            // 3.80.2 泰坦重铸实测：21 字节 = u64 + u32 + u32 + u32 + u8（6/6 样本一致，
            // 另有 1 个 36 字节样本在其后多 15 字节尾）。
            packet.ReadUInt64("PetGUID");
            packet.ReadUInt32("SpecGroup");
            packet.ReadUInt32("SpecID");
            packet.ReadUInt32("Unk");
            packet.ReadByte("Unk2");

            while (packet.Length - packet.Position > 0)
                packet.ReadByte("TailPad", packet.Position);
        }

        [Parser(Opcode.SMSG_PET_ACTION_SOUND)]
        public static void HandlePetSound(Packet packet)
        {
            packet.ReadPackedGuid128("UnitGUID");
            packet.ReadInt32("Action");
        }

        [Parser(Opcode.SMSG_PET_DISMISS_SOUND)]
        public static void HandlePetDismissSound(Packet packet)
        {
            packet.ReadPackedGuid128("UnitGUID");
            packet.ReadInt32("CreatureDisplayInfoID");
            packet.ReadVector3("ModelPosition");
        }

        [Parser(Opcode.SMSG_PET_TAME_FAILURE)]
        public static void HandlePetTameFailure(Packet packet)
        {
            packet.ReadByteE<PetTameFailureReason>("Reason");
        }

        [Parser(Opcode.SMSG_PET_NAME_INVALID)]
        public static void HandlePetNameInvalid(Packet packet)
        {
            packet.ReadByte("Result");
            ReadPetRenameData(packet);
        }

        [Parser(Opcode.SMSG_PET_GUIDS)]
        public static void HandlePetGuids(Packet packet)
        {
            var count = packet.ReadInt32("Count");
            for (var i = 0; i < count; ++i)
                packet.ReadPackedGuid128("PetGUID", i);
        }

        [Parser(Opcode.SMSG_PET_ACTION_FEEDBACK)]
        public static void HandlePetActionFeedback(Packet packet)
        {
            packet.ReadInt32<SpellId>("SpellID");
            packet.ReadByteE<PetFeedback>("Response");
        }

        [Parser(Opcode.CMSG_SET_PET_SPECIALIZATION)]
        public static void HandleClientSetPetSpecialization(Packet packet)
        {
            packet.ReadUInt32("SpecIndex");
            // 国服 3.80.2 尾部多 1 字节
            if (packet.Length - packet.Position >= 1)
                packet.ReadByte("UnkByte");
        }

        [Parser(Opcode.CMSG_LEARN_PET_SPECIALIZATION_GROUP)]
        public static void HandlePetSetSpecialization(Packet packet)
        {
            packet.ReadPackedGuid128("PetGUID");
            packet.ReadInt32("SpecIndex");
        }

        [Parser(Opcode.CMSG_QUERY_PET_NAME)]
        public static void HandlePetNameQuery(Packet packet)
        {
            // 3.80.2 实测：包体恒 4 字节 = PetNumber(u32)（22/22 样本，不是 GUID）。
            packet.ReadUInt32("PetNumber");
        }

        [Parser(Opcode.CMSG_PET_SET_ACTION)]
        public static void HandlePetSetAction(Packet packet)
        {
            // 3.80.2.70522 实测：CMSG_PET_SET_ACTION 恒 5 字节 = Index(u32) + Action(u8)，
            // 报文里没有 PetGUID（实测样本 `02 00 00 00 00` / `00 00 00 00 00`，
            // G:/1.Classic_Titan/NewSniffOfMy/dumps/3.80.2 共 122 例全部 5 字节）。
            // 服务端 PetPackets.cpp 的 PetSetAction::Read 是 (ObjectGuid, u32 Index, u32 Action)，与实际线不符。
            packet.ReadUInt32("Index");
            packet.ReadByte("Action");
        }

        [Parser(Opcode.CMSG_PET_ACTION)]
        public static void HandlePetAction(Packet packet)
        {
            packet.ReadPackedGuid128("PetGUID");

            SpellHandler.ReadPetAction(packet, "Action");

            packet.ReadPackedGuid128("TargetGUID");
            packet.ReadVector3("ActionPosition");
        }

        [Parser(Opcode.CMSG_PET_STOP_ATTACK)]
        [Parser(Opcode.CMSG_PET_ABANDON)]
        public static void HandlePetStopAttack(Packet packet)
        {
            packet.ReadPackedGuid128("PetGUID");
        }

        [Parser(Opcode.CMSG_PET_CANCEL_AURA)]
        public static void HandlePetCancelAura(Packet packet)
        {
            packet.ReadPackedGuid128("PetGUID");
            packet.ReadInt32<SpellId>("SpellID");
        }

        [Parser(Opcode.CMSG_PET_SPELL_AUTOCAST)]
        public static void HandlePetSpellAutocast(Packet packet)
        {
            packet.ReadPackedGuid128("PetGUID");
            packet.ReadUInt32<SpellId>("SpellID");
            packet.ResetBitReader();
            packet.ReadBit("AutocastEnabled");
        }

        [Parser(Opcode.CMSG_REQUEST_STABLED_PETS)]
        public static void HandleRequestStabledPets(Packet packet)
        {
            packet.ReadPackedGuid128("StableMaster");
        }

        [Parser(Opcode.CMSG_DISMISS_CRITTER)]
        public static void HandleDismissCritter(Packet packet)
        {
            packet.ReadPackedGuid128("CritterGUID");
        }

        [Parser(Opcode.CMSG_PET_LEARN_TALENT)]
        public static void HandlePetLearnTalent(Packet packet)
        {
            packet.ReadPackedGuid128("PetGUID");
            packet.ReadUInt32("TalentID");
            packet.ReadUInt16("Rank");
        }

        [Parser(Opcode.CMSG_LEARN_PREVIEW_TALENTS_PET)]
        public static void HandleLearnPreviewTalentsPet(Packet packet)
        {
            packet.ReadPackedGuid128("PetGUID");
            var talentCount = packet.ReadUInt32("TalentCount");

            for (int i = 0; i < talentCount; i++)
            {
                packet.ReadInt32("TalentID", i);
                packet.ReadInt32("Rank", i);
            }
        }

        [Parser(Opcode.CMSG_PET_RENAME)]
        public static void HandlePetRename(Packet packet)
        {
            ReadPetRenameData(packet);
        }

        [Parser(Opcode.CMSG_REQUEST_PET_INFO)]
        public static void HandlePetNull(Packet packet)
        {
        }
    }
}
