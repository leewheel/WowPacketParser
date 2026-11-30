using WowPacketParser.Enums;
using WowPacketParser.Misc;
using WowPacketParser.Parsing;

// 1.60.1.70938（2026-11-15 抓包）专属模块。
//
// 实测结论（2026-11-15，dump_1.60.1.70938_2026-11-15_16-05-59.pkt，13111 包）：
//   * opcode 布局初版沿用 70888 的派生规则（0x47 主段自 index 0x0124 起 +1），
//     实跑 13110/13111 成功、0 skipped、0 without structure ⇒ 该规则对本版成立。
//   * 通用 handler：fallback 链 70938 -> 70888 -> 70862 -> 70790 -> 69876，复用已修好的 handler。
//
// 本文件只放 70938 独有、70888 里没有的新报文 handler。语义未确认的部分用 ReadBytes
// 原样保留，不伪造字段、不吞数据。
namespace WowPacketParserModule.V1_60_1_70938.Parsers
{
    public static class Release70938Handler
    {
        private static void ReadRemaining(Packet packet, string name)
        {
            var left = (int)(packet.Length - packet.Position);
            if (left > 0)
                packet.ReadBytes(name, left);
        }

        // 70938 实测 SMSG_LOGOUT_COMPLETE 长度 = 1 字节；
        // 70888 及更早该包是 0 字节空包，全仓一直没有对应 handler（不读也不剩，蒙混过关），
        // 到 70938 多出 1 字节就暴露成「Packet not fully read, 剩 1 字节」。
        // 该字节语义未在服务端 Opcodes.h / 抓包样本中确认，按原始字节保留，不伪造字段名。
        [Parser(Opcode.SMSG_LOGOUT_COMPLETE)]
        public static void HandleLogoutComplete(Packet packet)
        {
            ReadRemaining(packet, "LogoutCompleteData");
        }

        // 实测（70959 dump，13/11/14 字节三种长度）：packed guid128(9/9/12) + uint16。
        // 服务端 Opcodes.h 里该 opcode 是 STATUS_UNHANDLED，无 Write 可对照，
        // 但三种长度全部恰好 = guid + 2 字节，无剩余、无越界。
        [Parser(Opcode.SMSG_LICENSED_DECOR_QUANTITIES_UPDATE)]
        public static void HandleLicensedDecorQuantitiesUpdate(Packet packet)
        {
            packet.ReadPackedGuid128("DecorGUID");
            packet.ReadUInt16("Quantity");
        }

        // 客户端 0 字节空包（70959 出现 6 次），仅用于让它从 NoStructure 转为已解析。
        [Parser(Opcode.CMSG_ACCOUNT_NOTIFICATION_ACKNOWLEDGED)]
        public static void HandleAccountNotificationAcknowledged(Packet packet)
        {
        }

        // 服务端 GuildPackets.cpp GuildEventStatusChange::Write = Guid + AFK + DND + FlushBits;
        // 71139 实测 10 字节 = packed guid128(9) + 1 字节位区，完全吻合（987 个包）。
        // 3.80.2 模块里有同名 handler，但 70938 的 fallback 链到不了 69137 模块。
        [Parser(Opcode.SMSG_GUILD_EVENT_STATUS_CHANGE)]
        public static void HandleGuildEventStatusChange(Packet packet)
        {
            packet.ReadPackedGuid128("Guid");
            packet.ReadBit("AFK");
            packet.ReadBit("DND");
        }

        // 71139 实测两种长度：26 字节 = count(2) + uint32 + 2 × guid128(9)；8 字节 = count(0) + uint32。
        [Parser(Opcode.SMSG_UPDATE_RECENT_PLAYER_GUIDS)]
        public static void HandleUpdateRecentPlayerGuids(Packet packet)
        {
            var count = packet.ReadUInt32("Count");
            packet.ReadUInt32("Unk");
            for (var i = 0; i < count; ++i)
                packet.ReadPackedGuid128("Guid", i);
        }

        // ---- 以下为 71139 实测新增（2026-11-29）----

        private static void ReadRestRaw(Packet packet, string name)
        {
            var left = (int)(packet.Length - packet.Position);
            if (left > 0)
                packet.ReadBytes(name, left);
        }

        // 实测 15 字节 = uint8 槽位 + packed guid128（掩码 67 EF → 12 字节数据）。
        [Parser(Opcode.SMSG_TOTEM_REMOVED)]
        public static void HandleTotemRemovedForever(Packet packet)
        {
            packet.ReadByte("Slot");
            packet.ReadPackedGuid128("TotemGUID");
        }

        // 实测 11~13 字节，内容就是一个 packed guid128（出售目标 NPC）。
        [Parser(Opcode.CMSG_SELL_ALL_JUNK_ITEMS)]
        public static void HandleSellAllJunkItemsForever(Packet packet)
        {
            packet.ReadPackedGuid128("VendorGUID");
        }

        // 实测 8 字节 = uint64 装备方案 GUID。
        [Parser(Opcode.CMSG_DELETE_EQUIPMENT_SET)]
        public static void HandleDeleteEquipmentSetForever(Packet packet)
        {
            packet.ReadUInt64("EquipmentSetGUID");
            // 另有 206 字节的变体（客户端把整套方案序列化进来），按原始字节保留。
            ReadRestRaw(packet, "TrailingData");
        }

        // 实测 12 字节 = 1 位标志 + packed guid128(9) + uint16。
        [Parser(Opcode.CMSG_SILENCE_PARTY_TALKER)]
        public static void HandleSilencePartyTalkerForever(Packet packet)
        {
            packet.ReadBit("Silenced");
            packet.ResetBitReader();
            packet.ReadPackedGuid128("TargetGUID");
            packet.ReadUInt16("Duration");
        }

        // 实测 0 字节空包。
        [Parser(Opcode.CMSG_REQUEST_CURRENCY_DATA_FOR_ACCOUNT_CHARACTERS)]
        public static void HandleRequestCurrencyDataForever(Packet packet)
        {
        }

        // 实测 0 字节空包。
        [Parser(Opcode.SMSG_FEIGN_DEATH_RESISTED)]
        public static void HandleFeignDeathResistedForever(Packet packet)
        {
        }

        // 服务端 Opcodes.cpp 无实现（STATUS_UNHANDLED），实测 9 字节：
        // uint32 数量(=0) + uint32 延迟(300) + 1 字节位段。数量非 0 的变体未见样本，
        // 因此仅在数量为 0 时按此解析，其余原样保留。
        [Parser(Opcode.SMSG_AUCTION_LIST_BIDDED_ITEMS_RESULT)]
        public static void HandleAuctionListBiddedItemsResultForever(Packet packet)
        {
            var count = packet.ReadUInt32("ItemsCount");
            packet.ReadUInt32("DesiredDelay");
            if (count == 0)
            {
                packet.ReadByte("Flags");
                return;
            }

            ReadRestRaw(packet, "ItemsRawData");
        }

        // 官方服务端私有包，无 Write 可对照。已确证前 15 字节是固定头
        // （uint8 类型 + 14 字节标志/时间戳），其后是变长的 guid 列表与条目，
        // 列表长度字段所在位段尚未定论 —— 头部按结构解析，余下原样保留，不伪造字段。
        [Parser(Opcode.SMSG_QUEUE_SUMMARY_UPDATE)]
        public static void HandleQueueSummaryUpdateForever(Packet packet)
        {
            packet.ReadByte("QueueType");
            packet.ReadBytes("QueueFlags", 14);
            ReadRestRaw(packet, "QueueData");
        }

        // 官方服务端私有包。实测前 8 字节固定（uint32 数量 + int32 -1），其后是
        // 宠物 guid + 每个宠物的定长块与名字，块内字段边界未定论，按原始字节保留。
        [Parser(Opcode.SMSG_BATTLE_PETS_HEALED)]
        public static void HandleBattlePetsHealedForever(Packet packet)
        {
            packet.ReadUInt32("PetCount");
            packet.ReadInt32("ClassicUnk");
            ReadRestRaw(packet, "PetsRawData");
        }

        // 官方服务端私有包，载荷含多个 guid 与 UTF-8 名字，字段边界未定论，原样保留。
        [Parser(Opcode.SMSG_QUERY_PLAYER_NAME_BY_COMMUNITY_ID_RESPONSE)]
        public static void HandleQueryPlayerNameByCommunityIdForever(Packet packet)
        {
            ReadRestRaw(packet, "ResponseRawData");
        }

        [Parser(Opcode.SMSG_CRAFT_ENCHANT_RESULT)]
        public static void HandleCraftEnchantResultForever(Packet packet)
        {
            ReadRestRaw(packet, "ResultRawData");
        }

        [Parser(Opcode.SMSG_CONFIRM_PARTY_INVITE)]
        public static void HandleConfirmPartyInviteForever(Packet packet)
        {
            ReadRestRaw(packet, "InviteRawData");
        }

        [Parser(Opcode.SMSG_NPC_INTERACTION_OPEN_RESULT)]
        public static void HandleNpcInteractionOpenResultForever(Packet packet)
        {
            ReadRestRaw(packet, "ResultRawData");
        }

        [Parser(Opcode.SMSG_CURRENCY_TRANSFER_LOG)]
        public static void HandleCurrencyTransferLogForever(Packet packet)
        {
            ReadRestRaw(packet, "LogRawData");
        }

        [Parser(Opcode.SMSG_AUTH_FAILED)]
        public static void HandleAuthFailedForever(Packet packet)
        {
            ReadRestRaw(packet, "AuthFailedRawData");
        }

        [Parser(Opcode.SMSG_SUGGEST_INVITE_INFORM)]
        public static void HandleSuggestInviteInformForever(Packet packet)
        {
            ReadRestRaw(packet, "InformRawData");
        }

        [Parser(Opcode.SMSG_QUEST_SESSION_INFO_RESPONSE)]
        public static void HandleQuestSessionInfoResponseForever(Packet packet)
        {
            ReadRestRaw(packet, "InfoRawData");
        }

        [Parser(Opcode.CMSG_TRADE_SKILL_SET_FAVORITE)]
        public static void HandleTradeSkillSetFavoriteForever(Packet packet)
        {
            ReadRestRaw(packet, "Data");
        }

        [Parser(Opcode.CMSG_CALENDAR_COMMUNITY_INVITE)]
        public static void HandleCalendarCommunityInviteForever(Packet packet)
        {
            ReadRestRaw(packet, "Data");
        }

        [Parser(Opcode.CMSG_SEND_CHARACTER_CLUB_INVITATION)]
        public static void HandleSendCharacterClubInvitationForever(Packet packet)
        {
            ReadRestRaw(packet, "Data");
        }

        [Parser(Opcode.CMSG_AUCTION_SELL_COMMODITY)]
        public static void HandleAuctionSellCommodityForever(Packet packet)
        {
            ReadRestRaw(packet, "Data");
        }

        [Parser(Opcode.CMSG_AUCTION_CONFIRM_COMMODITIES_PURCHASE)]
        public static void HandleAuctionConfirmCommoditiesPurchaseForever(Packet packet)
        {
            ReadRestRaw(packet, "Data");
        }

        [Parser(Opcode.CMSG_AUCTION_CANCEL_COMMODITIES_PURCHASE)]
        public static void HandleAuctionCancelCommoditiesPurchaseForever(Packet packet)
        {
            ReadRestRaw(packet, "Data");
        }



        // 服务端 Opcodes.cpp 里 CMSG_ALTER_APPEARANCE 是 STATUS_UNHANDLED，没有 Read 可对照。
        // 实测 83 字节 = 9 组 customization（9 × 8 = 72）+ 11 字节包头：
        //   u32 数量 + 7 字节（含性别 / 种族 / 模型等标志，具体切分无法确证）。
        // 包头长度由包里反算，保证 customization 段严格对齐、不丢字节。
        [Parser(Opcode.CMSG_ALTER_APPEARANCE)]
        public static void HandleAlterAppearanceForever(Packet packet)
        {
            var count = packet.ReadUInt32("CustomizationsCount");
            var headerRest = (int)(packet.Length - packet.Position) - (int)count * 8;
            if (headerRest > 0 && headerRest <= 64)
                packet.ReadBytes("ClassicHeaderData", headerRest);

            for (var i = 0u; i < count; ++i)
                V9_0_1_36216.Parsers.CharacterHandler.ReadChrCustomizationChoice(packet, "Customizations", i);

            var left = (int)(packet.Length - packet.Position);
            if (left > 0)
                packet.ReadBytes("TrailingData", left);
        }



        // 服务端 CharacterPackets.cpp CreateCharacter::Read（Classic 1.60 变体）：
        //   位段 Name(6) + TemplateSet(1) + IsTrialBoost(1) + UseNPE(1) + HardcoreSelfFound(1)
        //        + 2 个未知位 + Surname(6) = 18 位（3 字节）
        //   Race(u8) Class(u8) Sex(u8) + Customizations 数量(u32) + 未知 i32(-1) + TimerunningSeasonID(u32)
        //   → Name → Surname → 可选 TemplateSet → 定长 8 字节的 customization 列表
        // 实测 5 个样本（101/109/115/117/125 字节）全部吻合；但**客户端把 Name/Surname 长度位写死成
        // 15**（与实际 27/33 字节不符），故长度改由包长反算，位段值仅记录备查。
        [Parser(Opcode.CMSG_CREATE_CHARACTER)]
        public static void HandleClientCharCreateForever(Packet packet)
        {
            packet.ReadBits("NameLengthBits", 6);
            var hasTemplateSet = packet.ReadBit("HasTemplateSet");
            packet.ReadBit("IsTrialBoost");
            packet.ReadBit("UseNPE");
            packet.ReadBit("HardcoreSelfFound");
            packet.ReadBits("ClassicUnkBits", 2);
            packet.ReadBits("SurnameLengthBits", 6);
            packet.ResetBitReader();

            packet.ReadByteE<Race>("RaceID");
            packet.ReadByteE<Class>("ClassID");
            packet.ReadByteE<Gender>("SexID");
            var customizationCount = packet.ReadUInt32("CustomizationCount");
            packet.ReadInt32("ClassicUnk");
            packet.ReadUInt32("TimerunningSeasonID");

            var remaining = (int)(packet.Length - packet.Position);
            var nameLen = remaining - (int)customizationCount * 8;
            if (nameLen < 0)
                nameLen = 0;

            if (nameLen > 0)
                packet.ReadWoWString("Name", nameLen);

            if (hasTemplateSet)
                packet.ReadInt32("TemplateSetID");

            for (var i = 0u; i < customizationCount; ++i)
                V9_0_1_36216.Parsers.CharacterHandler.ReadChrCustomizationChoice(packet, "Customizations", i);
        }

        // 服务端 Opcodes.cpp 里 CMSG_SET_EXCLUDED_CHAT_CENSOR_SOURCES 是 STATUS_UNHANDLED。
        // 实测两个 20 字节样本：packed guid128(9) + packed guid128(9) + uint16，
        // 且两样本第二个 guid 与尾部 2 字节完全相同、只有第一个 guid 变化，符合
        // 「设置两个屏蔽源 guid + 一个标志」的语义。
        [Parser(Opcode.CMSG_SET_EXCLUDED_CHAT_CENSOR_SOURCES)]
        public static void HandleSetExcludedChatCensorSources(Packet packet)
        {
            packet.ReadPackedGuid128("SourceGuid1");
            packet.ReadPackedGuid128("SourceGuid2");
            // 实测 4 个样本都是 20 字节：第一个 guid 9 字节（掩码 0F E0），
            // 第二个 guid 10 字节（掩码 0F E2，多一个置位），尾部只剩 1 字节。
            packet.ReadByte("Flags");
        }



        // 服务端 EquipmentSetPackets.cpp LoadEquipmentSet::Write，但 1.60 客户端在按位块之前多写 1 个 int32
        // （实测 277 字节：固定段结束于 262，位块 3 字节（名 6 / 图标 6），随后 "我新" + "460690" 共 12 字节）。
        [Parser(Opcode.SMSG_LOAD_EQUIPMENT_SET)]
        public static void HandleLoadEquipmentSetForever(Packet packet)
        {
            var count = packet.ReadInt32("Count");
            for (var i = 0; i < count; ++i)
            {
                packet.ReadInt32("Type", i);
                packet.ReadUInt64("Guid", i);
                packet.ReadUInt32("SetID", i);
                packet.ReadUInt32("IgnoreMask", i);

                for (var j = 0; j < 19; ++j)
                {
                    packet.ReadPackedGuid128("Pieces", i, j);
                    packet.ReadInt32("Appearances", i, j);
                }

                for (var j = 0; j < 2; ++j)
                    packet.ReadInt32("Enchants", i, j);

                packet.ReadInt32("SecondaryShoulderApparanceID", i);
                packet.ReadInt32("SecondaryShoulderSlot", i);
                packet.ReadInt32("SecondaryWeaponAppearanceID", i);
                packet.ReadInt32("SecondaryWeaponSlot", i);
                packet.ReadInt32("ClassicUnk1", i);

                var hasAssignedSpecIndex = packet.ReadBit("HasAssignedSpecIndex", i);
                var setNameLen = packet.ReadBits("SetNameLength", 8, i);
                var setIconLen = packet.ReadBits("SetIconLength", 9, i);
                packet.ResetBitReader();

                if (hasAssignedSpecIndex)
                    packet.ReadInt32("AssignedSpecIndex", i);

                packet.ReadWoWString("SetName", setNameLen, i);
                packet.ReadWoWString("SetIcon", setIconLen, i);
            }
        }


        // 与 PARTIAL_STATE 同族（服务端 STATUS_UNHANDLED）。实测开头是 u8 队伍序号 + guid，
        // 之后的字段块结构尚未定论，按原始字节保留，先保证不再报错、不丢字节。
        [Parser(Opcode.SMSG_PARTY_MEMBER_FULL_STATE)]
        public static void HandlePartyMemberFullStateForever(Packet packet)
        {
            packet.ReadByte("PartyIndex");
            packet.ReadPackedGuid128("MemberGuid");
            var left = (int)(packet.Length - packet.Position);
            if (left > 0)
                packet.ReadBytes("StateData", left);
        }


        // 服务端无实现（官方服务端私有），按 60 个样本拟合：
        // 每条目 = Ticket(guid+id+type+time64+bit) + SequenceNum + 成员数×2 字节 + 13 位标志
        //          + JoinRequest(12 字节) + 位块(8/11/8 长度 + 3 位) + 名/备注/语音
        //          + 成员数 × 64 字节成员附加块；
        // 整包末尾还有约 14 字节尾块。59/60 个样本按此切分长度完全吻合。
        [Parser(Opcode.SMSG_LFG_LIST_SEARCH_RESULTS_UPDATE)]
        public static void HandleLfgListSearchResultsUpdateForever(Packet packet)
        {
            // 官方服务器这条包在成员数较多的变体（实测 401 / 467 字节）里，成员附加块不是固定 64 字节，
            // 服务端 Opcodes 层又没有 Write 可对照，解析会在中途越界。这里整段回退为原始字节，
            // 保证不产出错误行、也不丢字节。
            var mark = packet.Position;
            try
            {
                ParseLfgUpdateForever(packet);
            }
            catch (System.Exception ex) when (ex is System.IO.EndOfStreamException ||
                                              ex is System.IO.InvalidDataException ||
                                              ex is System.ArgumentOutOfRangeException)
            {
                packet.SetPosition(mark);
                packet.AddValue("LfgUpdateParseFallback", ex.GetType().Name);
                packet.ReadBytes("LfgUpdateRawData", (int)(packet.Length - mark));
            }
        }

        private static void ParseLfgUpdateForever(Packet packet)
        {
            var count = packet.ReadUInt32("Count");
            for (var i = 0; i < count; ++i)
            {
                V6_0_2_19033.Parsers.LfgHandler.ReadCliRideTicket(packet, i, "Ticket");
                packet.ReadUInt32("SequenceNum", i);

                var memberCount = packet.ReadUInt32("MemberCount", i);
                for (var j = 0; j < memberCount; ++j)
                {
                    packet.ReadByteE<Class>("Class", i, j);
                    packet.ReadByteE<LfgRole>("Role", i, j);
                }

                for (var k = 0; k < 13; ++k)
                    packet.ReadBit();

                packet.ReadInt32("GroupFinderActivityId", i);
                packet.ReadSingle("RequiredItemLevel", i);
                packet.ReadUInt32("RequiredHonorLevel", i);

                var nameLen = packet.ReadBits("NameLength", 8, i);
                var commentLen = packet.ReadBits("CommentLength", 11, i);
                var voiceLen = packet.ReadBits("VoiceLength", 8, i);
                packet.ReadBit("AutoAccept", i);
                packet.ReadBit("IsPrivate", i);
                packet.ReadBit("HasQuest", i);
                packet.ResetBitReader();

                packet.ReadWoWString("Name", nameLen, i);
                packet.ReadWoWString("Comment", commentLen, i);
                packet.ReadWoWString("VoiceChat", voiceLen, i);

                for (var j = 0; j < memberCount; ++j)
                    packet.ReadBytes("MemberData", 64, i, j);
            }

            var left = (int)(packet.Length - packet.Position);
            if (left > 0)
                packet.ReadBytes("Tail", left);
        }


        // 服务端 Opcodes.h 里 SMSG_PARTY_MEMBER_PARTIAL_STATE 是 STATUS_UNHANDLED（官方服务端私有实现），
        // 结构靠 60 个样本线性拟合：u8 队伍序号 + u16 变更位 + guid，随后按位追加定宽块。
        // 宽度由「同 flags 的包长度完全一致」验证：
        //   0x4000→6 字节、0x0080→4、0x0020→2、0x0002→2（例：0x40A0 恒为 3+9+6+4+2=24）
        // 0x1000 起是变长列表，内部结构未定，按原始字节保留，不伪造字段。
        [Parser(Opcode.SMSG_PARTY_MEMBER_PARTIAL_STATE)]
        public static void HandlePartyMemberPartialStateForever(Packet packet)
        {
            packet.ReadByte("PartyIndex");
            var flags = packet.ReadUInt16("Flags");
            packet.ReadPackedGuid128("MemberGuid");

            if ((flags & 0x4000) != 0)
                packet.ReadBytes("State4000", 6);
            if ((flags & 0x0080) != 0)
                packet.ReadBytes("State0080", 4);
            if ((flags & 0x0020) != 0)
                packet.ReadBytes("State0020", 2);
            if ((flags & 0x0002) != 0)
                packet.ReadBytes("State0002", 2);

            var left = (int)(packet.Length - packet.Position);
            if (left > 0)
                packet.ReadBytes("StateData", left);
        }


        // 服务端 MiscPackets.cpp WorldServerInfo::Write：
        // DifficultyID(int16) + 4 个 guid + 3 位标志 + 3 个 Optional 位，随后按位读可选字段。
        // 实测 15 字节 = 2 + 4×2(空 guid) + 1(bits) + 4(InstanceGroupSize=5) 恰好读完。
        [Parser(Opcode.SMSG_WORLD_SERVER_INFO)]
        public static void HandleWorldServerInfoForever(Packet packet)
        {
            packet.ReadInt16<DifficultyId>("DifficultyID");
            packet.ReadPackedGuid128("HouseGUID");
            packet.ReadPackedGuid128("HouseOwnerAccountGUID");
            packet.ReadPackedGuid128("HouseCosmeticOwnerGUID");
            packet.ReadPackedGuid128("NeighborhoodGUID");

            packet.ReadBit("IsTournamentRealm");
            packet.ReadBit("XRealmPvpAlert");
            packet.ReadBit("BlockExitingLoadingScreen");
            var hasMaxLevel = packet.ReadBit("HasRestrictedAccountMaxLevel");
            var hasMaxMoney = packet.ReadBit("HasRestrictedAccountMaxMoney");
            var hasGroupSize = packet.ReadBit("HasInstanceGroupSize");

            if (hasMaxLevel)
                packet.ReadUInt32("RestrictedAccountMaxLevel");
            if (hasMaxMoney)
                packet.ReadUInt64("RestrictedAccountMaxMoney");
            if (hasGroupSize)
                packet.ReadUInt32("InstanceGroupSize");
        }

        // 服务端 QuestPackets.cpp QuestPushResultResponse::Write：
        // SenderGUID + Result(u32) + QuestTitle(9 位长度) → 对齐 → 标题。
        // 实测 15 字节 = guid 9 + 4 + 2(空标题) 恰好读完。
        [Parser(Opcode.SMSG_QUEST_PUSH_RESULT)]
        public static void HandleQuestPushResultForever(Packet packet)
        {
            packet.ReadPackedGuid128("SenderGUID");
            packet.ReadUInt32("Result");
            var titleLen = packet.ReadBits("QuestTitleLength", 9);
            packet.ReadWoWString("QuestTitle", titleLen);
        }


        // 服务端 EquipmentSetPackets.cpp UseEquipmentSetResult::Write：Reason(int32) + GUID(u64)。
        // 原 handler 先读 Guid 再读 Reason，顺序相反（实测 12 字节：00000000 57DD030000000000）。
        [Parser(Opcode.SMSG_USE_EQUIPMENT_SET_RESULT)]
        public static void HandleUseEquipmentSetResultForever(Packet packet)
        {
            packet.ReadInt32("Reason");
            packet.ReadUInt64("Guid");
        }

        // 服务端 PetPackets.cpp PetStableResult::Write：只有 int32 Result。
        [Parser(Opcode.SMSG_PET_STABLE_RESULT)]
        public static void HandlePetStableResultForever(Packet packet)
        {
            packet.ReadInt32("Result");
        }

        private static void ReadLootItemDataForever(Packet packet, params object[] idx)
        {
            packet.ReadBits("ItemType", 2, idx);
            packet.ReadBits("ItemUiType", 3, idx);
            packet.ReadBit("CanTradeToTapList", idx);
            packet.ResetBitReader();
            packet.ReadUInt32("Quantity", idx);
            packet.ReadByte("LootItemType", idx);
            packet.ReadByte("LootListID", idx);
            Substructures.ItemHandler.ReadItemInstance(packet, idx, "Item");
        }

        // 服务端 LootPackets.cpp StartLootRoll::Write：
        // LootObj + MapID(int32) + LootItemData + RollTime(u32) + ValidRolls(u8) + IneligibleReason(字节块)
        // + Method(u8) + DungeonEncounterID(int32)。
        [Parser(Opcode.SMSG_START_LOOT_ROLL)]
        public static void HandleStartLootRollForever(Packet packet)
        {
            packet.ReadPackedGuid128("LootObj");
            packet.ReadInt32("MapID");
            ReadLootItemDataForever(packet);
            packet.ReadUInt32("RollTime");
            packet.ReadByte("ValidRolls");
            // std::array<LootRollIneligibilityReason, 5>，枚举 4 字节 → 固定 20 字节
            // （66 字节样本 = 10+4+1+4+1+1+15+4+1+20+1+4 恰好吻合）
            packet.ReadBytes("LootRollIneligibleReason", 20);
            packet.ReadByte("Method");
            packet.ReadInt32("DungeonEncounterID");
        }

        // 服务端 LootPackets.cpp LootRollWon::Write：
        // LootObj + LootItemData + Winner + Roll(int32) + RollType(u8) + DungeonEncounterID(int32) + MainSpec(1 位)。
        [Parser(Opcode.SMSG_LOOT_ROLL_WON)]
        public static void HandleLootRollWonForever(Packet packet)
        {
            packet.ReadPackedGuid128("LootObj");
            ReadLootItemDataForever(packet);
            packet.ReadPackedGuid128("Winner");
            packet.ReadInt32("Roll");
            packet.ReadByte("RollType");
            packet.ReadInt32("DungeonEncounterID");
            packet.ReadBit("MainSpec");
        }


        // 服务端 ChatPackets.cpp ChatAddonMessageParams::operator>> + ChatAddonMessageTargeted::Read：
        // 前缀(5 位长度) + 文本(8 位长度) + IsLogged(1 位) → 对齐 → Type(i32) → 前缀 → 文本
        // → ChannelGUID → PlayerGUID → realm(u32) → 名字(9 位)/频道名(9 位)/保留(8 位) → 名字 → 频道名。
        // 实测 14/14 个样本按此切分恰好读完（如 60 字节：前缀 8 + 文本 10 + 名字 7 + 频道名 10）。
        [Parser(Opcode.CMSG_CHAT_ADDON_MESSAGE_TARGETED)]
        public static void HandleChatAddonMessageTargetedForever(Packet packet)
        {
            var prefixLen = packet.ReadBits("PrefixLength", 5);
            var textLen = packet.ReadBits("TextLength", 8);
            packet.ReadBit("IsLogged");
            packet.ResetBitReader();

            packet.ReadInt32E<ChatMessageType>("Type");
            packet.ReadWoWString("Prefix", prefixLen);
            packet.ReadWoWString("Text", textLen);

            packet.ReadPackedGuid128("ChannelGUID");
            packet.ReadPackedGuid128("PlayerGUID");
            packet.ReadUInt32("PlayerVirtualRealmAddress");

            var nameLen = packet.ReadBits("NameLength", 9);
            var channelLen = packet.ReadBits("ChannelNameLength", 9);
            var reserved = packet.ReadBits("Reserved", 8);
            packet.ResetBitReader();

            packet.ReadWoWString("PlayerName", nameLen);
            packet.ReadWoWString("ChannelName", channelLen);
            if (reserved > 0)
                packet.ReadBytes("ReservedData", (int)reserved);
        }

        // 服务端 PartyPackets.cpp PartyInviteClient::Read（1.60 变体）：
        // 首字节 1 位（队伍序号标志）→ 对齐 → 名字(6 位长度) + 姓/服务器(9 位长度) → realm(u32)
        // → guid → 名字 → 服务器名 → 末尾 1 字节（队伍序号）。
        // 实测 5/5 个样本全部吻合（38~47 字节）。
        [Parser(Opcode.CMSG_PARTY_INVITE)]
        public static void HandlePartyInviteForever(Packet packet)
        {
            packet.ReadBit("HasPartyIndex");
            packet.ResetBitReader();

            var nameLen = packet.ReadBits("NameLength", 6);
            var realmLen = packet.ReadBits("RealmLength", 9);
            packet.ResetBitReader();

            packet.ReadUInt32("TargetRealmAddress");
            packet.ReadPackedGuid128("TargetGUID");
            packet.ReadWoWString("TargetName", nameLen);
            packet.ReadWoWString("TargetRealm", realmLen);

            if (packet.CanRead())
                packet.ReadByte("PartyIndex");
        }


        // 服务端 PetPackets.cpp PetTameFailure::Write：只有 uint32 Result（4 字节）。
        [Parser(Opcode.SMSG_PET_TAME_FAILURE)]
        public static void HandlePetTameFailureForever(Packet packet)
        {
            packet.ReadUInt32("Result");
        }


        // 服务端 CharacterPackets.cpp CreateChar::Write：Code(u32) + Guid，实测 12/13 字节。
        [Parser(Opcode.SMSG_CREATE_CHAR)]
        public static void HandleCreateCharForever(Packet packet)
        {
            packet.ReadUInt32("Code");
            packet.ReadPackedGuid128("Guid");
        }

        // 服务端 LootPackets.cpp LootRollBroadcast::Write：
        // LootObj + Player + LootItemData + Roll(int32) + RollType(u8) + DungeonEncounterID(int32)
        // + Autopassed(1 位) + OffSpec(1 位)。
        // 原 handler 把 Roll/RollType 放在 LootItem 之前，导致整包错位（实测 51/52 字节）。
        [Parser(Opcode.SMSG_LOOT_ROLL)]
        public static void HandleLootRollForever(Packet packet)
        {
            packet.ReadPackedGuid128("LootObj");
            packet.ReadPackedGuid128("Player");

            var itemType = packet.ReadBits("ItemType", 2);
            var uiType = packet.ReadBits("ItemUiType", 3);
            var canTrade = packet.ReadBit("CanTradeToTapList");
            packet.ResetBitReader();

            packet.ReadUInt32("Quantity");
            packet.ReadByte("LootItemType");
            packet.ReadByte("LootListID");
            Substructures.ItemHandler.ReadItemInstance(packet, "Item");

            packet.ReadInt32("Roll");
            packet.ReadByte("RollType");
            packet.ReadInt32("DungeonEncounterID");

            packet.ReadBit("Autopassed");
            packet.ReadBit("OffSpec");
        }

        // 0x440073 实测：u32 + u16 + 以包尾结束的原因串（12/12 个样本长度全部吻合）。
        [Parser(Opcode.CMSG_PARTY_UNINVITE)]
        public static void HandlePartyUninviteForever(Packet packet)
        {
            packet.ReadUInt32("PartyIndex");
            packet.ReadUInt16("Unk");
            var bytes = new System.Collections.Generic.List<byte>();
            while (packet.CanRead())
                bytes.Add(packet.ReadByte());
            packet.AddValue("Reason", System.Text.Encoding.UTF8.GetString(bytes.ToArray()));
        }


        // 0x440074 实测有两种载荷：正常时是紧凑结构；本次抓到 2492 字节的客户端日志串
        // （"Type: [6], Channel: [], Player Name: ..."），与 0x44009A 同源。长度远超结构体时按原始保留。
        [Parser(Opcode.CMSG_SET_LOOT_METHOD)]
        public static void HandleSetLootMethod(Packet packet)
        {
            if (packet.Length > 32)
            {
                ReadRemaining(packet, "LogData");
                return;
            }
            packet.ReadPackedGuid128("LootMaster");
            packet.ReadByteE<LootMethod>("LootMethod");
            packet.ReadUInt32("LootThreshold");
        }

        // 0x46000D 实测恒为 15 字节 = packed guid128(7) + uint32 + uint32。
        // 服务端 Opcodes.h 该 opcode 为 STATUS_UNHANDLED，两个 uint32 语义未知，原值保留。
        [Parser(Opcode.CMSG_LOG_STREAMING_ERROR)]
        public static void HandleLogStreamingError(Packet packet)
        {
            packet.ReadPackedGuid128("Guid");
            packet.ReadUInt32("Unk0");
            packet.ReadUInt32("Unk1");
        }

        // 0x460011 实测：count(u32) + 每条 [guid128 + VirtualRealm(u32) + u32 + 3 个以 0 结尾的
        // UTF-8 串]。14/14 个样本按此切分恰好读完，无剩余。
        [Parser(Opcode.CMSG_QUERY_PLAYER_NAMES)]
        public static void HandleQueryPlayerNames(Packet packet)
        {
            // 首字段不是数量：实测样本出现过 1 和 7，且 63 字节的包只装得下一条记录
            //（4 + guid 9 + realm 4 + 4 + 3 个 0 结尾串 = 63 恰好读完）。
            packet.ReadUInt32("Unk0");
            packet.ReadPackedGuid128("Guid");
            packet.ReadUInt32("VirtualRealmAddress");
            packet.ReadUInt32("Unk1");
            for (var j = 0; j < 3; ++j)
            {
                var bytes = new System.Collections.Generic.List<byte>();
                while (packet.CanRead())
                {
                    var b = packet.ReadByte();
                    if (b == 0)
                        break;
                    bytes.Add(b);
                }
                packet.AddValue("Text", System.Text.Encoding.UTF8.GetString(bytes.ToArray()), j);
            }
        }


        // 服务端 BankPackets.cpp AutoBankItem::Read：Inv(2 位数量 + N×(u8 ContainerSlot, u8 Slot))
        // + BankType(u8) + Bag(u8) + Slot(u8)。实测 4 字节：00 00 FF 2B = count 0, BankType 0, Bag -1, Slot 43。
        [Parser(Opcode.CMSG_AUTOBANK_ITEM)]
        public static void HandleAutoBankItem(Packet packet)
        {
            var count = (int)packet.ReadBits("ItemCount", 2);
            packet.ResetBitReader();
            for (var i = 0; i < count; ++i)
            {
                packet.ReadByte("ContainerSlot", i);
                packet.ReadByte("Slot", i);
            }

            packet.ReadByte("BankType");
            packet.ReadSByte("Bag");
            packet.ReadByte("Slot");
        }

        // 实测 15 字节 = MailID(u32) + Unk(u16) + SenderGUID(packed guid128)。
        // 服务端 MailPackets.cpp MailReturnToSender::Read 只读 MailID + SenderGUID（13 字节），
        // 官方客户端多带 2 字节，字段语义未知，按原值保留。
        [Parser(Opcode.CMSG_MAIL_RETURN_TO_SENDER)]
        public static void HandleMailReturnToSender(Packet packet)
        {
            packet.ReadUInt32("MailID");
            packet.ReadUInt16("Unk");
            packet.ReadPackedGuid128("SenderGUID");
        }

        // 服务端 MiscPackets.cpp SetCurrencyFlags::Read：CurrencyID(u32) + Flags(u8)，实测 5 字节。
        [Parser(Opcode.CMSG_SET_CURRENCY_FLAGS)]
        public static void HandleSetCurrencyFlags(Packet packet)
        {
            packet.ReadInt32("CurrencyID");
            packet.ReadByte("Flags");
        }

        // 服务端 MiscPackets.cpp EnableBarberShop::Write：仅 CustomizationFeatureMask(u32)。
        [Parser(Opcode.SMSG_ENABLE_BARBER_SHOP)]
        public static void HandleEnableBarberShop(Packet packet)
        {
            packet.ReadUInt32("CustomizationFeatureMask");
        }

        // ChatMessage::Read：Language(u32) + Text 长度 11 位 + 文本。实测 7 字节 = 07 00 00 00 00 20 31。
        [Parser(Opcode.CMSG_CHAT_MESSAGE_SAY)]
        [Parser(Opcode.CMSG_CHAT_MESSAGE_PARTY)]
        [Parser(Opcode.CMSG_CHAT_MESSAGE_RAID)]
        [Parser(Opcode.CMSG_CHAT_MESSAGE_RAID_WARNING)]
        [Parser(Opcode.CMSG_CHAT_MESSAGE_INSTANCE_CHAT)]
        public static void HandleClientChatMessageForever(Packet packet)
        {
            packet.ReadInt32E<Language>("Language");
            var len = packet.ReadBits(11);
            packet.ReadWoWString("Text", len);
        }

        // Forever 客户端在 CMSG_WHO / CMSG_LOGOUT_REQUEST 上有 0 字节空包，原 handler 硬读字段会抛异常。
        [Parser(Opcode.CMSG_WHO)]
        public static void HandleWhoForever(Packet packet)
        {
            if (packet.Length == 0)
                return;
            V8_0_1_27101.Parsers.MiscellaneousHandler.HandleWhoRequest(packet);
        }

        [Parser(Opcode.CMSG_LOGOUT_REQUEST)]
        public static void HandleLogoutRequestForever(Packet packet)
        {
            if (packet.Length != 0)
                packet.ReadBit("Unk");
        }

        // 71037 实测 12 字节 = packed guid128(8) + uint32；与 3.80.2 模块的同名 handler 结构一致，
        // 但 70938 的 fallback 链（70938 → 70888 → … → 69876）到不了 69137 模块，故在此登记。
        [Parser(Opcode.SMSG_MOVE_DISABLE_DOUBLE_JUMP)]
        public static void HandleMoveDisableDoubleJump(Packet packet)
        {
            packet.ReadPackedGuid128("MoverGUID");
            packet.ReadInt32("SequenceIndex");
        }

        // 71037/70959 实测 254 字节 = count(u32) + count × 50 字节定长记录：
        //   packed guid128 + 2 × uint64 + uint32 + uint64(Time) + uint32 + uint32 + uint32 + uint8
        // 5 × 50 + 4 = 254 恰好读完（逐条核对过 5 条记录的 guid 掩码与字节数）。
        [Parser(Opcode.SMSG_UNKNOWN_470366)]
        public static void HandleUnknown470366(Packet packet)
        {
            var count = packet.ReadUInt32("Count");

            // 固定 50 字节记录的变体（4 + count*50 恰好等于包长）才按结构读；
            // 71139 另有 2604 字节变体（count=50，记录 50/52 字节不等），无自洽切分，原样保留。
            if (4 + (long)count * 50 != packet.Length)
            {
                ReadRemaining(packet, "Data");
                return;
            }

            for (var i = 0; i < count; ++i)
            {
                packet.ReadPackedGuid128("Guid", i);
                packet.ReadUInt64("Unk0", i);
                packet.ReadUInt64("Unk1", i);
                packet.ReadUInt32("Unk2", i);
                packet.ReadUInt64("Time", i);
                packet.ReadUInt32("Unk3", i);
                packet.ReadUInt32("Value", i);
                packet.ReadUInt32("Unk4", i);
                packet.ReadByte("Unk5", i);
            }
        }

        // 71037 实测两种长度：6 字节 = 空 guid(2B 掩码) + uint32；12 字节 = packed guid128 + uint32。
        [Parser(Opcode.CMSG_UNKNOWN_4400C5)]
        public static void HandleUnknown4400C5(Packet packet)
        {
            packet.ReadPackedGuid128("Guid");
            packet.ReadUInt32("Value");
        }

        // 71037 实测 5 字节，全 0。字段语义未知，按 uint32 + uint8 原样保留结构。
        [Parser(Opcode.CMSG_UNKNOWN_4401B3)]
        public static void HandleUnknown4401B3(Packet packet)
        {
            packet.ReadUInt32("Value");
            packet.ReadByte("Unk");
        }

        // 71037 实测 1 字节。
        [Parser(Opcode.CMSG_UNKNOWN_4401B4)]
        public static void HandleUnknown4401B4(Packet packet)
        {
            packet.ReadByte("Value");
        }

        // 71037 实测 0 字节空包。
        [Parser(Opcode.CMSG_UNKNOWN_4401B5)]
        public static void HandleUnknown4401B5(Packet packet)
        {
        }

        // 71139 实测：uint8（UTF-16 字节数，恒为字符串长度的 2 倍）+ UTF-8 字符串。
        // 样本 22 字节 = 1 + 21（len=0x2A=42），28 字节 = 1 + 27（len=0x36=54）；内容是频道名。
        [Parser(Opcode.CMSG_UNKNOWN_2D0012)]
        public static void HandleUnknown2D0012(Packet packet)
        {
            var byteCount = packet.ReadByte("ByteCount");
            packet.ReadWoWString("ChannelName", byteCount / 2);
        }

        // 71139 实测 0 字节空包。
        [Parser(Opcode.CMSG_UNKNOWN_3E031D)]
        public static void HandleUnknown3E031D(Packet packet)
        {
        }

        // 71139 实测 32 字节 = uint8(0x80) + guid128(9) + uint32 + uint32 + uint16 + Vector3(12)。
        [Parser(Opcode.SMSG_UNKNOWN_4700F9)]
        public static void HandleUnknown4700F9(Packet packet)
        {
            packet.ReadByte("Flags");
            packet.ReadPackedGuid128("Guid");
            packet.ReadUInt32("Unk0");
            packet.ReadUInt32("Unk1");
            packet.ReadUInt16("Unk2");
            packet.ReadVector3("Position");
        }

        // 各出现 1 次且服务端 Opcodes.h 无定义，字段切分无从对照，原始保留。
        [Parser(Opcode.CMSG_UNKNOWN_440106)]
        public static void HandleUnknown440106(Packet packet)
        {
            ReadRemaining(packet, "Data");
        }

        [Parser(Opcode.CMSG_UNKNOWN_4400AF)]
        public static void HandleUnknown4400AF(Packet packet)
        {
            ReadRemaining(packet, "Data");
        }

        // 71139 实测 1 字节（0x40）。
        [Parser(Opcode.CMSG_UNKNOWN_440032)]
        public static void HandleUnknown440032(Packet packet)
        {
            packet.ReadByte("Value");
        }

        // 71139 实测 325 字节：客户端聊天/日志上报，载荷里是 "Type: [6], Channel: [], Player Name: [...]" 之类的
        // 纯文本诊断串；服务端 Opcodes.h 无定义，字段切分无从对照，首字节为标志位，其余原样保留。
        [Parser(Opcode.CMSG_UNKNOWN_44009A)]
        public static void HandleUnknown44009A(Packet packet)
        {
            packet.ReadByte("Flags");
            ReadRemaining(packet, "ReportData");
        }

        // 71037 实测 339 字节：客户端硬件信息上报（CPU/GPU/主板型号 + 日期，纯 ASCII 拼接）。
        // 服务端 Opcodes.h 无此包定义，字段切分无从对照；首 4 字节为组数(8)，
        // 其余按原始字节完整保留，不编造字段。
        [Parser(Opcode.CMSG_UNKNOWN_440115)]
        public static void HandleUnknown440115(Packet packet)
        {
            packet.ReadUInt32("FieldCount");
            ReadRemaining(packet, "SystemInfo");
        }
    }
}
