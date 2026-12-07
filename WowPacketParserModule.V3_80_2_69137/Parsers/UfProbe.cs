// 临时探针：把 SMSG_UPDATE_OBJECT 每个 Values 块的原始字节整段导出，供离线反解字段表。
// 只在环境变量 WPP_DUMP_UF=1 时生效，正式解析不受影响。用完即删。
using System;
using System.IO;
using System.Text;
using WowPacketParser.Misc;

namespace WowPacketParserModule.V3_80_2_69137.Parsers
{
    internal static class UfProbe
    {
        private static bool _init;
        private static bool _on;
        private static StreamWriter _w;

        private static int _fullDumped;

        public static void Log(Packet parent, Packet blob, uint flag)
        {
            Log(blob, flag);
            if (!_on || _fullDumped >= 40)
                return;
            var pnum = parent.Number;
            var op = parent.Opcode;
            var pstream = parent.GetStream(0);
            var nest = blob.Length;
            var off = parent.Position - nest;
            if (off < 0 || off > pstream.Length) { off = 0; }
            var pb = new StringBuilder(pstream.Length * 2 + 64);
            pb.Append("PFULL\t").Append(pnum).Append('\t').Append((int)op).Append('\t').Append(off).Append('\t').Append(pstream.Length).Append('\t');
            foreach (var b in pstream)
                pb.Append(b.ToString("x2"));
            _w.WriteLine(pb.ToString());
            _fullDumped++;
        }

        public static void Log(Packet blob, uint flag)
        {
            if (!_init)
            {
                _init = true;
                _on = Environment.GetEnvironmentVariable("WPP_DUMP_UF") == "1";
                if (_on)
                {
                    var path = Environment.GetEnvironmentVariable("WPP_DUMP_UF_PATH");
                    if (string.IsNullOrEmpty(path))
                        path = "ufdump.txt";
                    _w = new StreamWriter(new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite), new UTF8Encoding(false));
                    _w.AutoFlush = true;
                }
            }

            if (!_on)
                return;

            var raw = blob.GetStream(0);
            var sb = new StringBuilder(raw.Length * 2 + 64);
            sb.Append(blob.Length).Append('\t');
            sb.Append(blob.Position).Append('\t');
            sb.Append(flag.ToString("X8")).Append('\t');
            sb.Append(raw.Length).Append('\t');
            foreach (var b in raw)
                sb.Append(b.ToString("x2"));
            _w.WriteLine(sb.ToString());
        }

        public static void MarkEnd(Packet blob, string name)
        {
            if (!_on)
                return;
            _w.WriteLine("PEND\t" + name + "\t" + blob.Position);
        }

        // 记录某组件读取前的游标位置，用于事后算「谁吃了多少字节」
        public static void Mark(Packet blob, string name)
        {
            if (!_on)
                return;
            _w.WriteLine("PART\t" + name + "\t" + blob.Position);
        }
    }
}
