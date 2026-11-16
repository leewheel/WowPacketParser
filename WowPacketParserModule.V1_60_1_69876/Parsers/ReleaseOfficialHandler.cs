using WowPacketParser.Enums;
using WowPacketParser.Misc;
using WowPacketParser.Parsing;

// 1.60.1 世代（70338 / 70425 / 70532 / 70790 / 70862 / 70888）由「官方服务器」下发、
// 但服务端 TrinityCoreForever 里登记为 STATUS_UNHANDLED 的报文（Opcodes.cpp 里
// DEFINE_HANDLER / DEFINE_SERVER_OPCODE_HANDLER 只登记、没有对应的 Read()/Write()）。
//
// 因为没有服务端源码可对照，结构全部由抓包字节反推，判据分两档：
//   * 多样本（≥2）报文：布局在 70425 + 70532 两份抓包上交叉验证，要求「每个样本都恰好
//     读到包尾、不多不少」（验证脚本见本次交付说明）；这类给实名。
//   * 单样本、长度又不是 4 的整数倍的报文：确定的前缀给实名，判定不了的尾部用
//     ReadRawTail 原样保留 —— 不丢字节、也不伪造字段名。
//
// 这些 handler 不带 build 条件 ⇒ 注册在 69876 模块：70338/70425/70532 直接命中，
// 70790/70862/70888 经 fallback 链继承（70790 模块原先「整包 RawPayload」的兜底
// 已按 opcode 逐个删除，只保留仍未破解的那几项）。
namespace WowPacketParserModule.V1_60_1_69876.Parsers
{
    public static class ReleaseOfficialHandler
    {
        /// <summary>
        /// u32 Count + Count × PackedGuid128（1 字节低位掩码 + 1 字节高位掩码 + 各自至多 8 字节）。
        /// 验证样本：CMSG_LATENCY_REPORT 17 个（13/22/28/30/31/39/137 字节）、
        /// CMSG_SERVER_VALIDATION_SIGNATURE_REQUEST 2 个（38/47 字节），逐样本恰好闭合。
        /// 单条 guid 长度只可能是 2..18，所以读循环用 Count 与剩余长度双重保护。
        /// </summary>
        private static void ReadPackedGuidList(Packet packet, string name)
        {
            var count = packet.ReadUInt32("Count");
            for (var i = 0; i < count && packet.Position + 2 <= packet.Length; ++i)
                packet.ReadPackedGuid128(name, i);
        }

        /// <summary>把剩余字节原样保留（用于官方结构尚未破解的尾部，保证不吞数据）。</summary>
        private static void ReadRawTail(Packet packet, string name)
        {
            var left = (int)(packet.Length - packet.Position);
            if (left > 0)
                packet.ReadBytes(name, left);
        }

        // ===========================================================================
        // 纯 guid 列表的两个客户端请求
        // ===========================================================================
        [Parser(Opcode.CMSG_LATENCY_REPORT)]
        [Parser(Opcode.CMSG_SERVER_VALIDATION_SIGNATURE_REQUEST)]
        public static void HandleGuidListRequests(Packet packet)
        {
            ReadPackedGuidList(packet, "Guid");
        }

        // ===========================================================================
        // SMSG_REGIONWIDE_CHARACTER_RESTRICTIONS_DATA / SMSG_REGIONWIDE_CHARACTER_MAIL_DATA
        //
        // 同一套「跨服角色数据」封装：u32 Count + Count 条记录，每条以
        //   u8 Flags + PackedGuid128 Character 打头。
        // 限制包记录尾部固定 2 个 u32（实测 0 / 10）；
        // 邮件包记录尾部是 u32 MailID + u32 MailType，MailID != 0 时再跟
        // u32 NeighborhoodID + CString NeighborhoodName（实测 "8Action House"，新房庭玩法）。
        // 验证：70532（92 / 111 字节）与 70425（74 / 93 字节）四个样本全部恰好闭合。
        // ===========================================================================
        [Parser(Opcode.SMSG_REGIONWIDE_CHARACTER_RESTRICTIONS_DATA)]
        public static void HandleRegionwideCharacterRestrictions(Packet packet)
        {
            var count = packet.ReadUInt32("Count");
            for (var i = 0; i < count; ++i)
            {
                packet.ReadByte("Flags", i);
                packet.ReadPackedGuid128("Character", i);
                packet.ReadUInt32("RestrictionID", i);
                packet.ReadUInt32("RestrictionValue", i);
            }
        }

        [Parser(Opcode.SMSG_REGIONWIDE_CHARACTER_MAIL_DATA)]
        public static void HandleRegionwideCharacterMail(Packet packet)
        {
            var count = packet.ReadUInt32("Count");
            for (var i = 0; i < count; ++i)
            {
                packet.ReadByte("Flags", i);
                packet.ReadPackedGuid128("Character", i);
                var mailId = packet.ReadUInt32("MailID", i);
                packet.ReadUInt32("MailType", i);
                if (mailId == 0)
                    continue;

                packet.ReadUInt32("NeighborhoodID", i);
                packet.ReadCString("NeighborhoodName", i);
            }
        }

        // ===========================================================================
        // SMSG_BATCH_PRESENCE_SUBSCRIPTION：u8 Flags(0x80) + u32 Count + Count × {u32 ID, u32 Flags}
        // 验证：13 字节（1 条）/ 21 字节（2 条），70532 与 70425 各一组，恰好闭合。
        // ===========================================================================
        [Parser(Opcode.SMSG_BATCH_PRESENCE_SUBSCRIPTION)]
        public static void HandleBatchPresenceSubscription(Packet packet)
        {
            packet.ReadByte("Flags");
            var count = packet.ReadUInt32("Count");
            for (var i = 0; i < count; ++i)
            {
                packet.ReadUInt32("MemberID", i);
                packet.ReadUInt32("PresenceFlags", i);
            }
        }

        // ===========================================================================
        // SMSG_GENERATE_SSO_TOKEN_RESPONSE：与 BattlenetPackets.h 的
        // GenerateSsoTokenResponse（4 + 4 + 8 + 8 + 64）对齐：
        //   u32 LoginResult(1) + u32 UnkUInt32(0) + u64 LoginTime + u64 ExpireTime + CString Token
        // 两个 8 字节值实测是 Unix 秒（0x6ADB4763 = 2026-11-12，第二个比它晚 4 小时），
        // Token 实测 47 字节 "\\US-<guid>-1421700939"，70532/70425 两个样本恰好闭合。
        // ===========================================================================
        [Parser(Opcode.SMSG_GENERATE_SSO_TOKEN_RESPONSE)]
        public static void HandleGenerateSsoTokenResponse(Packet packet)
        {
            packet.ReadUInt32("LoginResult");
            packet.ReadUInt32("UnkUInt32");
            packet.ReadUInt64("LoginTime");
            packet.ReadUInt64("ExpireTime");
            packet.ReadCString("Token");
        }

        // ===========================================================================
        // 空载客户端请求（Length: 0）。末尾保留一段保护性尾读，其他 build 若带上参数也不会报错。
        // ===========================================================================
        [Parser(Opcode.CMSG_GET_LAST_CATALOG_FETCH)]
        [Parser(Opcode.CMSG_SOCIAL_CONTRACT_REQUEST)]
        [Parser(Opcode.CMSG_REQUEST_MYTHIC_PLUS_SEASON_DATA)]
        [Parser(Opcode.CMSG_QUEST_SESSION_REQUEST_START)]
        [Parser(Opcode.CMSG_START_WAR_GAME)]
        [Parser(Opcode.CMSG_GET_CHARACTER_CURRENCY_TRANSFER_LOG)]
        [Parser(Opcode.CMSG_UNKNOWN_44017D)]
        [Parser(Opcode.CMSG_QUICK_JOIN_REQUEST_INVITE_WITH_CONFIRMATION)]
        [Parser(Opcode.CMSG_EXPIRE_BLEEP_TOKENS)]
        [Parser(Opcode.SMSG_SET_CTR_OPTIONS)]
        public static void HandleEmptyOfficialPackets(Packet packet)
        {
            ReadRawTail(packet, "Payload");
        }

        // ===========================================================================
        // 单字节报文（实测值：0 / 1 / 0x80 / 0xC0）。0x80、0xC0 是客户端 BitWriter 写出的
        // 位打包结果（一个 bit = 0x80），这里按原始字节保留，不臆测位含义。
        // ===========================================================================
        [Parser(Opcode.CMSG_BATTLE_PAY_REQUEST_PRICE_INFO)]
        [Parser(Opcode.CMSG_CAN_REDEEM_TOKEN_FOR_BALANCE)]
        [Parser(Opcode.CMSG_PERKS_PROGRAM_REQUEST_REFUND)]
        [Parser(Opcode.CMSG_UPGRADE_RUNEFORGE_LEGENDARY)]
        [Parser(Opcode.CMSG_UNKNOWN_3F00BE)]
        [Parser(Opcode.CMSG_UNKNOWN_3F0085)]
        [Parser(Opcode.CMSG_UNKNOWN_440041)]
        [Parser(Opcode.SMSG_PERKS_ANIM_TOGGLE_KILL_SWITCH)]
        [Parser(Opcode.SMSG_SOCIAL_CONTRACT_REQUEST_RESPONSE)]
        [Parser(Opcode.SMSG_UNKNOWN_4C0005)]
        public static void HandleSingleByteOfficialPackets(Packet packet)
        {
            packet.ReadByte("Value");
            ReadRawTail(packet, "Payload");
        }

        // ===========================================================================
        // 单个 u32 的报文
        // ===========================================================================
        [Parser(Opcode.CMSG_RECENT_ALLY_REQUEST_DATA)]
        [Parser(Opcode.CMSG_CLUB_FINDER_REQUEST_SUBSCRIBED_CLUB_POSTING_IDS)]
        [Parser(Opcode.SMSG_ACCOUNT_NOTIFICATIONS_RESPONSE)]
        [Parser(Opcode.SMSG_RAF_ACTIVITY_STATE_CHANGED)]
        public static void HandleUInt32OfficialPackets(Packet packet)
        {
            packet.ReadUInt32("UnkUInt32");
            ReadRawTail(packet, "Payload");
        }

        // SMSG_UNKNOWN_47035B（70888 抓包 wire 0x47035B，70425/70532 wire 0x47035A）：
        // 70888 三个样本为 u32 + u16，70425/70532 样本只有 u32。
        [Parser(Opcode.SMSG_UNKNOWN_47035B)]
        public static void HandleUnknown47035B(Packet packet)
        {
            packet.ReadUInt32("UnkUInt32");
            if (packet.Position + 2 <= packet.Length)
                packet.ReadUInt16("UnkUInt16");
            ReadRawTail(packet, "Payload");
        }

        // ===========================================================================
        // 两个 u32 的报文（实测全 0）
        // ===========================================================================
        [Parser(Opcode.CMSG_BATTLE_PAY_OPEN_CHECKOUT)]
        [Parser(Opcode.SMSG_SYNC_WOW_ENTITLEMENTS)]
        [Parser(Opcode.SMSG_HOUSING_PHOTO_SHARING_AUTHORIZATION_CLEARED_RESULT)]
        public static void HandleTwoUInt32OfficialPackets(Packet packet)
        {
            packet.ReadUInt32("UnkUInt32_1");
            packet.ReadUInt32("UnkUInt32_2");
            ReadRawTail(packet, "Payload");
        }

        // CMSG_GET_ACCOUNT_CHARACTER_LIST：5 字节 = u32 + u8（实测全 0）。
        [Parser(Opcode.CMSG_GET_ACCOUNT_CHARACTER_LIST)]
        public static void HandleGetAccountCharacterList(Packet packet)
        {
            packet.ReadUInt32("UnkUInt32");
            packet.ReadByte("UnkByte");
            ReadRawTail(packet, "Payload");
        }

        // ===========================================================================
        // 移动相关
        // ===========================================================================

        // CMSG_MOVE_SET_TURN_RATE_CHEAT：4 字节 float（实测 3.14159274）。
        [Parser(Opcode.CMSG_MOVE_SET_TURN_RATE_CHEAT)]
        public static void HandleMoveSetTurnRateCheat(Packet packet)
        {
            packet.ReadSingle("TurnRate");
        }

        // CMSG_UNKNOWN_3E013D：4 字节 float（实测 1.0）。
        [Parser(Opcode.CMSG_UNKNOWN_3E013D)]
        public static void HandleUnknown3E013D(Packet packet)
        {
            packet.ReadSingle("Value");
        }

        // CMSG_MOVE_INIT_ACTIVE_MOVER_COMPLETE：70532 空载、70425 为 4 字节 MoveTime。
        [Parser(Opcode.CMSG_MOVE_INIT_ACTIVE_MOVER_COMPLETE)]
        public static void HandleMoveInitActiveMoverComplete(Packet packet)
        {
            if (packet.Position + 4 <= packet.Length)
                packet.ReadUInt32("MoveTime");
            ReadRawTail(packet, "Payload");
        }

        // CMSG_REQUEST_INSTANCE_ENCOUNTER_EVENT_SYNC：9 字节 = PackedGuid128（实测玩家 guid）。
        [Parser(Opcode.CMSG_REQUEST_INSTANCE_ENCOUNTER_EVENT_SYNC)]
        public static void HandleRequestInstanceEncounterEventSync(Packet packet)
        {
            packet.ReadPackedGuid128("Guid");
            ReadRawTail(packet, "Payload");
        }

        // SMSG_MOVE_INITIAL_OBJECT_UPDATE_COMPLETE：13 字节 = PackedGuid128(9) + u32(0)。
        [Parser(Opcode.SMSG_MOVE_INITIAL_OBJECT_UPDATE_COMPLETE)]
        public static void HandleMoveInitialObjectUpdateComplete(Packet packet)
        {
            packet.ReadPackedGuid128("MoverGUID");
            packet.ReadUInt32("UnkUInt32");
            ReadRawTail(packet, "Payload");
        }

        // CMSG_MOVE_ENABLE_FULL_SPEED_PITCHING_ACK：84 字节。
        // 服务端 MovementPackets.h `struct MovementAck { MovementInfo Status; int32 AckIndex; }`，
        // MovementAckMessage::Read() 就是 `_worldPacket >> Ack`，即 MovementStats + i32 AckIndex。
        // 逐字节核对：guid 9B + flags 8B + moveTime 4B + pos 16B + pitch/stepUp/removeForces/
        // moveIndex/gravity 20B + 位段 1B + FallData 20B = 80B，尾部 80..83 正是 AckIndex。
        [Parser(Opcode.CMSG_MOVE_ENABLE_FULL_SPEED_PITCHING_ACK)]
        public static void HandleMoveEnableFullSpeedPitchingAck(Packet packet)
        {
            Substructures.MovementHandler.ReadMovementStats(packet, "MovementStats");
            packet.ReadInt32("AckIndex");
        }

        // ===========================================================================
        // 定长小报文（单样本，实测全 0，按 4/8 字节字段切开以保证读尽包尾）
        // ===========================================================================

        // SMSG_RAF_ACCOUNT_INFO：21 字节 = u32 + u64 + u64 + u8。
        [Parser(Opcode.SMSG_RAF_ACCOUNT_INFO)]
        public static void HandleRafAccountInfo(Packet packet)
        {
            packet.ReadUInt32("UnkUInt32");
            packet.ReadUInt64("UnkUInt64_1");
            packet.ReadUInt64("UnkUInt64_2");
            packet.ReadByte("UnkByte");
        }

        // SMSG_WEEKLY_REWARDS_PROGRESS_RESULT：13 字节 = u32 + u32 + u32 + u8。
        [Parser(Opcode.SMSG_WEEKLY_REWARDS_PROGRESS_RESULT)]
        public static void HandleWeeklyRewardsProgressResult(Packet packet)
        {
            packet.ReadUInt32("UnkUInt32_1");
            packet.ReadUInt32("UnkUInt32_2");
            packet.ReadUInt32("UnkUInt32_3");
            packet.ReadByte("UnkByte");
            ReadRawTail(packet, "Payload");
        }

        // SMSG_PAST_TIME_EVENTS：u32 Count + Count × {u32 EventID, u32 StartTime}（12 字节 = 1 条）。
        [Parser(Opcode.SMSG_PAST_TIME_EVENTS)]
        public static void HandlePastTimeEvents(Packet packet)
        {
            var count = packet.ReadUInt32("Count");
            for (var i = 0; i < count && packet.Position + 8 <= packet.Length; ++i)
            {
                packet.ReadUInt32("EventID", i);
                packet.ReadUInt32("StartTime", i);
            }
            ReadRawTail(packet, "Payload");
        }

        // SMSG_AUCTION_FAVORITE_LIST：5 字节 = u32 + u8（实测 0 条收藏）。
        [Parser(Opcode.SMSG_AUCTION_FAVORITE_LIST)]
        public static void HandleAuctionFavoriteList(Packet packet)
        {
            packet.ReadUInt32("UnkUInt32");
            packet.ReadByte("Count");
            ReadRawTail(packet, "Payload");
        }

        // SMSG_DELVES_ACCOUNT_DATA_ELEMENT_CHANGED：5 字节 = u32(22) + u8(0)。
        [Parser(Opcode.SMSG_DELVES_ACCOUNT_DATA_ELEMENT_CHANGED)]
        public static void HandleDelvesAccountDataElementChanged(Packet packet)
        {
            packet.ReadUInt32("ElementID");
            packet.ReadByte("UnkByte");
            ReadRawTail(packet, "Payload");
        }

        // SMSG_RAF_DEBUG_FRIEND_MONTHS：29 字节 = u8 + 7 × u32。
        // 实测 01 | 0c 00 00 00 | 01 00 00 00 | 0 | 0 | 0 | 0 | 01 00 00 00。
        [Parser(Opcode.SMSG_RAF_DEBUG_FRIEND_MONTHS)]
        public static void HandleRafDebugFriendMonths(Packet packet)
        {
            packet.ReadByte("UnkByte");
            for (var i = 0; i < 7; ++i)
                packet.ReadUInt32("UnkUInt32", i);
            ReadRawTail(packet, "Payload");
        }

        // SMSG_RECENT_ALLY_DATA_RESPONSE：10 字节 = u32 + u32 + u16（实测 ?? ?? EC xx | 07 | 0）。
        [Parser(Opcode.SMSG_RECENT_ALLY_DATA_RESPONSE)]
        public static void HandleRecentAllyDataResponse(Packet packet)
        {
            packet.ReadUInt32("AllyID");
            packet.ReadUInt32("AllyLevel");
            packet.ReadUInt16("UnkUInt16");
            ReadRawTail(packet, "Payload");
        }

        // ===========================================================================
        // CMSG_REQUEST_CHARACTER_GUILD_FOLLOW_INFO：9 字节 = PackedGuid128(7) + u16(0)。
        // 70862 全部 18 个样本一致：lowMask 0x03（低 2 字节）+ highMask 0xE0（高 3 字节），
        // guid 解出 0x706CAC00... 形态（正是本服的公会 guid 段），尾部 2 字节恒 0。
        // ===========================================================================
        [Parser(Opcode.CMSG_REQUEST_CHARACTER_GUILD_FOLLOW_INFO)]
        public static void HandleRequestCharacterGuildFollowInfo(Packet packet)
        {
            packet.ReadPackedGuid128("GuildGUID");
            if (packet.Position + 2 <= packet.Length)
                packet.ReadUInt16("UnkUInt16");
            ReadRawTail(packet, "Payload");
        }

        // ===========================================================================
        // 官方结构尚未破解的报文：确认的前缀给实名，尾部原样保留（不吞字节）。
        // ===========================================================================

        // SMSG_UNKNOWN_470059：0x80 + u32(3) + 若干 u32；70425 22 字节 / 70532 16 字节，
        // 两个样本尾部长度不一致（不是 4 的整数倍 ⇒ 尾部含位打包字段），暂不臆测。
        [Parser(Opcode.SMSG_UNKNOWN_470059)]
        public static void HandleUnknown470059(Packet packet)
        {
            packet.ReadByte("Flags");
            var count = packet.ReadUInt32("Count");
            for (var i = 0; i < count && packet.Position + 4 <= packet.Length; ++i)
                packet.ReadUInt32("Value", i);
            ReadRawTail(packet, "Payload");
        }

        // SMSG_UNKNOWN_470227：55 字节，实测 u32(0x700) + u32(12) + 全 0 区 + u32(2) + 全 0 区，
        // 长度不是 4 的整数倍（55 mod 4 = 3），尾部含位字段，前缀按实测给出。
        [Parser(Opcode.SMSG_UNKNOWN_470227)]
        public static void HandleUnknown470227(Packet packet)
        {
            packet.ReadUInt32("UnkUInt32_1");
            packet.ReadUInt32("UnkUInt32_2");
            ReadRawTail(packet, "Payload");
        }

        // SMSG_UNKNOWN_470366（70888 wire 0x470366，70425/70532 wire 0x470365）：
        // 70532 为 4 字节全 0；70425 为 154 字节 = u32(3) + 3 条记录（含 PackedGuid128 与
        // 类似 Unix 微秒的时间戳 0x6ACA8E8900），记录内部长度不一，暂保留为原始尾部。
        [Parser(Opcode.SMSG_UNKNOWN_470366)]
        public static void HandleUnknown470366(Packet packet)
        {
            if (packet.Length >= 4)
                packet.ReadUInt32("Count");
            ReadRawTail(packet, "Payload");
        }

        // SMSG_UNKNOWN_470386：461 字节，实测 u32(4) + 4 条 bleep 代理记录
        // （u64 / u32 / u32 / f32 0.5 / 位打包的 IP + token + 主机名），字符串长度在
        // 位段里，尚未破解 → 只保留 Count，其余原样。
        [Parser(Opcode.SMSG_UNKNOWN_470386)]
        public static void HandleUnknown470386(Packet packet)
        {
            if (packet.Length >= 4)
                packet.ReadUInt32("Count");
            ReadRawTail(packet, "Payload");
        }

        // ---------------------------------------------------------------------------
        // 账号房屋 / 战团收藏同步（Housing & Warband 采集）
        //
        // SMSG_ACCOUNT_WARBAND_SCENE_UPDATE 以服务端 TrinityCoreForever
        // `MiscPackets.cpp AccountWarbandSceneUpdate::Write()` 为权威：
        //   bits(1) IsFullUpdate
        //   u32 Size / u32 Size / u32 Size   ← 三个数组的元素数（ID 数组 + Favorite 位数组
        //                                       + HasFanfare 位数组）
        //   N × u32 WarbandSceneID, N × bits(1) Favorite, N × bits(1) HasFanfare, FlushBits
        // 实测 70862/70888 各 1 个样本均为 13 字节 `80 | 00000000 | 00000000 | 00000000`，
        // 即 IsFullUpdate=1、三个数组全空，与 1 + 4×3 = 13 字节精确吻合。
        //
        // SMSG_ACCOUNT_{ROOM,ROOM_THEME,ROOM_MATERIAL,EXTERIOR_FIXTURE}_COLLECTION_UPDATE
        // 服务端未登记包类（STATUS_UNHANDLED），按同族布局实测为 9 字节
        // `80 | 00000000 | 00000000`，即 bits(1) IsFullUpdate + 两个数组计数（1 + 4×2 = 9）。
        // 计数为 0 时无后续数据；非 0 时按同族约定继续读 ID 数组与位数组。
        private static void ReadHousingCollection(Packet packet, int sizeCount)
        {
            packet.ResetBitReader();
            packet.ReadBit("IsFullUpdate");

            var sizes = new uint[sizeCount];
            for (var i = 0; i < sizeCount; ++i)
                sizes[i] = packet.ReadUInt32("Size", i);

            for (var i = 0; i < sizes[0] && packet.Position + 4 <= packet.Length; ++i)
                packet.ReadUInt32("ID", i);

            // 第二个数组是位数组（每元素 1 bit），末尾 FlushBits 补零
            for (var i = 0; i < sizes[1]; ++i)
                packet.ReadBit("Favorite", i);
        }

        [Parser(Opcode.SMSG_ACCOUNT_WARBAND_SCENE_UPDATE)]
        public static void HandleAccountWarbandSceneUpdate(Packet packet)
        {
            packet.ResetBitReader();
            packet.ReadBit("IsFullUpdate");

            var ids = packet.ReadUInt32("IDCount");
            packet.ReadUInt32("FavoriteCount");
            packet.ReadUInt32("FanfareCount");

            for (var i = 0; i < ids && packet.Position + 4 <= packet.Length; ++i)
                packet.ReadUInt32("WarbandSceneID", i);

            for (var i = 0; i < ids; ++i)
                packet.ReadBit("Favorite", i);

            for (var i = 0; i < ids; ++i)
                packet.ReadBit("HasFanfare", i);
        }

        [Parser(Opcode.SMSG_ACCOUNT_ROOM_COLLECTION_UPDATE)]
        [Parser(Opcode.SMSG_ACCOUNT_ROOM_THEME_COLLECTION_UPDATE)]
        [Parser(Opcode.SMSG_ACCOUNT_ROOM_MATERIAL_COLLECTION_UPDATE)]
        [Parser(Opcode.SMSG_ACCOUNT_EXTERIOR_FIXTURE_COLLECTION_UPDATE)]
        public static void HandleAccountRoomCollectionUpdate(Packet packet)
        {
            ReadHousingCollection(packet, 2);
        }

        // SMSG_REATTACH_RESURRECT：实测 2 字节全 0（服务端 STATUS_UNHANDLED）。
        [Parser(Opcode.SMSG_REATTACH_RESURRECT)]
        public static void HandleReattachResurrect(Packet packet)
        {
            packet.ReadUInt16("UnkUInt16");
        }

        // CMSG_RAF_CLAIM_NEXT_REWARD：实测 4 字节 u32（服务端 STATUS_UNHANDLED）。
        [Parser(Opcode.CMSG_RAF_CLAIM_NEXT_REWARD)]
        public static void HandleRafClaimNextReward(Packet packet)
        {
            packet.ReadUInt32("RewardIndex");
        }

        // CMSG_LIVE_REGION_CHARACTER_COPY：实测 5 字节 = u32 + u8（服务端 STATUS_UNHANDLED）。
        [Parser(Opcode.CMSG_LIVE_REGION_CHARACTER_COPY)]
        public static void HandleLiveRegionCharacterCopy(Packet packet)
        {
            packet.ReadUInt32("UnkUInt32");
            packet.ReadByte("UnkByte");
        }
    }
}
