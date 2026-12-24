"""Tiny PNG reader/writer, no dependencies. Image = dict w,h, px (list of (r,g,b,a))."""
import zlib,struct
class Img:
    def __init__(s,w,h,px=None): s.w,s.h=w,h; s.px=px or [(0,0,0,0)]*(w*h)
    def get(s,x,y): return s.px[y*s.w+x] if 0<=x<s.w and 0<=y<s.h else (0,0,0,0)
    def put(s,x,y,c):
        if 0<=x<s.w and 0<=y<s.h: s.px[y*s.w+x]=c
    def crop(s,x,y,w,h): return Img(w,h,[s.get(i,j) for j in range(y,y+h) for i in range(x,x+w)])
    def paste(s,o,x,y,blend=True):
        for j in range(o.h):
            for i in range(o.w):
                c=o.px[j*o.w+i]
                if c[3]==0 and blend: continue
                if blend and c[3]<255:
                    b=s.get(x+i,y+j); a=c[3]/255; c=tuple(round(c[k]*a+b[k]*(1-a)) for k in range(3))+(max(b[3],c[3]),)
                s.put(x+i,y+j,c)
    def scale(s,n):
        o=Img(s.w*n,s.h*n); r=[]
        for j in range(s.h):
            row=[c for c in s.px[j*s.w:(j+1)*s.w] for _ in range(n)]; r+=row*n
        o.px=r; return o
def load(p):
    b=open(p,'rb').read(); i=8; d=b''; pal=tr=None
    while i<len(b):
        n,t=struct.unpack('>I4s',b[i:i+8]); c=b[i+8:i+8+n]; i+=12+n
        if t==b'IHDR': w,h,bd,ct,_,_,il=struct.unpack('>IIBBBBB',c)
        elif t==b'PLTE': pal=c
        elif t==b'tRNS': tr=c
        elif t==b'IDAT': d+=c
    assert bd==8 and il==0,(bd,il); n={6:4,2:3,3:1,0:1,4:2}[ct]; raw=zlib.decompress(d); st=w*n; prev=bytearray(st); px=[]; o=0
    for _ in range(h):
        f=raw[o]; r=bytearray(raw[o+1:o+1+st]); o+=st+1
        for k in range(st):
            a=r[k-n] if k>=n else 0; u=prev[k]; ul=prev[k-n] if k>=n else 0
            if f==1: r[k]=(r[k]+a)&255
            elif f==2: r[k]=(r[k]+u)&255
            elif f==3: r[k]=(r[k]+(a+u)//2)&255
            elif f==4:
                p_=a+u-ul; pa,pb,pc=abs(p_-a),abs(p_-u),abs(p_-ul); r[k]=(r[k]+(a if pa<=pb and pa<=pc else u if pb<=pc else ul))&255
        prev=r
        for x in range(w):
            q=r[x*n:x*n+n]
            if ct==6: px.append(tuple(q))
            elif ct==2: px.append(tuple(q)+(255,))
            elif ct==3: px.append((pal[q[0]*3],pal[q[0]*3+1],pal[q[0]*3+2],tr[q[0]] if tr and q[0]<len(tr) else 255))
            elif ct==4: px.append((q[0],)*3+(q[1],))
            else: px.append((q[0],)*3+(255,))
    return Img(w,h,px)
def save(m,p):
    raw=b''.join(b'\0'+bytes(v for c in m.px[y*m.w:(y+1)*m.w] for v in c) for y in range(m.h))
    ch=lambda t,c: struct.pack('>I',len(c))+t+c+struct.pack('>I',zlib.crc32(t+c))
    open(p,'wb').write(b'\x89PNG\r\n\x1a\n'+ch(b'IHDR',struct.pack('>IIBBBBB',m.w,m.h,8,6,0,0,0))+ch(b'IDAT',zlib.compress(raw,6))+ch(b'IEND',b''))
