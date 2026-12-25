import struct
def lzw(ix,bits):
    cl,end=1<<bits,(1<<bits)+1; out=bytearray(); acc=n=0
    def emit(c,s):
        nonlocal acc,n
        acc|=c<<n; n+=s
        while n>=8: out.append(acc&255); acc>>=8; n-=8
    size=bits+1; d={(i,):i for i in range(cl)}; nx=end+1; emit(cl,size); w=()
    for k in ix:
        q=w+(k,)
        if q in d: w=q; continue
        emit(d[w],size)
        if nx<4096:
            d[q]=nx
            if nx==(1<<size) and size<12: size+=1
            nx+=1
        else: emit(cl,size); size=bits+1; d={(i,):i for i in range(cl)}; nx=end+1
        w=(k,)
    emit(d[w],size); emit(end,size)
    if n: out.append(acc&255)
    return bytes(out)
def save_gif(frames,p,cs=9):
    pal=sorted({c[:3] for f in frames for c in f.px}); assert len(pal)<=256,len(pal); ix={c:i for i,c in enumerate(pal)}; bits=max(2,(len(pal)-1).bit_length())
    b=b'GIF89a'+struct.pack('<HHBBB',frames[0].w,frames[0].h,0xf0|(bits-1),0,0)+b''.join(bytes(c) for c in pal+[(0,0,0)]*((1<<bits)-len(pal)))+b'!\xff\x0bNETSCAPE2.0\x03\x01\0\0\0'
    for n,f in enumerate(frames):
        b+=b'!\xf9\x04\x04'+struct.pack('<H',cs[n] if isinstance(cs,list) else cs)+b'\0\0'+b','+struct.pack('<HHHHB',0,0,f.w,f.h,0)+bytes([bits]); d=lzw([ix[c[:3]] for c in f.px],bits)
        b+=b''.join(bytes([len(d[i:i+255])])+d[i:i+255] for i in range(0,len(d),255))+b'\0'
    open(p,'wb').write(b+b';')
