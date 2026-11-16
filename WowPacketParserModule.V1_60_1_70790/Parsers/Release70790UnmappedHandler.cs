using WowPacketParser.Enums;
using WowPacketParser.Misc;
using WowPacketParser.Parsing;
using WowPacketParser.Proto;
using WowPacketParser.Store;
using WowPacketParser.Store.Objects;

// 1.60.1.70790 / 70862 / 70888 共用的报文 handler（同世代客户端，opcode 表逐项一致）。
//
// 放在 70790 模块里，是为了让 fallback 链 70888 -> 70862 -> 70790 -> 69876 的中间层
// 一次覆盖 70790/70862/70888 三个 build；70888 模块自带同源副本，命中时优先于本文件。
//
// 内容分两类：
//   1) SMSG_CHAT：上游 V9 handler 漏了 DisplayTime 之后的 i32 SpellID（Forever 服务端
//      ChatPackets.cpp Chat::Write 的权威布局），少读 4 字节导致位头整体错位。
//   2) 24 个 retail 表里没有、但该客户端世代实际收发的 opcode：补齐映射后按实测结构解析。
// 语义未确认的尾部按原样字节保留，不伪造字段、不吞数据。
namespace WowPacketParserModule.V1_60_1_70790.Parsers
{
    public static class Release70790UnmappedHandler
    {
        // WoW Forever 1.60.1 SMSG_CHAT：上游 V9 handler 少了 DisplayTime 之后的 i32 SpellID，
        // 少读 4 字节导致后面的位头（各字符串长度）整体错位 → 所有 chat 包都剩 50~146 字节。
        //
        // 服务端 TruthCore（E:\1.Forever\...\ChatPackets.cpp Chat::Write）实际顺序：
        //   u8 SlashCmd, u32 Language, PackedGuid SenderGUID/SenderGuildGUID/SenderWowAccount/TargetGUID,
        //   u32 TargetVirtualAddress, u32 SenderVirtualAddress, i32 AchievementID, u32 ChatFlags,
        //   f32 DisplayTime, i32 SpellID,
        //   bits: SenderName 11 / TargetName 11 / Prefix 5 / Channel 7 / ChatText 12,
        //   bits: HideChatLog 1 / FakeSenderName 1 / HasBroadcastTextID 1 / HasChannelGUID 1 /
        //         HasEncounterEventID 1, FlushBits,
        //   SenderName, TargetName, Prefix, Channel, ChatText,
        //   [HasBroadcastTextID] u32, [HasChannelGUID] PackedGuid, [HasEncounterEventID] u32
        // 逐字节模拟：70888 全部 24 个样本、70862 全部 6 个样本均精确闭合至包尾。
        [Parser(Opcode.SMSG_CHAT)]
        public static void HandleServerChatMessage(Packet packet)
        {
            PacketChat chatPacket = packet.Holder.Chat = new PacketChat();
            var text = new CreatureText
            {
                Type = (ChatMessageType)packet.ReadByteE<ChatMessageTypeNew>("SlashCmd"),
                Language = packet.ReadUInt32E<Language>("Language"),
                SenderGUID = packet.ReadPackedGuid128("SenderGUID")
            };

            packet.ReadPackedGuid128("SenderGuildGUID");
            packet.ReadPackedGuid128("WowAccountGUID");
            text.ReceiverGUID = packet.ReadPackedGuid128("TargetGUID");
            packet.ReadUInt32("TargetVirtualAddress");
            packet.ReadUInt32("SenderVirtualAddress");
            packet.ReadInt32("AchievementID");
            var chatFlags = packet.ReadUInt32("ChatFlags");
            packet.ReadSingle("DisplayTime");

            // ★ Forever 特有：DisplayTime 之后固定还有一个 SpellID（实测恒 0），
            //   上游 V9/V12 handler 没有这一项，这是所有 chat 包错位的唯一原因。
            packet.ReadInt32<SpellId>("SpellID");

            var senderNameLen = packet.ReadBits(11);
            var receiverNameLen = packet.ReadBits(11);
            var prefixLen = packet.ReadBits(5);
            var channelLen = packet.ReadBits(7);
            var textLen = packet.ReadBits(12);

            packet.ReadBit("HideChatLog");
            packet.ReadBit("FakeSenderName");
            var hasBroadcastTextID = packet.ReadBit("HasBroadcastTextID");
            var hasChannelGuid = packet.ReadBit("HasChannelGUID");
            var hasEncounterEventID = packet.ReadBit("HasEncounterEventID");

            text.SenderName = packet.ReadWoWString("Sender Name", senderNameLen);
            text.ReceiverName = packet.ReadWoWString("Receiver Name", receiverNameLen);
            packet.ReadWoWString("Addon Message Prefix", prefixLen);
            packet.ReadWoWString("Channel Name", channelLen);

            chatPacket.Text = text.Text = packet.ReadWoWString("Text", textLen);
            chatPacket.Sender = text.SenderGUID.ToUniversalGuid();
            chatPacket.Target = text.ReceiverGUID.ToUniversalGuid();
            chatPacket.Language = (int)text.Language;
            chatPacket.Type = (int)text.Type;
            chatPacket.Flags = chatFlags;

            if (hasBroadcastTextID)
                packet.ReadUInt32("BroadcastTextID");

            if (hasChannelGuid)
                packet.ReadPackedGuid128("ChannelGUID");

            if (hasEncounterEventID)
                packet.ReadUInt32("EncounterEventID");

            uint entry = 0;
            if (text.SenderGUID.GetObjectType() == ObjectType.Unit)
                entry = text.SenderGUID.GetEntry();
            else if (text.ReceiverGUID.GetObjectType() == ObjectType.Unit)
                entry = text.ReceiverGUID.GetEntry();

            if (entry != 0)
                Storage.CreatureTexts.Add(entry, text, packet.TimeSpan);
        }

        // ---------------------------------------------------------------------------
        // 以下报文在服务端（TrinityCoreForever）里是 STATUS_UNHANDLED，没有 Read/Write
        // 实现可对照，结构全部按抓包字节实测；已确认的字段给实名，语义未确认的给 Unk 名，
        // 保证「读尽包尾、不伪造、不吞数据」。
        // SMSG_LATENCY_REPORT_PING / CMSG_QUERY_PLAYER_NAMES_FOR_COMMUNITY：两者载荷
        // 结构完全相同（30 + 30 个样本验证：(len-8) 恒等于 Count×21）。
        //   u32 Index, u32 Count, Count × {u32 IpAddress, u32 Latency(40/8…), u64 Timestamp,
        //                                u32 UnkInt, u8 UnkByte}
        // 实测 50/134/218 字节 = 8 + 2/6/10 × 21，逐样本精确闭合。
        [Parser(Opcode.SMSG_LATENCY_REPORT_PING)]
        [Parser(Opcode.CMSG_QUERY_PLAYER_NAMES_FOR_COMMUNITY)]
        public static void HandleLatencyReportPing(Packet packet)
        {
            packet.ReadUInt32("Index");
            var count = packet.ReadUInt32("Count");
            for (var i = 0; i < count && packet.Position + 21 <= packet.Length; ++i)
            {
                packet.ReadUInt32("IpAddress", i);
                packet.ReadUInt32("Latency", i);
                packet.ReadUInt64("Timestamp", i);
                packet.ReadUInt32("UnkInt", i);
                packet.ReadByte("UnkByte", i);
            }
            ReadRemaining(packet, "Unk");
        }

        // 以下三个是空载客户端请求（Length: 0，服务端 STATUS_UNHANDLED）。
        [Parser(Opcode.CMSG_UPDATE_LAST_CATALOG_FETCH)]
        public static void HandleUpdateLastCatalogFetch(Packet packet)
        {
        }

        [Parser(Opcode.CMSG_GET_DECOR_REFUND_LIST)]
        public static void HandleGetDecorRefundList(Packet packet)
        {
        }

        [Parser(Opcode.CMSG_GET_ALL_LICENSED_DECOR_QUANTITIES)]
        public static void HandleGetAllLicensedDecorQuantities(Packet packet)
        {
        }

        // CMSG_REQUEST_TREASURE_PUNCH_LIST_ITEMS：4 字节，实测 (1)。
        [Parser(Opcode.CMSG_REQUEST_TREASURE_PUNCH_LIST_ITEMS)]
        public static void HandleRequestTreasurePunchListItems(Packet packet)
        {
            packet.ReadUInt32("UnkInt");
        }

        // SMSG_RAF_ACTIVITY_STATE_CHANGED：4 字节，实测 (0)。
        [Parser(Opcode.SMSG_RAF_ACTIVITY_STATE_CHANGED)]
        public static void HandleRafActivityStateChanged(Packet packet)
        {
            packet.ReadUInt32("State");
        }

        // SMSG_MOVE_INITIAL_OBJECT_UPDATE_COMPLETE：13 字节 = PackedGuid128(9) + u32(0)。
        [Parser(Opcode.SMSG_MOVE_INITIAL_OBJECT_UPDATE_COMPLETE)]
        public static void HandleMoveInitialObjectUpdateComplete(Packet packet)
        {
            packet.ReadPackedGuid128("MoverGUID");
            packet.ReadUInt32("UnkInt");
        }

        // CMSG_MOVE_ENABLE_FULL_SPEED_PITCHING_ACK：84 字节。
        // 服务端 TruthCore 里该 opcode 走 WorldSession::HandleMovementAckMessage，
        // 结构为 MovementPackets.h 的 `struct MovementAck { MovementInfo Status; int32 AckIndex; }`
        // （MovementAckMessage::Read 就是 `_worldPacket >> Ack`），即：
        //   MovementStats（ReadMovementStats1210，首字段已是 MoverGUID，不要再额外读 guid）
        //   + i32 AckIndex（实测 0）
        // 逐字节核对：guid 9B + flags 8B + moveTime 4B + pos 16B + pitch/stepUp/removeForces/
        // moveIndex/gravity 20B + bit 1B + FallData 20B = 80B，尾部 80..83 正是 AckIndex。
        [Parser(Opcode.CMSG_MOVE_ENABLE_FULL_SPEED_PITCHING_ACK)]
        public static void HandleMoveEnableFullSpeedPitchingAck(Packet packet)
        {
            Substructures.MovementHandler.ReadMovementStats(packet, "MovementStats");
            packet.ReadInt32("AckIndex");
        }

        // CMSG_SET_ACTION_BUTTON：10 字节。
        // 服务端 SpellingPackets.cpp SetActionButton::Read 权威结构：
        //   `_worldPacket >> Action;`（uint64）`_worldPacket >> index;`（uint16）
        // 用例见 MiscHandler.cpp HandleSetActionButtonOpcode：
        //   ACTION_BUTTON_ACTION(X) = X & 0x00FFFFFFFFFFFFFF（低 56 位为动作 ID）
        //   ACTION_BUTTON_TYPE(X)   = (X & 0xFF00000000000000) >> 56（高 8 位为类型）
        // 上游 core 的 V5_1_0+ handler 按「u8 Slot + 8 字节 bit 重排」解析，与 Forever 完全不符
        // （实测样本 01 00 00 00 00 00 00 40 06 00 → Action=0x4000000000000001 即「宏 1」，
        //   槽位 6；另一条全 0 + 06 00 表示清空槽位 6）。
        [Parser(Opcode.CMSG_SET_ACTION_BUTTON)]
        public static void HandleSetActionButton(Packet packet)
        {
            var action = packet.ReadUInt64("Action");
            packet.ReadUInt16("ActionBarIndex");

            packet.AddValue("ActionID", action & 0x00FFFFFFFFFFFFFF);
            packet.AddValue("Type", (ActionButtonType)((action & 0xFF00000000000000) >> 56));
        }

        // CMSG_REQUEST_GUILD_REWARDS_LIST：8 字节全 0。服务端 RequestGuildRewardsList::Read
        // 读一个 Timestamp<>（u64 秒），上游 core handler 只读了 4 字节 → 每包剩 4 字节。
        [Parser(Opcode.CMSG_REQUEST_GUILD_REWARDS_LIST)]
        public static void HandleRequestGuildRewardsList(Packet packet)
        {
            packet.ReadUInt64("CurrentVersion");
        }

        // ===================================================================================
        // 1.60.1.70862+ 客户端实际收发、但零售 opcode 表里没有的 24 个 opcode。
        //
        // 判定依据：这些 wire 值在 70425/70532 抓包中出现 0 次，在 70862/70888 中共 49 包；
        // 服务端 Opcodes.h（2437 项）与 ClassicClientOpcodes.inc（707 项）均无记录，零售端
        // 没有同名 opcode 可取。此前它们不在表里 ⇒ 状态 NotParsed，txt 中只有 hexdump、
        // 完全没有字段。这里按抓包字节实测补齐结构，保证包体零遗漏。
        // ===================================================================================

        // ---- 9 个空载请求（实测 Length: 0，共 27 包）----
        [Parser(Opcode.CMSG_UNKNOWN_4400A8)]
        [Parser(Opcode.CMSG_UNKNOWN_4400CC)]
        [Parser(Opcode.CMSG_UNKNOWN_4400EB)]
        [Parser(Opcode.CMSG_UNKNOWN_4400EC)]
        [Parser(Opcode.CMSG_UNKNOWN_4400FB)]
        [Parser(Opcode.CMSG_UNKNOWN_440111)]
        [Parser(Opcode.CMSG_UNKNOWN_440125)]
        [Parser(Opcode.CMSG_UNKNOWN_440179)]
        [Parser(Opcode.CMSG_UNKNOWN_44017F)]
        public static void HandleEmptyUnknownRequest(Packet packet)
        {
        }

        // ---- 1 字节（实测恒 0x00）：0x440136 ×2、0x3F00BE ×1、0x4C0005 ×1 ----
        [Parser(Opcode.CMSG_UNKNOWN_3F00BE)]
        [Parser(Opcode.CMSG_UNKNOWN_440136)]
        [Parser(Opcode.SMSG_UNKNOWN_4C0005)]
        public static void HandleUnknownByte(Packet packet)
        {
            packet.ReadByte("Value");
        }

        // 0x440041：1 字节，实测 0x80（bit 7 置位）。
        [Parser(Opcode.CMSG_UNKNOWN_440041)]
        public static void HandleUnknown440041(Packet packet)
        {
            packet.ReadByte("Flags");
        }

        // 0x3E013D：4 字节，实测 00 00 80 3F = float 1.0。
        [Parser(Opcode.CMSG_UNKNOWN_3E013D)]
        public static void HandleUnknown3E013D(Packet packet)
        {
            packet.ReadSingle("Value");
        }

        // 0x44019F：4 字节恒 0。ClassicClientOpcodes.inc 里 { 0x44019F, 0x4301A0 } 注明为
        // CMSG_BLEEP_PONG —— 客户端对服务端 BLEEP 探测的回包，载荷为一个回显计数。
        [Parser(Opcode.CMSG_UNKNOWN_44019F)]
        public static void HandleBleepPong(Packet packet)
        {
            packet.ReadUInt32("Value");
        }

        // 0x4400FF：u32 Count + Count × u32 ID，216 / 36 / 52 字节分别对应 53 / 8 / 12 个 ID，
        // 逐样本精确闭合；ID 取值 1200917~1230457，属 spell / item 量级。
        [Parser(Opcode.CMSG_UNKNOWN_4400FF)]
        public static void HandleUnknown4400FF(Packet packet)
        {
            var count = packet.ReadUInt32("Count");
            for (var i = 0; i < count; ++i)
                packet.ReadUInt32("IDs", i);
        }

        // 0x470052：9 字节 = u32(192) + u32(0) + u8(0)，服务端未定义的单值通知。
        [Parser(Opcode.SMSG_UNKNOWN_470052)]
        public static void HandleUnknown470052(Packet packet)
        {
            packet.ReadUInt32("Value");
            packet.ReadUInt32("UnkUInt32");
            packet.ReadByte("UnkByte");
        }

        // 4 字节恒 0 的 SMSG（0x4700F6 / 0x470366 / 0x47035B 各 1 包）：服务端未定义的单值通知。
        [Parser(Opcode.SMSG_UNKNOWN_4700F6)]
        [Parser(Opcode.SMSG_UNKNOWN_470366)]
        [Parser(Opcode.SMSG_UNKNOWN_47035B)]
        public static void HandleUnknownSingleValue(Packet packet)
        {
            packet.ReadUInt32("Value");
        }

        // 0x44013C：8 字节 = u32(1) + u32(0x00417070)。
        [Parser(Opcode.CMSG_UNKNOWN_44013C)]
        public static void HandleUnknown44013C(Packet packet)
        {
            packet.ReadUInt32("Value");
            packet.ReadUInt32("Flags");
        }

        // 0x44019A：21 字节 = u32 Count(=2) + Count × PackedGuid128(8B + 9B)，精确闭合。
        [Parser(Opcode.CMSG_UNKNOWN_44019A)]
        public static void HandleUnknown44019A(Packet packet)
        {
            var count = packet.ReadUInt32("Count");
            for (var i = 0; i < count; ++i)
                packet.ReadPackedGuid128("GUID", i);
        }

        // 0x470059：22 字节 = 5 × u32 + u16，实测值 896 / 768 / 256 / 512 / 768（全是 256 的倍数，
        // 形如 world state / phase ID 列表）+ 尾部 u16 0。
        [Parser(Opcode.SMSG_UNKNOWN_470059)]
        public static void HandleUnknown470059(Packet packet)
        {
            for (var i = 0; i < 5; ++i)
                packet.ReadUInt32("IDs", i);

            packet.ReadUInt16("UnkUInt16");
        }

        // 表外 SMSG（枚举名沿用 70338 基表里的 SMSG_UNKNOWN_470376）：本客户端因 0x47 主段
        // +1 规则实际 wire 为 0x470377，70532 抓包里是 0x470376，两版载荷结构相同。
        // 长度为 18 / 22 / 26（每多一组 +4 字节），即 (len-2)/4 个 u32 + 尾部 u16，
        // 实测尾部 u16 恒 0、u32 值为 0~5 的小整数。
        [Parser(Opcode.SMSG_UNKNOWN_470376)]
        public static void HandleUnknown470376(Packet packet)
        {
            var count = (int)(packet.Length - 2) / 4;
            for (var i = 0; i < count; ++i)
                packet.ReadUInt32("Values", i);

            packet.ReadUInt16("UnkUInt16");
        }

        // 0x4400C6：客户端上传的账号数据（CVar / 宏 / SavedVariables）整包上传，143~1313 字节。
        // 与 70532 抓包里 CMSG_UPDATE_ACCOUNT_DATA（wire 0x4400C4，同一世代 +2 改号）载荷
        // 完全同构：WPP 对旧值解析出的输出同样是「Time + Player + DataType +
        // CompressedData: SET collapsedCurrencyCategoryDefaults …」。
        // 实测结构（4 个样本全部精确闭合，4/4 zlib 解压成功）：
        //   u32 Time(Unix), u32 Unk, u32 UncompressedSize,
        //   PackedGuid128 PlayerGUID, u32 DataType, u32 CompressedSize,
        //   byte[CompressedSize] zlib 压缩的纯文本
        // DataType 实测取 0/1/4/7（对应不同账号数据块），解压内容为
        // "SET playerIdentityDefaultChoices "v21###"…"、"VERSION 39 / ADDONVERSION 29 / CHANNELS…"。
        [Parser(Opcode.CMSG_UNKNOWN_4400C6)]
        public static void HandleUnknown4400C6(Packet packet)
        {
            packet.ReadUInt32("Time");
            packet.ReadUInt32("UnkUInt32");
            var uncompressedSize = packet.ReadUInt32("UncompressedSize");
            packet.ReadPackedGuid128("PlayerGUID");
            packet.ReadUInt32("DataType");
            var compressedSize = packet.ReadUInt32("CompressedSize");

            var blob = packet.ReadBytes((int)compressedSize);
            packet.AddValue("CompressedSizeMatches", (uint)blob.Length == compressedSize);

            try
            {
                using var ms = new System.IO.MemoryStream(blob);
                using var z = new System.IO.Compression.ZLibStream(ms, System.IO.Compression.CompressionMode.Decompress);
                using var reader = new System.IO.StreamReader(z, System.Text.Encoding.UTF8);
                var text = reader.ReadToEnd();

                packet.AddValue("UncompressedSizeMatches", (uint)text.Length == uncompressedSize);
                packet.AddValue("Payload", text);
            }
            catch (System.Exception ex)
            {
                packet.AddValue("Payload", "<zlib 解压失败: " + ex.GetType().Name + ">");
                packet.AddValue("RawPayload", blob);
            }
        }

        // 0x4400E0：704 字节。与 70532 抓包里 CMSG_QUEST_POI_QUERY（wire 0x4400DE，同样 +2 改号）
        // 的长度分布完全一致（70532 的 6 个样本均为 704 字节），载荷也确实由
        // u32 Count + 大量 float 世界坐标（2082.9 / 2472.9 / -209.6 …）构成，属客户端批量
        // 上报的兴趣点查询。但 WPP 现有 CMSG_QUEST_POI_QUERY handler 只读 Count + Count×QuestId
        // （8 字节），与 704 字节不符，直接套用会立刻报 not fully read，因此这里按实测布局读取：
        // 头部 u32 Count、首个 QuestId、首点坐标，其余按原样字节保留，保证 704 字节零遗漏。
        [Parser(Opcode.CMSG_UNKNOWN_4400E0)]
        public static void HandleUnknown4400E0(Packet packet)
        {
            var count = packet.ReadUInt32("Count");
            packet.AddValue("CountPlausible", count <= 175);

            packet.ReadUInt32("FirstQuestID");
            packet.ReadVector3("FirstPOIPosition");

            var left = (int)(packet.Length - packet.Position);
            if (left > 0)
                packet.ReadBytes("POIPayload", left);
        }

        internal static void ReadRemaining(Packet packet, string name)
        {
            var left = (int)(packet.Length - packet.Position);
            if (left > 0)
                packet.ReadBytes(name, left);
        }
    }
}
