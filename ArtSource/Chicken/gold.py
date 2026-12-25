from px import *; import math
D='C:/Users/Emir Arda/Evermorrow/Assets/Sprites/Units/Blue Units/Warrior/'
h=lambda s:tuple(int(s[i:i+2],16) for i in (0,2,4))+(255,)
OUT=h('161c2e'); HI=h('fff7c2'); LT=h('fbdc62'); MD=h('e8a93a'); SH=h('b8702f'); DP=h('7c4530')
B0=h('2f3a66'); B1=h('485884'); B2=h('4697ac'); B3=h('9cdcd0'); W=(255,255,255,255); SHADOW=(15,18,26,79)
s_,t_,b_,d_=h('efe1ab'),h('c8a876'),h('4697ac'),h('485884')
def poly(pts):
    ys=[p[1] for p in pts]; r=set()
    for y in range(math.floor(min(ys)),math.ceil(max(ys))+1):
        xs=[]; Y=y+.01
        for (x1,y1),(x2,y2) in zip(pts,pts[1:]+pts[:1]):
            if (y1<=Y)!=(y2<=Y): xs.append(x1+(Y-y1)*(x2-x1)/(y2-y1))
        xs.sort()
        for a,b in zip(xs[::2],xs[1::2]): r|={(x,y) for x in range(math.ceil(a-.5),math.floor(b+.5)+1)}
    return r
def disc(cx,cy,rx,ry=None):
    ry=ry or rx; return {(x,y) for x in range(int(cx-rx)-1,int(cx+rx)+2) for y in range(int(cy-ry)-1,int(cy+ry)+2) if ((x-cx)/rx)**2+((y-cy)/ry)**2<=1}
def grow(m,diag=False):
    n=[(1,0),(-1,0),(0,1),(0,-1)]+([(1,1),(-1,-1),(1,-1),(-1,1)] if diag else []); return m|{(x+a,y+b) for x,y in m for a,b in n}
def fill(im,m,c):
    for x,y in m: im.put(x,y,c)
def stroke(p0,p1,p2,r0,r1):
    r=set()
    for i in range(41):
        t=i/40; x=(1-t)**2*p0[0]+2*t*(1-t)*p1[0]+t*t*p2[0]; y=(1-t)**2*p0[1]+2*t*(1-t)*p1[1]+t*t*p2[1]; q=r0+(r1-r0)*t; r|=disc(x,y,max(q,.6))
    return r
KEY={'O':OUT,'H':HI,'L':LT,'M':MD,'S':SH,'D':DP,'0':B0,'1':B1,'2':B2,'3':B3,'W':W}
def stamp(im,x,y,rows):
    for j,r in enumerate(rows):
        for i,c in enumerate(r):
            if c!='.': im.put(x+i,y+j,KEY[c])
SUN=['......L......', '......L......', '.LL..LLL..L..', '.LLL.LLL.LL..', '..LLLHLLLL...', '...LHHHLLM...', 'LLLLHHLLMMMMM', '...LLLLMMM...', '..LLLLMMMM...', '.LL..MMM.MM..', '.L...MMM..M..', '......M......', '......M......']
EAR=['...OOO...','.OOLLLOO.','.OLHLLMO.','OLLO2OMMO','OLL232MMO','OLMO1OMSO','.OMMMMSO.','.OOMSSOO.','...OOO...']
def design(src):
    im=Img(192,192,list(src.px)); reg=lambda x0,y0,x1,y1,cols:{(x,y) for x in range(x0,x1+1) for y in range(y0,y1+1) if src.get(x,y) in cols}
    # ---- helmet: warm metal with five tones
    helm=reg(78,68,112,107,(s_,t_)); helm={p for p in helm if not(p[0]<=91 and p[1]>=95 and src.get(*p)==s_)}
    for x,y in helm:
        c=src.get(x,y); u=(x-95)/16; v=(y-88)/19
        if c==s_: k=LT if u>-.35 or v<-.4 else MD
        else: k=MD if v<.1 or x>104 else SH
        if c==t_ and x<84 and y>84: k=SH
        if c==t_ and y>103: k=SH
        im.put(x,y,k)
    for x,y in helm:                                   # rim light on the left edge, glint on the dome
        if src.get(x-1,y)==OUT and y>78 and x<84: im.put(x,y,LT)
    fill(im,{(94,80),(95,80),(94,81),(95,81),(96,79),(97,79),(95,79),(96,80),(93,82),(94,82),(93,83)},HI)
    fill(im,{(111,93),(110,93),(109,94),(100+7,96),(108,95)},HI)
    # cheek plate: a clean second tone with a lit seam
    for x,y in helm:
        if 91<=x<=95 and 97<=y<=106 and im.get(x,y)==SH: im.put(x,y,MD)
    # ---- body: breastplate and tassets
    body=reg(92,106,111,120,(b_,d_))
    for x,y in body:
        c=src.get(x,y); im.put(x,y,(LT if x>95 else MD) if c==b_ else (MD if 96<x<106 else SH))
    fill(im,{(x,y) for x,y in body if y==116},OUT)
    for x,y in body:
        if y>116: im.put(x,y,OUT if x in(97,102,107) else LT if y==117 else MD if y<119 else SH)
    # ---- shield
    sh=reg(63,90,91,130,(s_,t_,b_,d_,W)); sh={p for p in sh if p not in helm and not(p[0]>=88 and p[1]<96)}
    side={p for p in sh if p[0]>=89 and src.get(*p)==b_}; face=sh-side; fill(im,side,SH); 
    solid=set(face)
    for y in range(90,131):                            # close the old engraving
        xs=[x for x,yy in face if yy==y]
        if xs: solid|={(x,y) for x in range(min(xs),(87 if 101<=y<=119 else max(xs)+(119<y<124))+1)}
    solid={p for p in solid if p[0]<=87 or src.get(*p)==W}
    inner=set(solid)
    for _ in range(3): inner={p for p in inner if all((p[0]+a,p[1]+b) in inner for a,b in((1,0),(-1,0),(0,1),(0,-1)))}
    line={p for p in grow(inner) if p in solid}-inner
    for x,y in solid:
        im.put(x,y,LT if y<112 else MD)
        if (x-1,y) not in solid or (x-2,y) not in solid: im.put(x,y,MD if y<112 else SH)
        if (x,y+1) not in solid or (x,y+2) not in solid: im.put(x,y,SH)
        if (x,y-1) not in solid: im.put(x,y,HI)
    fill(im,line,OUT)
    for x,y in inner: im.put(x,y,B2 if (y-(x-76)*.25)<109 and x<82 else B1)
    fill(im,{(88,y) for y in range(100,121)}|{(87,120),(87,121),(88,121),(88,122),(87,122)},OUT); fill(im,{(x,y) for x in(89,90) for y in range(116,123)},SH)
    stamp(im,69,104,SUN)
    # ---- sword furniture
    guard=reg(112,102,136,115,(b_,d_)); fill(im,guard,MD); fill(im,{p for p in guard if src.get(*p)==b_},LT); fill(im,{(130,108),(131,108),(130,109)},HI)
    pom=reg(110,116,119,121,(d_,)); fill(im,pom,B2); fill(im,{(112,118),(113,117)}&pom,B3)
    hand=reg(112,109,123,117,(t_,)); fill(im,hand,MD); fill(im,{p for p in hand if p[1]<113},LT)
    # ---- pauldron
    P=disc(109,111,6.2,5.2); fill(im,grow(P),OUT); fill(im,P,MD); fill(im,disc(108.5,110,4.6,3.2)&P,LT); fill(im,{(106,109),(107,108),(108,108)},HI); fill(im,{p for p in P if p[1]>=114},SH); fill(im,{(x,113) for x in range(104,115)}&P,OUT)
    # ---- crown points and forehead gem
    for a,b,c in(((83,73),(82,63),(89,70)),((99,70),(104,59),(108,72)),((107,74),(113,66),(111,79))):
        q=poly([a,b,c]); fill(im,grow(q)-helm,OUT); fill(im,q,LT); fill(im,{p for p in q if p[0]>(a[0]+c[0])/2},MD)
    G=poly([(101,71),(104.5,75),(101,79),(97.5,75)]); fill(im,grow(G),OUT); fill(im,G,B2); fill(im,{(100,74),(101,73),(100,73)},B3); fill(im,{p for p in G if p[0]+p[1]>177},B1)
    # ---- ear wing
    fs=[stroke((87,88),(80,84),(71,85),3,.9),stroke((87,86),(78,80),(68,77),3.2,.9),stroke((88,84),(80,75),(70,67),3.4,.9)]
    al=set().union(*fs); fill(im,grow(al,True),OUT)
    for f in fs: fill(im,grow(f)&al,DP); fill(im,f,MD); fill(im,{p for p in f if (p[0],p[1]-1) not in f or (p[0],p[1]-2) not in f},LT); fill(im,{p for p in f if (p[0],p[1]+1) not in f},SH)
    stamp(im,84,83,EAR)
    # ---- cape, behind everything
    cape=poly([(82,92),(64,104),(58,118),(54,125),(60,127),(66,124),(72,128),(80,125),(88,128),(95,125),(102,127),(104,118),(100,100)])
    edge=grow(cape)-cape; hem={p for p in cape if (p[0],p[1]+3) not in cape}
    for p in edge|cape:
        c=im.get(*p)
        if c[3]==255: continue
        im.put(*p,OUT if p in edge else (MD if p in hem and (p[0],p[1]+1) in cape else SH if p in hem else (B1 if (p[0]*2+p[1]//3)%14<8 else B0)))
    fill(im,{(108,117),(108,118),(108,119),(111,117),(111,118),(111,119),(112,118),(110,120),(111,120)},OUT)
    return im
if __name__=='__main__':
    import os
    src=load(D+'Warrior_Idle.png').crop(0,0,192,192); n=design(src)
    A='C:/Users/Emir Arda/Evermorrow/ArtSource/WarriorGold/'; os.makedirs(A,exist_ok=True); save(n,A+'Warrior_Gold_Design.png')
    g=Img(208,104,[(92,120,84,255)]*(208*104)); g.paste(src.crop(44,38,104,104),0,0); g.paste(n.crop(44,38,104,104),104,0); save(g.scale(8),A+'Warrior_Gold_Compare.png')
    save(g.crop(104,40,104,60).scale(16),'zoom.png')
    gm=load('C:/Users/Emir Arda/AppData/Local/Temp/claude/s/396035182950/scratchpad/pm_place.png'); c=gm.crop(1480,380,560,250)
    c.paste(src.scale(2),-60,-60); c.paste(n.scale(2),200,-60); save(c.crop(0,0,560,234).scale(2),A+'Warrior_Gold_On_Grass.png')
    print(len({c for c in n.px if c[3]==255}),'colors')
