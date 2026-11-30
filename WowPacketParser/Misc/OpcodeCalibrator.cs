using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using WowPacketParser.Enums;
using WowPacketParser.Parsing;

namespace WowPacketParser.Misc
{
    /// <summary>
    /// Opcode calibration helper for client builds that have no authoritative opcode table.
    ///
    /// For every distinct opcode found in a sniff it tries every registered handler of the same
    /// direction and keeps the ones that consume the packet exactly (Position == Length, no
    /// exception) on all sampled instances. Handlers that read past the end throw
    /// InvalidDataException (Packet.ReadBytes is strict), which makes this a strong filter.
    ///
    /// Usage: WPP_CALIBRATE=1 WowPacketParser.exe path\to\dump.pkt
    /// </summary>
    public static class OpcodeCalibrator
    {
        private sealed class Sample
        {
            public Direction Direction;
            public int Opcode;
            public List<byte[]> Payloads = new List<byte[]>();
            public int TotalCount;
        }

        public static void Run(string path, string outPath)
        {
            var samples = ReadPkt(path);

            // Optional whitelist: WPP_CALIBRATE_ONLY=3E0132,450010,... (hex, comma separated)
            var only = Environment.GetEnvironmentVariable("WPP_CALIBRATE_ONLY");
            if (!string.IsNullOrWhiteSpace(only))
            {
                var set = new HashSet<int>(only.Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(x => Convert.ToInt32(x.Trim().Replace("0x", ""), 16)));
                samples = samples.Where(s => set.Contains(s.Opcode)).ToList();
            }

            Trace.WriteLine($"calibrate: {samples.Count} distinct opcodes");

            var handlers = BuildHandlerMap();
            Trace.WriteLine($"calibrate: {handlers.Count} handler methods in pool");

            var sb = new StringBuilder();
            var index = 0;
            foreach (var s in samples.OrderBy(x => x.Opcode))
            {
                index++;
                Console.Error.WriteLine($"calibrate {index}/{samples.Count} 0x{s.Opcode:X6}");
                sb.AppendLine($"0x{s.Opcode:X6} {(s.Direction == Direction.ServerToClient ? "S->C" : "C->S")} count={s.TotalCount} samples={s.Payloads.Count}");

                // One handler method usually serves several opcode names, and a method can only
                // be judged once - collect the names that share it.
                var results = new List<(MethodInfo Method, List<string> Names)>();
                foreach (var kv in handlers)
                {
                    var name = kv.Key.ToString();
                    if (s.Direction == Direction.ServerToClient && !name.StartsWith("SMSG")) continue;
                    if (s.Direction == Direction.ClientToServer && !name.StartsWith("CMSG")) continue;

                    var entry = results.FirstOrDefault(r => r.Method == kv.Value);
                    if (entry.Method == null)
                    {
                        entry = (kv.Value, new List<string>());
                        results.Add(entry);
                    }
                    entry.Names.Add(name);
                }

                var scored = new List<(string Name, int Pass, int Fields, int Ambiguous)>();
                foreach (var r in results)
                {
                    var pass = 0;
                    var fields = 0;
                    foreach (var payload in s.Payloads)
                    {
                        if (!TryParse(r.Method, payload, s.Opcode, s.Direction, out var f))
                            break; // first failure is enough
                        pass++;
                        fields = f;
                    }

                    if (pass > 0)
                        scored.Add((r.Names.OrderBy(n => n).First(), pass, fields, r.Names.Count));
                }

                var best = scored.OrderByDescending(x => x.Pass).ThenByDescending(x => x.Fields).ToList();
                foreach (var e in best.Take(8))
                    sb.AppendLine($"    pass={e.Pass}/{s.Payloads.Count} fields={e.Fields} aliases={e.Ambiguous} {e.Name}");
                sb.AppendLine();
                if (index % 25 == 0)
                    File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(false));
            }

            File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(false));
            Trace.WriteLine($"calibrate: written to {outPath}");
        }

        private static bool TryParse(MethodInfo method, byte[] payload, int opcode, Direction dir, out int fields)
        {
            fields = 0;
            var writer = new StringBuilder();
            try
            {
                using var packet = new Packet(payload, opcode, DateTime.UtcNow, dir, 0, writer, "calibrate");
                method.Invoke(null, new object[] { packet });

                if (packet.Length == 0 || packet.Position != packet.Length)
                    return false;

                fields = writer.ToString().Split('\n').Length - 1;
                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                writer.Clear();
            }
        }

        private static Dictionary<Opcode, MethodInfo> BuildHandlerMap()
        {
            var map = new Dictionary<Opcode, MethodInfo>();

            var dir = AppContext.BaseDirectory;
            var assemblies = new List<Assembly>();
            foreach (var file in Directory.GetFiles(dir, "WowPacketParserModule.*.dll"))
            {
                try { assemblies.Add(Assembly.LoadFrom(file)); }
                catch { /* mixed runtimes, ignore */ }
            }

            assemblies.Add(Assembly.GetExecutingAssembly());

            foreach (var asm in assemblies)
            {
                Type[] types;
                try { types = asm.GetTypes(); }
                catch (ReflectionTypeLoadException ex) { types = ex.Types.Where(t => t != null).ToArray(); }
                catch { continue; }

                foreach (var type in types)
                {
                    if (type == null || !type.IsAbstract || !type.IsPublic)
                        continue;

                    foreach (var method in type.GetMethods())
                    {
                        if (!method.IsPublic || method.IsStatic == false)
                            continue;

                        var attrs = (ParserAttribute[])method.GetCustomAttributes(typeof(ParserAttribute), false);
                        if (attrs.Length == 0)
                            continue;

                        var parms = method.GetParameters();
                        if (parms.Length != 1 || parms[0].ParameterType != typeof(Packet))
                            continue;

                        foreach (var attr in attrs)
                        {
                            if (attr.Opcode == Opcode.NULL_OPCODE)
                                continue;

                            if (!map.ContainsKey(attr.Opcode))
                                map[attr.Opcode] = method;
                        }
                    }
                }
            }

            return map;
        }

        private static List<Sample> ReadPkt(string path)
        {
            var data = File.ReadAllBytes(path);
            var result = new Dictionary<(Direction, int), Sample>();

            var off = 0x48; // pkt v3.1 header
            if (data.Length > 8 && Encoding.ASCII.GetString(data, 0, 4) != "PKT\x01")
                off = 0x48;

            while (off + 20 <= data.Length)
            {
                var magic = BitConverter.ToUInt32(data, off);
                Direction dir;
                if (magic == 0x47534D53) dir = Direction.ServerToClient;       // SMSG
                else if (magic == 0x47534D43) dir = Direction.ClientToServer;  // CMSG
                else { off++; continue; }

                var conn = BitConverter.ToInt32(data, off + 4);
                var tick = BitConverter.ToInt32(data, off + 8);
                var addSize = BitConverter.ToInt32(data, off + 12);
                var length = BitConverter.ToInt32(data, off + 16);

                if (addSize < 0 || length < 4 || off + 20 + addSize + length > data.Length)
                {
                    off++;
                    continue;
                }

                var bodyOff = off + 20 + addSize;
                var opcode = BitConverter.ToInt32(data, bodyOff);
                var size = length - 4;

                if (size >= 0)
                {
                    var key = (dir, opcode);
                    if (!result.TryGetValue(key, out var s))
                    {
                        s = new Sample { Direction = dir, Opcode = opcode };
                        result[key] = s;
                    }

                    s.TotalCount++;
                    if (s.Payloads.Count < 2 && size > 0)
                        s.Payloads.Add(data.Skip(bodyOff + 4).Take(size).ToArray());
                }

                off = bodyOff + 4 + Math.Max(size, 0);
            }

            return result.Values.Where(v => v.Payloads.Count > 0).ToList();
        }
    }
}
