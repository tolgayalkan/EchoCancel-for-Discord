import cairocffi as cairo, math
from PIL import Image
OUT='./'
# durum renkleri: (üst, alt) çubuk degradesi
ST={'idle':((255,196,60),(240,110,10)),'talk':((140,240,150),(20,170,80)),
    'off':((175,175,185),(105,105,115)),'wait':((255,225,110),(225,165,10))}
CREAM=((255,248,232),(250,222,170))
def rgb(c,a=1): return (c[0]/255,c[1]/255,c[2]/255,a)
L=[(128,238),(98,214),(62,182),(34,152),(28,118),(38,90),(52,22),(96,68),(128,78)]
POLY=L+[(256-x,y) for x,y in reversed(L[:-1])]
def span(x):
    ys=[]
    n=len(POLY)
    for i in range(n):
        (x1,y1),(x2,y2)=POLY[i],POLY[(i+1)%n]
        if (x1<=x<x2) or (x2<=x<x1):
            ys.append(y1+(x-x1)*(y2-y1)/(x2-x1))
    return (min(ys),max(ys)) if len(ys)>=2 else None
def rrect(ctx,x,y,w,h,r):
    r=min(r,w/2,h/2); ctx.new_path(); ctx.arc(x+w-r,y+r,r,-math.pi/2,0); ctx.arc(x+w-r,y+h-r,r,0,math.pi/2)
    ctx.arc(x+r,y+h-r,r,math.pi/2,math.pi); ctx.arc(x+r,y+r,r,math.pi,1.5*math.pi); ctx.close_path()
def draw(ctx,st,size,bg=True):
    small=size<=24
    if bg:
        rrect(ctx,4,4,248,248,56)
        g=cairo.LinearGradient(0,0,0,256); g.add_color_stop_rgb(0,0.13,0.13,0.15); g.add_color_stop_rgb(1,0.05,0.05,0.06)
        ctx.set_source(g); ctx.fill()
        if not small:
            rrect(ctx,5,5,246,246,55); ctx.set_line_width(2); ctx.set_source_rgba(1,1,1,0.10); ctx.stroke()
        k=0.84 if size>32 else 0.92; ctx.translate(128,128); ctx.scale(k,k); ctx.translate(-128,-124)
    n = 7 if size<=32 else (11 if size<=64 else 15)
    left,right=24,232; pitch=(right-left)/n; w=pitch*(0.66 if size>32 else 0.58)
    mid=n//2; cream=set([mid]) if n==7 else set([mid-1,mid,mid+1])
    nose_top=196
    for i in range(n):
        cx=left+pitch*(i+0.5); s=span(cx)
        if not s: continue
        y0,y1=s
        if i in cream: y1=min(y1,nose_top-(10 if not small else 14))
        col=CREAM if i in cream else st
        g=cairo.LinearGradient(0,y0,0,y1); g.add_color_stop_rgba(0,*rgb(col[0])); g.add_color_stop_rgba(1,*rgb(col[1]))
        rrect(ctx,cx-w/2,y0,w,y1-y0,w/2); ctx.set_source(g); ctx.fill()
    # gözler: koyu badem şekli, çubukları keser
    for sgn in (-1,1):
        ctx.save(); ctx.translate(128+sgn*(46 if not small else 46),138); ctx.rotate(-sgn*0.42)
        ctx.scale(1,0.40 if not small else 0.55); ctx.new_path(); ctx.arc(0,0,(26 if not small else 30),0,2*math.pi); ctx.restore()
        ctx.set_source_rgba(0.06,0.06,0.07,1); ctx.fill()
    # burun: krem renkli aşağı bakan yuvarlak üçgen
    ctx.new_path(); ctx.move_to(108,nose_top); ctx.line_to(148,nose_top); ctx.line_to(128,nose_top+(26 if not small else 34)); ctx.close_path()
    ctx.set_line_join(cairo.LINE_JOIN_ROUND); ctx.set_line_width(10); ctx.set_source_rgba(*rgb(CREAM[0])); ctx.fill_preserve(); ctx.stroke()
def render(size,st,bg=True):
    s=cairo.ImageSurface(cairo.FORMAT_ARGB32,size,size); ctx=cairo.Context(s); ctx.scale(size/256,size/256); draw(ctx,st,size,bg)
    return Image.frombuffer('RGBA',(size,size),bytes(s.get_data()),'raw','BGRA',0,1)
SIZES=[16,20,24,32,40,48,64,128,256]
def ico(path,st):
    ims=[render(z,st) for z in SIZES]; ims[-1].save(path,sizes=[(z,z) for z in SIZES],append_images=ims[:-1]); return ims
if __name__=='__main__':
    import sys
    p=Image.new('RGBA',(1180,330),(245,245,247,255))
    for i,k in enumerate(['idle','talk','off','wait']):
        p.alpha_composite(render(256,ST[k]).resize((200,200),Image.LANCZOS) if False else render(200,ST[k]),(10+i*215,10))
    from PIL import ImageDraw
    d=ImageDraw.Draw(p); d.rounded_rectangle((10,225,560,320),12,fill=(30,30,34)); d.rounded_rectangle((580,225,1170,320),12,fill=(232,234,238))
    x=24
    for k in ['idle','talk','off']:
        for z in (32,24,16):
            p.alpha_composite(render(z,ST[k]).resize((z*2,z*2),Image.NEAREST),(x,240+(64-z*2)//2)); x+=z*2+10
        x+=12
    x=600
    for k in ['idle','talk','off','wait']:
        for z in (32,24,16):
            p.alpha_composite(render(z,ST[k]),(x,256+(32-z)//2)); x+=z+10
        x+=14
    p.save(OUT+'preview.png'); print('ok')
