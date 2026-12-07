using System;
using System.Collections;
using System.Linq;
using WowPacketParser.Enums;
using WowPacketParser.Misc;

namespace WowPacketParserModule.V12_0_0_65390.UpdateFields.V12_1_5_70340
{
    // ---------------------------------------------------------------------------
    // Classic 1.60.1 (WoW Forever) changes-mask bit numbering.
    //
    // The Forever server rewrites every entity's update-field changes mask before
    // writing it to the wire (src/server/game/Entities/Object/Updates/UpdateFields.cpp:
    // WriteClassicChangesMaskHeader + ClassicUnitDataBit / ClassicPlayerDataBit /
    // ClassicActivePlayerDataBit). The block layout is identical to retail (N block
    // presence bits followed by the 32-bit words), but the bit numbers inside those
    // words are remapped because the Classic client stores the fields in a different
    // order and has a few extra ones.
    //
    // Reading the wire mask with retail numbering shifts every field after the first
    // divergence, which surfaces as "Updatefields not fully read!" (a few leftover
    // bytes) on SMSG_UPDATE_OBJECT for Unit / Player / ActivePlayer / GameObject.
    //
    // ReadRetailMask inverts the server remap (classic bit -> retail bit) so the
    // existing retail-ordered field readers keep working unchanged.
    // ---------------------------------------------------------------------------
    internal static class ClassicMask
    {
        private static readonly (uint Group, uint LastChild)[] UnitGroups70425 =
        {
            (0, 31), (32, 63), (64, 95), (96, 127), (128, 151),
            (152, 192), (193, 196), (197, 199), (200, 220), (221, 242)
        };

        private static readonly (uint Group, uint LastChild)[] PlayerGroups =
        {
            (0, 31), (32, 53), (54, 56), (57, 232), (233, 252),
            (253, 259), (260, 292), (293, 309), (310, 329)
        };

        private static readonly (uint Group, uint LastChild)[] ActivePlayerGroups70425 =
        {
            (0, 31), (32, 69), (70, 101), (102, 133), (134, 165), (166, 169),
            (170, 315), (316, 318), (319, 347), (348, 354), (355, 379),
            (380, 412), (413, 417), (418, 420), (421, 426), (427, 444)
        };

        // Every Forever 1.60.1 snapshot is served by the same server binary, and the
        // Classic changes-mask rewrite in UpdateFields.cpp is not build-gated on the
        // server side, so all of them share this numbering.
        // 3.80.2.70522（泰坦重铸）走的是同一套重写逻辑（掩码块数实测同为 8/11/14），
        // 因此同样按 classic 位序读。
        public static bool IsForever =>
            ClientVersion.UsesClassicChangesMask(ClientVersion.Build);

        public static BitArray ReadUnitMask(Packet packet) =>
            ReadRetailMask(packet, 8, RemapUnit, UnitGroups70425);

        public static BitArray ReadPlayerMask(Packet packet) =>
            ReadRetailMask(packet, 11, RemapPlayer, PlayerGroups);

        public static BitArray ReadActivePlayerMask(Packet packet) =>
            ReadRetailMask(packet, 14, RemapActivePlayer, ActivePlayerGroups70425);

        // Reads the Classic blocks header and maps every classic bit back to the
        // retail bit that the field readers use. Group bits only advertise "this
        // group has changes"; the real change flags live in their child bits, so
        // group bits are skipped while inverting.
        // Group bits double as the change flag of the field parked on that bit number
        // (the server sets both), so they must be inverted as well.
        private static bool InvertGroupBits => true;

        private static BitArray ReadRetailMask(Packet packet, int blockCount, Func<uint, uint> remap,
            (uint Group, uint LastChild)[] groups)
        {
            packet.ResetBitReader();
            var blockPresence = packet.ReadBits(blockCount);
            if (Environment.GetEnvironmentVariable("WPP_TRACE_PD") == "1")
                Console.Error.WriteLine($"MASKHDR blocks={blockCount} presence=0x{blockPresence:X} pos={packet.Position} len={packet.Length}");
            var blocks = new uint[blockCount];
            for (var i = 0; i < blockCount; ++i)
                if ((blockPresence & (1u << i)) != 0)
                    blocks[i] = packet.ReadBits(32);
            // NOTE: no ResetBitReader() here. The caller keeps reading bits from the very
            // same bit stream (e.g. PlayerData's IsQuestLogChangesMaskSkipped bit, then the
            // per-field value bits). Dropping the partially consumed byte would make those
            // reads skip a byte and run past the end of the block.

            var totalBits = remap != null ? 512 : blockCount * 32;
            var bits = new bool[totalBits];

            var isGroupBit = new bool[totalBits];
            foreach (var (group, _) in groups)
                if (group < totalBits)
                    isGroupBit[group] = true;

            for (var retailBit = 0; retailBit < totalBits; ++retailBit)
            {
                var classicBit = remap((uint)retailBit);
                if (classicBit >= (uint)(blockCount * 32))
                    continue;
                if (isGroupBit[classicBit] && !InvertGroupBits)
                    continue;
                if ((blocks[classicBit / 32] & (1u << (int)(classicBit % 32))) != 0)
                    bits[retailBit] = true;
            }

            if (Environment.GetEnvironmentVariable("WPP_TRACE_AP") == "1")
            {
                var setBits = new System.Collections.Generic.List<int>();
                for (var b = 0; b < totalBits; ++b)
                    if (bits[b])
                        setBits.Add(b);
                Console.Error.WriteLine($"MASK blocks={blockCount} raw={BitConverter.ToString(blocks.Select(x => BitConverter.GetBytes(x)).SelectMany(x => x.Reverse()).ToArray()).Replace("-", "")} retailSet={string.Join(",", setBits)}");
            }

            return new BitArray(bits);
        }

        // ClassicUnitDataBit70009 + the 70291 / 70425 shifts, verbatim from
        // UpdateFields.cpp. 70938 is >= V1_60_1_70425 so both shifts apply.
        public static uint RemapUnit(uint bit)
        {
            uint classicBit;
            if (bit == 230)
                classicBit = 141;           // ClassicComboTarget, the guid after CurrentAreaID
            else if (bit == 231)
                classicBit = 86;            // ClassicTrainingPointsUsed, first int16 after EmoteState
            else if (bit == 232)
                classicBit = 87;            // ClassicTrainingPointsTotal
            else if (bit == 70)
                classicBit = 71;            // VisFlags: after AnimTier in the Classic client
            else if (bit == 71)
                classicBit = 70;            // AnimTier
            else if (bit <= 71)
                classicBit = bit;
            else if (bit <= 84)
                classicBit = bit + 1;
            else if (bit <= 92)
                classicBit = bit + 3;
            else if (bit <= 95)
                classicBit = bit + 4;
            else if (bit == 96)
                classicBit = 96;
            else if (bit <= 101)
                classicBit = bit + 3;
            else if (bit <= 105)
                classicBit = bit + 4;
            else if (bit <= 122)
                classicBit = bit + 5;
            else if (bit <= 127)
                classicBit = bit + 6;
            else if (bit == 128)
                classicBit = 128;
            else if (bit <= 133)
                classicBit = bit + 5;
            else if (bit == 134)
                classicBit = 140;
            else
                classicBit = bit + 9;

            // 70291 inserted the owner-only list as bit 140
            if (classicBit >= 140)
                ++classicBit;

            // 70425: three int32 after TaxiNodesID; everything from 132 on is three higher
            if (classicBit >= 132)
                classicBit += 3;

            return classicBit;
        }

        public static uint RemapPlayer(uint bit)
        {
            if (bit <= 18)
                return bit;
            if (bit <= 30)
                return bit + 1;
            if (bit == 31)
                return 33;                  // TaxiMountAnimKitID moves past the group bit 32
            if (bit == 32)
                return 32;
            if (bit <= 36)
                return bit + 1;
            if (bit <= 47)
                return bit + 2;
            if (bit <= 49)
                return bit + 3;
            return bit + 4;
        }

        private static uint RemapActivePlayer70291(uint bit)
        {
            if (bit == 401)
                return 159;                 // NumStableSlots
            if (bit <= 107)
                return bit;
            if (bit <= 109)
                return bit + 1;
            if (bit <= 115)
                return bit + 2;
            if (bit == 116)
                return uint.MaxValue;       // PetSpellPower (removed)
            if (bit <= 118)
                return bit + 1;
            if (bit <= 131)
                return bit + 2;
            if (bit == 132)
                return 135;                 // NumBankSlots
            if (bit == 133)
                return 136;                 // NumCharacterBankTabs
            if (bit == 134)
                return 134;
            if (bit == 135)
                return 137;                 // NumAccountBankTabs
            if (bit <= 148)
                return bit + 2;
            if (bit <= 154)
                return bit + 3;
            if (bit == 155)
                return 158;                 // PetStable
            if (bit <= 161)
                return bit + 4;
            if (bit <= 271)
                return bit + 5;
            return bit + 42;                // arrays after InvSlots
        }

        public static uint RemapActivePlayer(uint bit)
        {
            var classicBit = RemapActivePlayer70291(bit);
            if (classicBit == uint.MaxValue || classicBit <= 120 || classicBit == 134 || classicBit == 166)
                return classicBit;
            if (classicBit == 133)
                return 135;
            if (classicBit == 165)
                return 167;
            if (classicBit == 167)
                return 168;
            return classicBit >= 168 ? classicBit + 2 : classicBit + 1;
        }
    }
}
