# Half wall clock ideas for the HUD, drawn as pixel art. Standard library only.
import math,struct,zlib,os,random
O=os.path.dirname(os.path.abspath(__file__)); W,H=140,84
h=lambda s:tuple(int(s[i:i+2],16) for i in (0,2,4))+(255,)
INK=h("161C2E"); W1,W2,W3,W4=h("E0A56A"),h("C07F4C"),h("9C5F3E"),h("6E4236"); CREAM,CREAM2=h("F0E1BC"),h("DCC697"); GOLD,GOLD2,GOLD3=h("F2D15C"),h("D29A3A"),h("96642F"); RED=h("D8434A"); WHITE=h("FFFAEB")
class P:
    def __init__(s): s.p=[[(0,0,0,0)]*W for _ in range(H)]
    def set(s,x,y,c):
        x,y=int(round(x)),int(round(y))
        if 0<=x<W and 0<=y<H: s.p[y][x]=c
    def rect(s,x0,y0,x1,y1,c):
        for y in range(y0,y1+1):
            for x in range(x0,x1+1): s.set(x,y,c)
    def disc(s,cx,cy,r,c,ok=lambda x,y:True):
        for y in range(H):
            for x in range(W):
                if (x-cx)**2+(y-cy)**2<=r*r and ok(x,y): s.p[y][x]=c
    def line(s,x0,y0,x1,y1,c,w=1):
        n=int(max(abs(x1-x0),abs(y1-y0))*2)+1
        for i in range(n+1):
            x=x0+(x1-x0)*i/n; y=y0+(y1-y0)*i/n
            for a in range(w):
                for b in range(w): s.set(x+a-(w-1)/2,y+b-(w-1)/2,c)
    def save(s,n):
        raw=b"".join(b"\0"+b"".join(bytes(c) for c in r) for r in s.p); ch=lambda t,d: struct.pack(">I",len(d))+t+d+struct.pack(">I",zlib.crc32(t+d))
        open(f"{O}/{n}.png","wb").write(b"\x89PNG\r\n\x1a\n"+ch(b"IHDR",struct.pack(">IIBBBBB",W,H,8,6,0,0,0))+ch(b"IDAT",zlib.compress(raw,9))+ch(b"IEND",b""))
def ring(p,cx,cy,down,r0,r1,cols):      # rim with light from the top left; down: the round side points down
    L,M,D,X=cols
    for y in range(H):
        for x in range(W):
            if (y<cy) if down else (y>cy): continue
            d=math.hypot(x-cx,y-cy)
            if r0<=d<=r1:
                t=(d-r0)/(r1-r0); a=math.atan2(y-cy,x-cx)
                if t<.12 or t>.86: c=INK
                else:
                    lit=(-(x-cx)-(y-cy))/max(d,1)*(1 if t>.5 else -1); c=L if lit>.55 else D if lit<-.55 else M
                    if cols[0]==W1 and int((a*9+t*1.7)%1*12)==0 and .25<t<.8: c=X
                p.p[y][x]=c
def sun(p,x,y,r,rays=True):
    if rays:
        for i in range(8):
            a=i*math.pi/4; p.line(x+math.cos(a)*(r+2),y+math.sin(a)*(r+2),x+math.cos(a)*(r+3.4),y+math.sin(a)*(r+3.4),GOLD2)
    p.disc(x,y,r+.9,GOLD3); p.disc(x,y,r,GOLD); p.disc(x-r*.3,y-r*.3,r*.45,h("FFF0A8"))
def moon(p,x,y,r):
    p.disc(x,y,r+.9,h("4A5478")); p.disc(x,y,r,h("E8E9F5")); q=r*.85
    p.disc(x+r*.55,y-r*.35,q,h("7E8AB0"),lambda a,b:(a-x)**2+(b-y)**2<=r*r)
def hand(p,cx,cy,a,sg,n,col=INK,tip=RED):
    dx,dy=math.cos(a),sg*math.sin(a); p.line(cx-dx*3,cy,cx+dx*n,cy+dy*n,col,3); p.line(cx+dx*(n-9),cy+dy*(n-9),cx+dx*n,cy+dy*n,tip,2)
def hub(p,cx,cy,ok=lambda x,y:True): p.disc(cx,cy,5.6,INK,ok); p.disc(cx,cy,4.3,GOLD2,ok); p.disc(cx-1,cy-1,2.2,GOLD,ok)
def ticks(p,cx,cy,sg,r,c,n=12):
    for i in range(1,n):
        a=math.pi*i/n; k=6 if i%3==0 else 3; p.line(cx+math.cos(a)*(r-k),cy+sg*math.sin(a)*(r-k),cx+math.cos(a)*r,cy+sg*math.sin(a)*r,c,2 if i%3==0 else 1)
def beam(p,x0,y0,x1,y1):
    p.rect(x0,y0,x1,y1,INK); p.rect(x0+2,y0+2,x1-2,y1-2,W2); p.rect(x0+2,y0+2,x1-2,y0+3,W1); p.rect(x0+2,y1-3,x1-2,y1-2,W3)
    random.seed(4)
    for _ in range(12): x=random.randint(x0+4,x1-14); y=random.randint(y0+4,max(y0+4,y1-4)); p.rect(x,y,x+random.randint(4,10),y,W3)
    for x in (x0+5,x1-6): p.rect(x,(y0+y1)//2,x+1,(y0+y1)//2+1,INK)
STAR=[(-28,24),(-14,37),(6,27),(20,38),(31,20),(-36,12),(14,14),(-6,16)]
def face(p,cx,cy,sg,r,night,cols):
    for y in range(H):
        for x in range(W):
            if (y-cy)*sg<0: continue
            d=math.hypot(x-cx,y-cy)
            if d<=r: p.p[y][x]=cols[1] if d>r-3 else cols[0]
def A(night,t):   # hangs from the top edge of the screen
    p=P(); cx,cy=70,9; f=(h("2C3A5E"),h("222D4C")) if night else (CREAM,CREAM2); face(p,cx,cy,1,48,night,f); ticks(p,cx,cy,1,45,h("A9B6DC") if night else W4)
    if night:
        for x,y in STAR: p.set(cx+x,cy+y,WHITE)
        moon(p,cx,cy+27,6)
    else: sun(p,cx,cy+26,5)
    ring(p,cx,cy,True,46,58,(W1,W2,W3,W4)); beam(p,6,0,133,11); hand(p,cx,cy+3,math.pi*(1-t),1,40,WHITE if night else INK); hub(p,cx,cy+3); return p
def Bb(night,t):  # upright dome on a plank that carries the day
    p=P(); cx,cy=70,60; f=(h("2C3A5E"),h("222D4C")) if night else (CREAM,CREAM2); face(p,cx,cy,-1,48,night,f); ticks(p,cx,cy,-1,45,h("A9B6DC") if night else W4)
    ring(p,cx,cy,False,46,58,(W1,W2,W3,W4)); sun(p,cx-31,cy-8,3.4,False); moon(p,cx+31,cy-8,3.8); hand(p,cx,cy-1,math.pi*(1-t),-1,38,WHITE if night else INK); hub(p,cx,cy-1); beam(p,6,60,133,82); return p
def C(night,t):   # a window: the sun or the moon crosses the sky
    p=P(); cx,cy=70,60; bands=[h(c) for c in (("1B2440","243056","2E3E6B","3C5183") if night else ("5BA9C9","7DC0D2","A6D6D6","F1E3B0"))]
    for y in range(H):
        for x in range(W):
            if y<=cy and math.hypot(x-cx,y-cy)<=48: p.p[y][x]=bands[min(3,int((y-12)/12+((x+y)%2)*.18))]
    if night:
        for x,y in STAR+[(-20,30),(26,30)]: p.set(cx+x,cy-y,WHITE)
    a=math.pi*(1-t); x,y=cx+math.cos(a)*34,cy-math.sin(a)*34; (moon if night else sun)(p,x,y,6)
    for i in range(0,13):
        b=math.pi*i/12
        if abs(b-a)>.3: p.set(cx+math.cos(b)*34,cy-math.sin(b)*34,WHITE if night else h("FFF6D8"))
    g=(h("22434A"),h("2C5757")) if night else (h("6E9A48"),h("8FB854"))
    for x in range(W):
        for k,(base,am,ph) in enumerate(((13,3,0.0),(8,2.4,2.0))):
            top=cy-base-am*math.sin(x*.11+ph)
            for y in range(int(top),cy+1):
                if math.hypot(x-cx,y-cy)<=48: p.p[y][x]=g[k]
    ring(p,cx,cy,False,46,58,(GOLD,GOLD2,GOLD3,GOLD3)); beam(p,6,60,133,82); return p
def D(night,t):   # the coloured part is the time left
    p=P(); cx,cy=70,9; c=(h("4C74C9"),h("6F98E6")) if night else (h("E3A53C"),h("F4CB5E")); face(p,cx,cy,1,48,night,(h("3A2B30"),h("2C2028")))
    lim=math.pi*(1-t)
    for y in range(cy,H):
        for x in range(W):
            d=math.hypot(x-cx,y-cy); a=math.atan2(y-cy,x-cx)
            if d<=44 and a<=lim: p.p[y][x]=c[1] if d<30 else c[0]
    ticks(p,cx,cy,1,45,INK); ring(p,cx,cy,True,46,58,(W1,W2,W3,W4)); beam(p,6,0,133,11); hand(p,cx,cy+3,lim,1,41,WHITE); hub(p,cx,cy+3); (moon if night else sun)(p,cx,66,*((5,) if night else (4.4,False))); return p
for n,f in (("A",A),("B",Bb),("C",C),("D",D)): f(False,.32).save(n+"_day"); f(True,.7).save(n+"_night")
