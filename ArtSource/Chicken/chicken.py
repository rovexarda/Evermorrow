from gold import *; import os,sys
from gif import save_gif
WH,BE,MI,GR=h('ffffff'),h('e9d8c9'),h('90b7af'),h('586c7b')      # the sheep's own tones
RD,RS=h('ff6161'),h('b65555'); OR,OS=h('ffb13e'),h('cf8935'); SH2=(22,28,46,69)
GX,GY=62,76
def smooth(pts,n=8):
    r=[]; k=len(pts)
    for i in range(k):
        p0,p1,p2,p3=[pts[(i+j-1)%k] for j in range(4)]
        for s in range(n):
            t=s/n; r.append(tuple(.5*(2*p1[a]+(p2[a]-p0[a])*t+(2*p0[a]-5*p1[a]+4*p2[a]-p3[a])*t*t+(3*p1[a]-p0[a]-3*p2[a]+p3[a])*t**3) for a in(0,1)))
    return r
def chicken(dy=0,head=(10,-25),legs=((-2,0,0),(4,0,0)),blink=False,wing=0,lean=0,down=False,chew=0):
    """dy lifts the body, head is the head centre relative to the feet"""
    dy-=3; head=(head[0],head[1]-(0 if down else 3)); im=Img(128,128); X=lambda x:GX+x; Y=lambda y:GY+y
    fill(im,disc(GX,GY+.5,15.5,4.4),SH2)
    for lx,fx,fy in legs:                          # thin dark legs, like the sheep
        for k in range(8):
            u=k/7; fill(im,{(X(round(lx+fx*u))+a,Y(round(-7+u*(7+fy)))) for a in(0,1)},OUT)
        fill(im,{(X(lx+fx)+a,Y(fy)+b) for a,b in((-2,1),(-1,0),(2,0),(3,1),(0,1),(1,1))},OUT)
    P=lambda pts:poly([(X(x+lean*(-y/20)),Y(y+dy)) for x,y in smooth(pts)])
    body=P([(-13,-19),(-8,-16),(-1,-17),(6,-20),(11,-17),(13,-12),(11,-6),(5,-3),(-4,-3),(-11,-6),(-15,-12)])
    t=wing*.5
    tail=set()
    for (ax,ay),(bx,by),r in(((-10,-13),(-19,-17+t),2.8),((-10,-14),(-18,-23+t),3),((-9,-14),(-13,-27+t),2.8)): tail|=stroke((X(ax),Y(ay+dy)),(X((ax+bx)/2-1),Y((ay+by)/2+dy+1)),(X(bx),Y(by+dy)),4,r*.62)
    hx,hy=X(head[0]),Y(head[1]); base=(X(6),Y(-13+dy))
    mid=((base[0]+hx)/2+(3 if down else 1.5),(base[1]+hy)/2-(3 if down else 0))
    neck=stroke(base,mid,(hx,hy),7.2,4.6); skull=disc(hx,hy,5.4,5.1); top=neck|skull
    full=body|tail|top
    # comb, wattle and beak sit on the head
    comb=stroke((hx-2,hy-3),(hx-4,hy-6),(hx-5,hy-7.5),2,1)|stroke((hx,hy-4),(hx-.5,hy-7),(hx-.8,hy-9.5),2,1.1)|stroke((hx+2,hy-4),(hx+3,hy-6),(hx+3.6,hy-7.6),1.8,1)
    bk=poly([(hx+4,hy-2),(hx+9.6,hy+1),(hx+4,hy+2.6)]) if not down else poly([(hx+2,hy+2),(hx+6.4,hy+6.2+chew),(hx+5.4,hy+.4)])
    wat=(disc(hx+4,hy+4.6,1.5,2.1) if not down else disc(hx-.6,hy+5,1.6,1.7))
    allp=full|comb|bk|wat; fill(im,grow(grow(allp)),OUT)
    fill(im,comb,RD); fill(im,{p for p in comb if (p[0]-1,p[1]) not in comb or p[0]<hx-4},RS)
    # flat three tone shading with feathery edges
    for x,y in full:
        rx,ry=x-GX,y-GY-dy; wv=1.1*math.sin(rx*.8)
        im.put(x,y,MI if ry+wv-rx*.12>-6.2 else BE if ry+wv-rx*.45>-9.5 or rx+wv<-14 else WH)
    for x,y in skull|{p for p in neck if (p[0]-hx)**2+(p[1]-hy)**2<60}: im.put(x,y,WH)
    for x,y in top:
        if x-hx<-3.4 and (x-1,y) not in full: im.put(x,y,BE)
    # tail feathers split
    for x,y in tail-body-top:
        if (x,y+1) not in full or (x,y+2) not in full: im.put(x,y,BE)
    # wing: folded, scalloped lower edge
    w=P([(-9,-13+t),(-3,-15+t),(3,-13+t),(4,-10),(1,-7-t*.3),(-4,-6-t*.6),(-9,-7-t),(-13,-10-t)])&body
    edge={p for p in w if (p[0],p[1]+1) not in w or (p[0]+1,p[1]) not in w and p[1]>GY+dy-13}
    fill(im,w,WH); fill(im,{p for p in w if (p[0],p[1]+2) not in w or (p[0],p[1]+3) not in w},BE); fill(im,edge,GR)
    for a,b in((-7,-8),(-3,-8)):                  # feather notches
        for k in range(2): 
            q=(X(a),Y(b+dy-k)); 
            if q in w: im.put(*q,GR)
    # the lit back uses the sheep's softer outline
    ring=grow(grow(allp))-allp
    for x,y in ring:
        if x<hx-6 and y<GY+dy-14 and any((x,y+k) in allp for k in(1,2)) and not any((x,y-k) in allp for k in range(1,9)): im.put(x,y,GR)
    fill(im,bk,OR); fill(im,{p for p in bk if (p[0],p[1]+1) not in bk},OS); fill(im,wat,RD); fill(im,{p for p in wat if (p[0],p[1]+1) not in wat},RS)
    ex,ey=round(hx+1),round(hy-1)
    if blink: fill(im,{(ex-1,ey+1),(ex,ey+1),(ex+1,ey+1)},GR)
    else: fill(im,{(ex,ey),(ex,ey+1),(ex+1,ey),(ex+1,ey+1)},OUT)
    return im
L=((-3,0,0),(4,0,0))
ANIM={
 'Idle':[chicken(0,(10,-25)),chicken(0,(10,-25)),chicken(1,(10,-24)),chicken(1,(10,-24),blink=True),chicken(1,(10,-24)),chicken(0,(10,-25))],
 'Move':[chicken(0,(12,-24),((-3,-4,-1),(4,4,0)),wing=0),chicken(-2,(10,-27),((-3,-1,-2),(4,0,0)),wing=2),chicken(0,(12,-24),((-3,4,0),(4,-4,-1)),wing=0),chicken(-2,(10,-27),((-3,1,0),(4,1,-2)),wing=2)],
 'Peck':[chicken(0,(10,-25)),chicken(0,(14,-18)),chicken(1,(16,-9),down=True),chicken(1,(16,-7),down=True,chew=1),chicken(1,(16,-10),down=True),chicken(1,(16,-7),down=True,chew=1),chicken(1,(16,-9),down=True,blink=True),chicken(0,(13,-20))]}
if __name__=='__main__':
    A='C:/Users/Emir Arda/Evermorrow/ArtSource/Chicken/'; os.makedirs(A,exist_ok=True)
    S='C:/Users/Emir Arda/Evermorrow/Assets/Sprites/Terrain/Resources/Meat/Sheep/Sheep_'
    for n,fr in ANIM.items():
        s=Img(128*len(fr),128); [s.paste(f,128*i,0,False) for i,f in enumerate(fr)]; save(s,A+'Chicken_'+n+'.png')
    al=Img(512,216,[(92,120,84,255)]*(512*216))
    for r,fr in enumerate(ANIM.values()): [al.paste(f.crop(30,32,64,54),64*i,72*r+10) for i,f in enumerate(fr)]
    save(al.scale(3),'ch_all.png')
    sh=load(S+'Idle.png'); z=Img(120,54,[(92,120,84,255)]*(120*54)); z.paste(sh.crop(34,32,60,54),0,0); z.paste(ANIM['Idle'][0].crop(34,32,60,54),60,0); save(z.scale(14),'ch_z.png')
    q=load('C:/Users/Emir Arda/AppData/Local/Temp/claude/s/396035182950/scratchpad/pm_place.png').crop(1480,380,280,130); war=load(D+'Warrior_Idle.png'); gs=[]
    seq=[('Idle',i%6) for i in range(12)]+[('Move',i%4) for i in range(16)]+[('Peck',i) for i in range(8)]*2
    for k,(n,i) in enumerate(seq):
        g=Img(280,130,list(q.px)); g.paste(war.crop(192*(k%8),0,192,192),-45,-25); g.paste(sh.crop(128*(k%6),0,128,128),75,22); mx=(k-12 if 12<=k<28 else 16 if k>=28 else 0)
        g.paste(ANIM[n][i],130+mx*2,24); gs.append(g.scale(3))
    save_gif(gs,A+'Chicken_Preview.gif',11); save(gs[0],A+'Chicken_With_Sheep.png')
