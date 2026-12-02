import struct, collections, sys
d=open('G:/1.Classic_Titan/NewYmir/dumps/3.80.2/dump_3.80.2.70522_2026-12-02_06-12-07_15760.pkt','rb').read()
M_S=struct.pack('<I',0x47534D53); M_C=struct.pack('<I',0x47534D43)
res=[];cur=0
while cur+20<=len(d):
    i=d.find(M_S,cur); j=d.find(M_C,cur)
    if i<0:i=j
    elif j>=0 and j<i:i=j
    if i<0:break
    ci,tk,sz,ln=struct.unpack_from('<IIII',d,i+4)
    if sz>64 or ln<4 or ln>5000000: cur=i+4;continue
    body=i+20+sz
    o,=struct.unpack_from('<I',d,body)
    ns=d.find(M_S,body+4);nc=d.find(M_C,body+4)
    if ns<0:ns=len(d)
    if nc<0:nc=len(d)
    end=min(body+4+ln,min(ns,nc))
    payload=d[body+4:end]; cur=end
    res.append(('S' if d[i:i+4]==M_S else 'C',o,payload))

def show(op,limit=3):
    ps=[p for t,o,p in res if o==op]
    print('=== op 0x%X n=%d lens=%s'%(op,len(ps),collections.Counter(len(p) for p in ps).most_common(6)))
    seen=set()
    for p in ps:
        L=len(p)
        if L in seen: continue
        seen.add(L)
        print('  len %d: %s'%(L,' '.join('%02X'%x for x in p)))
        if len(seen)>=limit: break

for a in sys.argv[1:]:
    show(int(a,16))
