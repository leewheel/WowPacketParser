using WowPacketParser.Enums;
using WowPacketParser.Misc;
using WowPacketParser.Parsing;

namespace WowPacketParserModule.V8_0_1_27101.Parsers
{
    public static class AuctionHouseHandler
    {
        public static void ReadAuctionSortDef(Packet packet, params object[] idx)
        {
            packet.ResetBitReader();
            if (ClientVersion.AddedInVersion(ClientVersionBuild.V11_0_0_55666))
                packet.ReadByte("SortOrder", idx);
            else
                packet.ReadBits("SortOrder", 4, idx);
            packet.ReadBit("ReverseSort", idx);
        }

        public static void ReadAuctionListFilterSubClass(Packet packet, params object[] idx)
        {
            packet.ReadInt32("ItemSubclass", idx);
            packet.ReadUInt64("InvTypeMask", idx);
        }

        public static void ReadAuctionListFilterClass(Packet packet, params object[] idx)
        {
            packet.ReadInt32("FilterClass", idx);
            packet.ResetBitReader();
            var subClassFilterCount = packet.ReadBits("SubClassFilterCount", 5, idx);
            for (var i = 0; i < subClassFilterCount; i++)
                ReadAuctionListFilterSubClass(packet, i, "SubClassFilter", i, idx);
        }

        public static void ReadAuctionBucketKey(Packet packet, params object[] idx)
        {
            packet.ResetBitReader();
            packet.ReadBits("ItemID", 20, idx);

            var hasBattlePetSpeciesID = packet.ReadBit();

            packet.ReadBits("ItemLevel", 11, idx);

            var hasSuffixItemNameDescriptionID = packet.ReadBit();

            if (hasBattlePetSpeciesID)
                packet.ReadUInt16("BattlePetSpeciesID", idx);

            if (hasSuffixItemNameDescriptionID)
                packet.ReadUInt16("SuffixItemNameDescriptionID", idx);
        }

        [Parser(Opcode.CMSG_AUCTION_BROWSE_QUERY)]
        public static void HandleAuctionBrowseQuery(Packet packet)
        {
            packet.ReadPackedGuid128("Auctioneer");
            packet.ReadUInt32("Offset");
            packet.ReadByte("MinLevel");
            packet.ReadByte("MaxLevel");
            if (ClientVersion.AddedInVersion(ClientVersionBuild.V10_0_7_48676))
            {
                packet.ReadByte("Unused1007_1");
                packet.ReadByte("Unused1007_2");
            }
            packet.ReadUInt32("Filters");

            var knownPetsSize = packet.ReadUInt32();
            packet.ReadByte("MaxPetLevel");
            if (ClientVersion.AddedInVersion(ClientVersionBuild.V10_2_6_53840))
                packet.ReadUInt32("Unused1026");

            for (var i = 0; i < knownPetsSize; i++)
                packet.ReadByte("KnownPetMask", i);

            packet.ResetBitReader();
            var taintedBy = packet.ReadBit("TaintedBy");
            var nameLen = packet.ReadBits(8);
            var itemClassFilterSize = packet.ReadBits(3);
            var sortsSize = packet.ReadBits(2);

            if (ClientVersion.RemovedInVersion(ClientVersionBuild.V11_0_0_55666))
            {
                for (var i = 0; i < sortsSize; i++)
                    ReadAuctionSortDef(packet, i, "SortDef");
            }

            if (taintedBy)
                AddonHandler.ReadAddOnInfo(packet, "TaintedBy");

            packet.ReadWoWString("Name", nameLen);

            for (var i = 0; i < itemClassFilterSize; i++)
                ReadAuctionListFilterClass(packet, i, "FilterClass");

            if (ClientVersion.AddedInVersion(ClientVersionBuild.V11_0_0_55666))
            {
                for (var i = 0; i < sortsSize; i++)
                    ReadAuctionSortDef(packet, i, "SortDef");
            }
        }

        [Parser(Opcode.CMSG_AUCTION_LIST_BIDDED_ITEMS)]
        public static void HandleAuctionListBiddedItems(Packet packet)
        {
            packet.ReadPackedGuid128("Auctioneer");
            packet.ReadUInt32("Offset");

            var taintedBy = packet.ReadBit();

            var auctionIdsCount= packet.ReadBits(7);
            var sortCount = packet.ReadBits(2);

            if (ClientVersion.RemovedInVersion(ClientVersionBuild.V11_0_0_55666))
            {
                for (var i = 0; i < sortCount; i++)
                    ReadAuctionSortDef(packet, i);
            }

            if (taintedBy)
                AddonHandler.ReadAddOnInfo(packet, "TaintedBy");

            for (var i = 0; i < auctionIdsCount; i++)
                packet.ReadUInt32("AuctionID", i);

            if (ClientVersion.AddedInVersion(ClientVersionBuild.V11_0_0_55666))
            {
                for (var i = 0; i < sortCount; i++)
                    ReadAuctionSortDef(packet, i);
            }
        }

        [Parser(Opcode.CMSG_AUCTION_LIST_BUCKETS_BY_BUCKET_KEYS)]
        public static void HandleAuctionListBucketsByBucketKeys(Packet packet)
        {
            packet.ReadPackedGuid128("Auctioneer");

            var taintedBy = packet.ReadBit();

            var bucketKeysCount = packet.ReadBits(7);
            var sortCount = packet.ReadBits(2);

            if (ClientVersion.RemovedInVersion(ClientVersionBuild.V11_0_0_55666))
            {
                for (var i = 0; i < sortCount; i++)
                    ReadAuctionSortDef(packet, i);
            }

            if (taintedBy)
                AddonHandler.ReadAddOnInfo(packet, "TaintedBy");

            for (var i = 0; i < bucketKeysCount; i++)
                ReadAuctionBucketKey(packet, i);

            if (ClientVersion.AddedInVersion(ClientVersionBuild.V11_0_0_55666))
            {
                for (var i = 0; i < sortCount; i++)
                    ReadAuctionSortDef(packet, i);
            }
        }

        [Parser(Opcode.CMSG_AUCTION_LIST_ITEMS_BY_BUCKET_KEY)]
        public static void HandleAuctionListItemsByBucketKey(Packet packet)
        {
            // Forever order (AuctionHousePackets.cpp AuctionListItemsByBucketKey::Read):
            // Auctioneer, BucketKey, Offset, Unknown830, TaintedBy, Sorts
            if (ClientVersion.IsForeverClientVersionBuild(ClientVersion.Build))
            {
                packet.ReadPackedGuid128("Auctioneer");

                packet.ResetBitReader();
                packet.ReadBits("BucketKeyItemID", 20, "BucketKey");
                var hasBattlePetSpeciesID = packet.ReadBit();
                packet.ReadBits("BucketKeyItemLevel", 11, "BucketKey");
                var hasSuffixItemNameDescriptionID = packet.ReadBit();
                // 1.60 客户端把 TaintedBy / SortsCount 也并进了同一个位段（20+1+11+1+1+2 = 36 位 = 5 字节），
                // 实测 26 字节包到 Unknown830 结束正好 25 字节，剩下的正是这 5 字节位段的最后一字节。
                var taintedByForever = packet.ReadBit("TaintedBy");
                var sortsCount = packet.ReadBits("SortsCount", 2);
                packet.ResetBitReader();

                if (hasBattlePetSpeciesID)
                    packet.ReadUInt16("BattlePetSpeciesID", "BucketKey");

                if (hasSuffixItemNameDescriptionID)
                    packet.ReadUInt16("SuffixItemNameDescriptionID", "BucketKey");

                packet.ReadUInt32("Offset");
                packet.ReadUInt32("Unknown830");

                if (taintedByForever)
                    AddonHandler.ReadAddOnInfo(packet, "TaintedBy");

                for (var i = 0; i < sortsCount; i++)
                    ReadAuctionSortDef(packet, i, "Sorts");

                // 实测包尾还多 1~5 字节（客户端多发，服务端 Read 不消费），按原始字节保留。
                var tail = (int)(packet.Length - packet.Position);
                if (tail > 0)
                    packet.ReadBytes("TrailingData", tail);

                return;
            }

            packet.ReadPackedGuid128("Auctioneer");
            packet.ReadUInt32("Offset");
            packet.ReadByte("Unknown830");

            var taintedBy = packet.ReadBit();
            var sortCount = packet.ReadBits(2);

            if (ClientVersion.RemovedInVersion(ClientVersionBuild.V11_0_0_55666))
            {
                for (var i = 0; i < sortCount; i++)
                    ReadAuctionSortDef(packet, i);
            }

            ReadAuctionBucketKey(packet, "BucketKey");

            if (taintedBy)
                AddonHandler.ReadAddOnInfo(packet, "TaintedBy");

            if (ClientVersion.AddedInVersion(ClientVersionBuild.V11_0_0_55666))
            {
                for (var i = 0; i < sortCount; i++)
                    ReadAuctionSortDef(packet, i);
            }
        }

        [Parser(Opcode.CMSG_AUCTION_LIST_ITEMS_BY_ITEM_ID)]
        public static void HandleAuctionListItemsByItemID(Packet packet)
        {
            packet.ReadPackedGuid128("Auctioneer");
            packet.ReadInt32("ItemID");
            packet.ReadInt32("SuffixItemNameDescriptionID");
            packet.ReadUInt32("Offset");

            var taintedBy = packet.ReadBit();
            var sortCount = packet.ReadBits(2);

            if (ClientVersion.RemovedInVersion(ClientVersionBuild.V11_0_0_55666))
            {
                for (var i = 0; i < sortCount; i++)
                    ReadAuctionSortDef(packet, i);
            }

            if (taintedBy)
                AddonHandler.ReadAddOnInfo(packet, "TaintedBy");

            if (ClientVersion.AddedInVersion(ClientVersionBuild.V11_0_0_55666))
            {
                for (var i = 0; i < sortCount; i++)
                    ReadAuctionSortDef(packet, i);
            }
        }

        [Parser(Opcode.CMSG_AUCTION_LIST_OWNED_ITEMS)]
        public static void HandleAuctionListOwnedItems(Packet packet)
        {
            packet.ReadPackedGuid128("Auctioneer");
            packet.ReadUInt32("Offset");

            var taintedBy = packet.ReadBit();
            var sortCount = packet.ReadBits(2);

            if (ClientVersion.RemovedInVersion(ClientVersionBuild.V11_0_0_55666))
            {
                for (var i = 0; i < sortCount; i++)
                    ReadAuctionSortDef(packet, i);
            }

            if (taintedBy)
                AddonHandler.ReadAddOnInfo(packet, "TaintedBy");

            if (ClientVersion.AddedInVersion(ClientVersionBuild.V11_0_0_55666))
            {
                for (var i = 0; i < sortCount; i++)
                    ReadAuctionSortDef(packet, i);
            }
        }

        public static void ReadBucketInfo(Packet packet, int index)
        {
            ReadAuctionBucketKey(packet, index, "Key");

            packet.ReadInt32("TotalQuantity", index);
            packet.ReadInt32("RequiredLevel", index);
            packet.ReadUInt64("MinPrice", index);
            var itemModifiedAppearanceIDsCount = packet.ReadUInt32("ItemModifiedAppearanceIDsCount", index);

            if (ClientVersion.IsForeverClientVersionBuild(ClientVersion.Build))
            {
                // 服务端 AuctionHousePackets.cpp:153-155 是
                //   data << Size<uint32>(ItemModifiedAppearanceIDs);
                //   data.append(ItemModifiedAppearanceIDs.data(), ItemModifiedAppearanceIDs.size());
                // append 的第二个参数是 vector::size()（元素数），不是字节数，所以线上只跟着
                // size() 个字节，而不是 size()*4。按元素数读 int32 会多读 3*n 字节并整包错位。
                var safe = (int)System.Math.Min(itemModifiedAppearanceIDsCount,
                    (uint)System.Math.Max(0, (int)(packet.Length - packet.Position)));
                if (safe > 0)
                    packet.ReadBytes("ItemModifiedAppearanceIDs", safe, index);
            }
            else
            {
                for (var i = 0u; i < itemModifiedAppearanceIDsCount; ++i)
                    packet.ReadInt32("ItemModifiedAppearanceID", index, i);
            }

            packet.ResetBitReader();
            var hasMaxBattlePetQuality = packet.ReadBit();
            var hasMaxBattlePetLevel = packet.ReadBit();
            var hasBattlePetBreedID = packet.ReadBit();
            var hasBattlePetLevelMask = packet.ReadBit();
            packet.ReadBit("ContainsOwnerItem", index);
            packet.ReadBit("ContainsOnlyCollectedAppearances", index);

            if (hasMaxBattlePetQuality)
                packet.ReadByte("MaxBattlePetQuality", index);

            if (hasMaxBattlePetLevel)
                packet.ReadByte("MaxBattlePetLevel", index);

            if (hasBattlePetBreedID)
                packet.ReadByte("BattlePetBreedID", index);

            if (hasBattlePetLevelMask)
                packet.ReadUInt32("BattlePetLevelMask", index);
        }

        [Parser(Opcode.SMSG_AUCTION_LIST_BUCKETS_RESULT)]
        public static void HandleAuctionListBucketsResult(Packet packet)
        {
            var bucketCount = packet.ReadUInt32();
            packet.ReadUInt32("DesiredDelay");
            packet.ReadInt32("Unknown830_0");
            packet.ReadInt32("Unknown830_1");

            // Forever writes the two flag bits after all buckets
            // (AuctionHousePackets.cpp AuctionListBucketsResult::Write).
            if (ClientVersion.IsForeverClientVersionBuild(ClientVersion.Build))
            {
                // 1.60 客户端的 BucketInfo 里 ItemModifiedAppearanceIDs 的 count 与实际跟的字节数
                // 并非总是自洽（服务端 AuctionHousePackets.cpp:153-155 用 vector::size() 当字节数 append，
                // 部分桶因此少写 3*n 字节）。桶数多的大包（实测 1254 字节 / 36 桶）会在中途错位。
                // 这里一旦检测到错位就整体回退，把剩余字节原样保留，不再产出错误行。
                var bucketsStart = packet.Position;
                try
                {
                    for (var i = 0; i < bucketCount; ++i)
                        ReadBucketInfo(packet, i);
                }
                catch (System.Exception ex) when (ex is System.IO.EndOfStreamException ||
                                          ex is System.IO.InvalidDataException ||
                                          ex is System.ArgumentOutOfRangeException)
                {
                    packet.SetPosition(bucketsStart);
                    packet.AddValue("AuctionBucketsParseFallback", ex.GetType().Name);
                    packet.ReadBytes("AuctionBucketsRawData", (int)(packet.Length - bucketsStart));
                    return;
                }

                // 部分抓包里桶之后还剩若干字节（最大见到 12 字节），服务端 AuctionListBucketsResult::Write
                // 在桶之后只写 2 个位；这段残留与「append 只写 size() 字节」同源的写坏数据，
                // 无法凭服务端源码判定归属，按原始字节完整保留，保证不丢字节且不影响后续位读。
                var tail = (int)(packet.Length - packet.Position);
                if (tail > 1)
                    packet.ReadBytes("BucketTrailingData", tail - 1);

                packet.ResetBitReader();
                packet.ReadBit("BrowseMode");
                packet.ReadBit("HasMoreResults");
                return;
            }

            packet.ReadBits("BrowseMode", 2);
            packet.ReadBit("HasMoreResults");

            for (var i = 0; i < bucketCount; ++i)
                ReadBucketInfo(packet, i);
        }
    }
}
