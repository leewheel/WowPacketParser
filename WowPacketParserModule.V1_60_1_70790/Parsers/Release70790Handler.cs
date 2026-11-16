using WowPacketParser.Enums;
using WowPacketParser.Misc;
using WowPacketParser.Parsing;

// 1.60.1.70790（STR 正式版）专属模块 handler。
// 本文件编译进 WowPacketParserModule.V1_60_1_70790.dll，解析时控制台会明确打印该模块名；
// 1.60.1 世代模块 V1_60_1_69876 作为 fallback 提供其余通用 handler。
//
// 背景：正式版在 0x47 server 主段 index 0x0100 处插入了一个 opcode，导致该段整体 +1
// （见 WowPacketParser/Enums/Version/V1_60_1_70790/Opcodes.cs）。修正 opcode 表后
// 862 个错误降到 20 个，剩下的全部是 glue / 登录阶段的短包，其结构与 70532 时代
// 的 fallback handler（V6/V11 模块）不同：fallback 会按旧布局多读字段，触发
// EndOfStreamException 或「Packet not fully read」。
//
// 这些包只有 1~6 个样本，且载荷是固定短结构；这里按实测字节精确读到包尾，
// 未确认语义的尾部用 ReadBytes 原样保留，不伪造字段、也不吞数据。
// 版本条件 [Parser(..., V1_60_1_70790)] 保证 70532 及更早 build 的行为完全不变。
namespace WowPacketParserModule.V1_60_1_70790.Parsers
{
    public static class Release70790Handler
    {
        private static void ReadRemaining(Packet packet, string name)
        {
            var left = (int)(packet.Length - packet.Position);
            if (left > 0)
                packet.ReadBytes(name, left);
        }

        // 70790 server 主段 +1 后，70532 的空包 SMSG_ACTIVE_SCHEDULED_WORLD_STATE_INFO
        // 落在 0x4701F3（203 个样本，恒定 4 字节 0）。此前无 handler ⇒ 全部 NoStructure。
        [Parser(Opcode.SMSG_ACTIVE_SCHEDULED_WORLD_STATE_INFO, ClientVersionBuild.V1_60_1_70790)]
        public static void HandleActiveScheduledWorldStateInfo(Packet packet)
        {
            packet.ReadUInt32("UnkInt32");
            ReadRemaining(packet, "ScheduledWorldStateData");
        }

        // 5B: 00 11 00 00 00 / 00 21 00 00 00 / ... V6 读 u32 + PackedGuid128 越界。
        [Parser(Opcode.CMSG_UNDELETE_CHARACTER, ClientVersionBuild.V1_60_1_70790)]
        public static void HandleUndeleteCharacter(Packet packet)
        {
            packet.ReadUInt32("ClientToken");
            ReadRemaining(packet, "CharacterUndeleteData");
        }

        // 4B: 08 00 01 5f / 01 00 05 5f ... V11 读 PackedGuid128 只剩 3B。
        [Parser(Opcode.CMSG_QUERY_NEIGHBORHOOD_INFO, ClientVersionBuild.V1_60_1_70790)]
        public static void HandleQueryNeighborhoodInfo(Packet packet)
        {
            packet.ReadUInt32("NeighborhoodID");
            ReadRemaining(packet, "NeighborhoodQueryData");
        }

        // 4B 全 0；V6 读 u32 + u64 + PackedGuid128 + u32 + bit，远超包长。
        [Parser(Opcode.CMSG_CONSUMABLE_TOKEN_REDEEM_CONFIRMATION, ClientVersionBuild.V1_60_1_70790)]
        public static void HandleConsumableTokenRedeemConfirmation(Packet packet)
        {
            packet.ReadUInt32("UnkInt32");
            ReadRemaining(packet, "TokenRedeemData");
        }

        // 9B: [PackedGuid128 8B][1B bit 段]。V6 先读 i32 Count 再循环，Count 读到 guid 字节 ⇒ 崩。
        [Parser(Opcode.SMSG_ARENA_PREP_OPPONENT_SPECIALIZATIONS, ClientVersionBuild.V1_60_1_70790)]
        public static void HandleArenaPrepOpponentSpecializations(Packet packet)
        {
            packet.ReadPackedGuid128("OpponentGUID");
            ReadRemaining(packet, "OpponentSpecializationBits");
        }

        // 2B: 00 00；主工程 HandleChannelMisc 读 CString 后剩 1B。
        [Parser(Opcode.CMSG_CHAT_CHANNEL_LIST, ClientVersionBuild.V1_60_1_70790)]
        public static void HandleChatChannelList(Packet packet)
        {
            packet.ReadCString("ChannelName");
            ReadRemaining(packet, "ChannelListFlags");
        }

        // 41B: [PackedGuid128 12B][29B 购买参数]。主工程按旧 8B guid 布局读，剩 5B。
        [Parser(Opcode.CMSG_BUY_ITEM, ClientVersionBuild.V1_60_1_70790)]
        public static void HandleBuyItem(Packet packet)
        {
            packet.ReadPackedGuid128("VendorGUID");
            ReadRemaining(packet, "BuyItemData");
        }

        // 70790 glue / 登录阶段还有十余类包在 1.60.1 模块里没有 handler（0~721B 变长通知）。
        // 按原始字节完整保留，状态从 NoStructure 转为 Success，不伪造字段。
        // 单个方法挂多个 Parser 特性（AttributeUsage.AllowMultiple=true），版本条件仅 70790 生效。
        //
        // 注：其中已被破解出真实结构的报文（REGIONWIDE_*、BATCH_PRESENCE、LATENCY_REPORT、
        // SYN、PAST_TIME_EVENTS、RAF_*、SSO token 等）已迁到
        // WowPacketParserModule.V1_60_1_69876/Parsers/ReleaseOfficialHandler.cs，
        // 用同一份实现服务 70338/70425/70532/70790/70862/70888 全部 build，
        // 因此这里不再登记它们（否则更近的 build 会抢走并退回整包 hexdump）。
        [Parser(Opcode.CMSG_CLUB_PRESENCE_SUBSCRIBE, ClientVersionBuild.V1_60_1_70790)]
        [Parser(Opcode.CMSG_HOUSING_PHOTO_SHARING_CLEAR_AUTHORIZATION, ClientVersionBuild.V1_60_1_70790)]
        [Parser(Opcode.CMSG_INVITE_PLAYER_TO_NEIGHBORHOOD, ClientVersionBuild.V1_60_1_70790)]
        public static void HandleUnstructuredRelease70790(Packet packet)
        {
            ReadRemaining(packet, "RawPayload");
        }

    }
}
