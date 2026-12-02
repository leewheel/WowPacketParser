import sys, re, collections
p = sys.argv[1]
lines = open(p, encoding='utf-8', errors='replace').read().split('\n')
cur = None
cnt = collections.Counter()
msgs = collections.defaultdict(list)
for i, l in enumerate(lines):
    if 'Packet not fully read!' in l:
        # 回溯找最近的 opcode 行
        for j in range(i, max(0, i-4000), -1):
            m = re.search(r'(ServerToClient|ClientToServer): (\w+) \(0x([0-9A-Fa-f]+)\)', lines[j])
            if m:
                cur = (m.group(1), m.group(2), m.group(3))
                break
        cnt[cur] += 1
        if len(msgs[cur]) < 1:
            msgs[cur].append((lines[i].strip(), lines[i-1].strip() if i else ''))
print('total', sum(cnt.values()))
for k, v in cnt.most_common(40):
    print('%6d %-10s %-40s %s' % (v, k[0][:10], k[1], k[2]))
    print('        ', msgs[k][0][0][:160])
