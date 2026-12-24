"""Build the small, DPI-aware masks for the compositor's directional sample field.
No screen or wallpaper image is stored in these assets. Python standard library only.
"""
from pathlib import Path
import math, struct, zlib

out=Path(__file__).resolve().parents[1]/"TubaWinUi3.WinUI3"/"Assets"/"LiquidGlass"
out.mkdir(parents=True,exist_ok=True)
def chunk(t,b):
    return struct.pack(">I",len(b))+t+b+struct.pack(">I",zlib.crc32(t+b)&0xffffffff)
def sat(x):return min(1.,max(0.,x))
for scale in [1,2]:
    n=64*scale
    masks=[bytearray() for _ in range(3)]
    for iy in range(n):
        for buf in masks: buf.append(0)
        for ix in range(n):
            x=(ix+.5)/scale-32; y=(iy+.5)/scale-32
            qx=abs(x)-12; qy=abs(y)-12
            u=max(qx,0);v=max(qy,0);ln=math.hypot(u,v)
            dist=20-(ln+min(max(qx,qy),0))
            if ln>1e-8: nx=math.copysign(u/ln,x);ny=math.copysign(v/ln,y)
            elif qx>qy:nx=math.copysign(1,x);ny=0
            else:nx=0;ny=math.copysign(1,y)
            # Rounded glass thickness, then a gentle interior return to zero.
            ray=sat(1-(max(0,dist-.9)/14.5)**.75)
            # Opposed, local glints. Neither highlight paints the entire outline.
            dot=nx*(-.55)+ny*(-.835)
            feather=math.exp(-((dist-.95)/.94)**2)*.88+math.exp(-((dist-3)/2.5)**2)*.12
            shade=math.exp(-((dist-3.5)/2.2)**2)*(.23+.55*max(-dot,0))
            key=feather*(max(0,dot)**1.65)
            fill=feather*(max(0,-dot)**2.4)
            white=.93*key+.65*fill
            black=.40*shade
            a=sat(white+black); cov=sat(dist*scale+.5)
            shade_mix=white/max(a,.00001)
            masks[0].extend((255,255,255,round(255*ray*cov)))
            gray=round(.2126*round(15+234*shade_mix)+.7152*round(23+230*shade_mix)+.0722*round(38+217*shade_mix))
            masks[1].extend((gray,gray,gray,round(255*a*cov)))
            # Narrow meniscus caustic. Only an animated directional patch lights it;
            # the centre remains exactly transparent even in the pressed state.
            caustic=(math.exp(-((dist-1.6)/.85)**2)*.88
                +math.exp(-((dist-4.5)/1.35)**2)*.58)
            masks[2].extend((255,255,255,round(255*sat(caustic)*cov)))
    for name,b in zip(("rim","coat","caustic"),masks):
        fn=(name if scale==1 else name+".scale-200")+".png"
        (out/fn).write_bytes(b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",struct.pack(">2I5B",n,n,8,6,0,0,0))+chunk(b"IDAT",zlib.compress(b,9))+chunk(b"IEND",b""))
