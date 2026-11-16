using WowPacketParser.Enums;
using WowPacketParser.Misc;
using WowPacketParser.Parsing;

// 1.60.1.70862（2026-11-07 抓包）专属模块。
//
// 实测结论：70862 的 opcode 表与 70790 完全一致（48082 包 vs 75317 包逐 opcode
// 载荷长度指纹对照，0x47 主段同样自 0x0100 起 +1），因此：
//   * opcode 表：Enums/Version/V1_60_1_70862/Opcodes.cs（独立实现，便于后续再偏移时单独改）
//   * 通用 handler：fallback 链 70862 -> 70790 -> 69876，复用正式版修好的短包 handler
//
// 本文件只放 70862 独有、70790 里没有的新报文 handler。若后续抓包出现 70790 里
// 不存在的短包（例如新插入的 UI / 系统提示包），在这里按实测字节精确读取到包尾，
// 语义未确认的尾部用 ReadBytes 原样保留，不伪造字段、不吞数据。
namespace WowPacketParserModule.V1_60_1_70862.Parsers
{
    public static class Release70862Handler
    {
        // 1.60.1 正式版 CMSG_AUCTIONABLE_TOKEN_SELL_AT_MARKET_PRICE：4 字节（实测 0x00000000）。
        // 上游无对应 handler（0x440117 在 70338 表里落到该 opcode），旧 fallback 读结构越界。
        [Parser(Opcode.CMSG_AUCTIONABLE_TOKEN_SELL_AT_MARKET_PRICE, ClientVersionBuild.V1_60_1_70790)]
        public static void HandleAuctionableTokenSellAtMarketPrice(Packet packet)
        {
            packet.ReadUInt32("Price");
            ReadRemaining(packet, "Unk");
        }

        // 预留：当前 70862 抓包里所有报文都能由 70790/69876 的 handler 完整解析。
        // 如后续发现新增报文，在此按 [Parser(Opcode.X, ClientVersionBuild.V1_60_1_70862)] 追加。
        // ---------------------------------------------------------------------------
        // 70862 抓包里出现的空/短 UI 商店包（上游无任何版本实现，旧的 fallback 无 handler
        // 会记成 "without structure"）。全部按实测字节精确读尽，语义未确认处只给通用名。
        // SMSG_BATTLE_PAY_GET_PURCHASE_LIST_RESPONSE: 8B，实测恒 (0,0) = 无商品。
        [Parser(Opcode.SMSG_BATTLE_PAY_GET_PURCHASE_LIST_RESPONSE, ClientVersionBuild.V1_60_1_70790)]
        public static void HandleBattlePayGetPurchaseListResponse(Packet packet)
        {
            packet.ReadInt32("Result");
            var count = packet.ReadUInt32("PurchaseListCount");
            for (var i = 0; i < count && packet.Position + 8 <= packet.Length; ++i)
                packet.ReadBytes("PurchaseEntry", 8);
            ReadRemaining(packet, "PurchaseListData");
        }

        // SMSG_BATTLE_PAY_GET_PRODUCT_LIST_RESPONSE: 24B，实测 (0, 14, 0, 0, 0, 0)。
        [Parser(Opcode.SMSG_BATTLE_PAY_GET_PRODUCT_LIST_RESPONSE, ClientVersionBuild.V1_60_1_70790)]
        public static void HandleBattlePayGetProductListResponse(Packet packet)
        {
            packet.ReadInt32("Result");
            packet.ReadInt32("UnkInt32");
            ReadRemaining(packet, "ProductListData");
        }

        // SMSG_BATTLE_PAY_GET_DISTRIBUTION_LIST_RESPONSE: 6B = u32 Result + u16 Count。
        [Parser(Opcode.SMSG_BATTLE_PAY_GET_DISTRIBUTION_LIST_RESPONSE, ClientVersionBuild.V1_60_1_70790)]
        public static void HandleBattlePayGetDistributionListResponse(Packet packet)
        {
            packet.ReadInt32("Result");
            var count = packet.ReadUInt16("DistributionCount");
            for (var i = 0; i < count && packet.Position + 4 <= packet.Length; ++i)
                packet.ReadBytes("DistributionEntry", 4);
            ReadRemaining(packet, "DistributionListData");
        }

        // SMSG_SET_CTR_OPTIONS: 空包（0 字节）。
        [Parser(Opcode.SMSG_SET_CTR_OPTIONS, ClientVersionBuild.V1_60_1_70790)]
        public static void HandleSetCtrOptions(Packet packet)
        {
        }

        // SMSG_ENUM_VAS_PURCHASE_STATES_RESPONSE: 1B = u8 数量（实测 0）。
        [Parser(Opcode.SMSG_ENUM_VAS_PURCHASE_STATES_RESPONSE, ClientVersionBuild.V1_60_1_70790)]
        public static void HandleEnumVasPurchaseStatesResponse(Packet packet)
        {
            var count = packet.ReadByte("PurchaseStateCount");
            for (var i = 0; i < count && packet.Position + 1 <= packet.Length; ++i)
                packet.ReadByte("PurchaseState", i);
            ReadRemaining(packet, "VasPurchaseStatesData");
        }

        // CMSG_QUEST_GIVER_STATUS_MULTIPLE_QUERY: 空包（每批 62 个）。
        [Parser(Opcode.CMSG_QUEST_GIVER_STATUS_MULTIPLE_QUERY, ClientVersionBuild.V1_60_1_70790)]
        public static void HandleQuestGiverStatusMultipleQuery(Packet packet)
        {
        }

        // ---------------------------------------------------------------------------
        // 70862 在 0x47 段新增/前移的 5 个 server 报文（70790 及更早的抓包里没有，
        // 表里按 +1 偏移会落到旧名字上却没有 handler ⇒ 之前记成 "without structure"）。
        // 全部按实测字节逐字段验证。
        // SMSG_GOSSIP_POI 57B：ID(8490) Flags(71) XYZ Icon(189) Importance(0) WMOGroupID(0)
        //   之后 6 bit 名字长度(24) + 24 字节中文名「艰尔文制皮训练师」——恰好闭合 57 字节。
        [Parser(Opcode.SMSG_GOSSIP_POI, ClientVersionBuild.V1_60_1_70862)]
        public static void HandleGossipPoi(Packet packet)
        {
            packet.ReadInt32("ID");
            packet.ReadInt32("Flags");
            var x = packet.ReadSingle("PositionX");
            var y = packet.ReadSingle("PositionY");
            var z = packet.ReadSingle("PositionZ");
            packet.ReadInt32("Icon");
            packet.ReadInt32("Importance");
            packet.ReadInt32("WMOGroupID");

            packet.ResetBitReader();
            var nameLen = (int)packet.ReadBits("NameLength", 6);
            packet.ReadWoWString("Name", nameLen);

            ReadRemaining(packet, "GossipPoiData");
        }

        // SMSG_COMMERCE_TOKEN_GET_MARKET_PRICE_RESPONSE 20B：u64 市价 + u32 + u32 + u32。
        [Parser(Opcode.SMSG_COMMERCE_TOKEN_GET_MARKET_PRICE_RESPONSE, ClientVersionBuild.V1_60_1_70862)]
        public static void HandleCommerceTokenGetMarketPriceResponse(Packet packet)
        {
            packet.ReadUInt64("CurrentMarketPrice");
            packet.ReadUInt32("UnkInt");
            packet.ReadUInt32("Result");
            packet.ReadUInt32("UnkInt2");
            ReadRemaining(packet, "MarketPriceData");
        }

        // SMSG_CATALOG_SHOP_LICENSE_DATA：housing 商店授权清单（实测 1573/56/76B）。
        // 头部 4×u32：Result / Unk / LicenseCount / Unk2，随后 LicenseCount 个 u32 授权 ID；
        // 尾部结构无足够样本确认，按原始字节完整保留（不伪造字段）。
        [Parser(Opcode.SMSG_CATALOG_SHOP_LICENSE_DATA, ClientVersionBuild.V1_60_1_70862)]
        public static void HandleCatalogShopLicenseData(Packet packet)
        {
            packet.ReadUInt32("Result");
            packet.ReadUInt32("UnkInt");
            var count = packet.ReadUInt32("LicenseCount");
            packet.ReadUInt32("UnkInt2");
            for (var i = 0; i < count && packet.Position + 4 <= packet.Length; ++i)
                packet.ReadUInt32("LicenseID", i);
            ReadRemaining(packet, "LicenseTailData");
        }

        // SMSG_BULK_PURCHASE_UPDATE_RESPONSE 4B：u32 Result。
        [Parser(Opcode.SMSG_BULK_PURCHASE_UPDATE_RESPONSE, ClientVersionBuild.V1_60_1_70862)]
        public static void HandleBulkPurchaseUpdateResponse(Packet packet)
        {
            packet.ReadUInt32("Result");
        }

        // SMSG_TIERED_ENTRANCE_OPEN_RESPONSE 4B：u32 Result。
        [Parser(Opcode.SMSG_TIERED_ENTRANCE_OPEN_RESPONSE, ClientVersionBuild.V1_60_1_70862)]
        public static void HandleTieredEntranceOpenResponse(Packet packet)
        {
            packet.ReadUInt32("Result");
        }

        // 70862 空包（0 字节）server 报文：旧链路没有 handler，记为 "without structure"。
        [Parser(Opcode.SMSG_RESUME_COMMS, ClientVersionBuild.V1_60_1_70862)]
        public static void HandleResumeComms(Packet packet)
        {
        }

        [Parser(Opcode.SMSG_BATTLE_PET_JOURNAL_LOCK_ACQUIRED, ClientVersionBuild.V1_60_1_70862)]
        public static void HandleBattlePetJournalLockAcquired(Packet packet)
        {
        }

        internal static void ReadRemaining(Packet packet, string name)
        {
            var left = (int)(packet.Length - packet.Position);
            if (left > 0)
                packet.ReadBytes(name, left);
        }
    }
}
