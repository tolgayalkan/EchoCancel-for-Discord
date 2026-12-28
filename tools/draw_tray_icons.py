# Tepsi simgeleri: python3 tools/draw_tray_icons.py src/EchoCancel.App/Assets
import cairocffi as cairo, math
from PIL import Image, ImageDraw
ST={'idle':((255,176,56),(242,112,8)),'talk':((92,236,140),(18,172,78)),'wait':((255,226,96),(236,180,10)),'off':((176,176,184),(124,124,132))}
DK=(0.07,0.07,0.08)
def u(c): return [v/255 for v in c]
def grad(st):
    g=cairo.LinearGradient(0,0,0,16); g.add_color_stop_rgb(0,*u(st[0])); g.add_color_stop_rgb(1,*u(st[1])); return g
def poly(c,p):
    c.new_path(); c.move_to(*p[0]); [c.line_to(*q) for q in p[1:]]; c.close_path()
# sade tilki basi, 16'lik izgara, k ile olceklenir
HEAD=[(1,0.6),(5.4,3.8),(10.6,3.8),(15,0.6),(15.2,8.2),(8,15.4),(0.8,8.2)]
def tr(p,k,cy=8,dy=0): return [(8+(x-8)*k,cy+(y-8)*k+dy) for x,y in p]
def fox(c,k,fill,eye,snout=None,dy=0,join=1.0):
    c.set_line_join(cairo.LINE_JOIN_ROUND)
    poly(c,tr(HEAD,k,dy=dy)); 
    if isinstance(fill,tuple): c.set_source_rgb(*fill)
    else: c.set_source(fill)
    c.set_line_width(join*k); c.fill_preserve(); c.stroke()
    if snout:
        for s in (1,-1):
            poly(c,tr([(8+s*(x-8),y) for x,y in [(8,10.2),(14.6,8.6),(8,15.2)]],k,dy=dy)); c.set_source_rgb(*snout); c.fill()
    for s in (1,-1):
        poly(c,tr([(8+s*(x-8),y) for x,y in [(9.9,8.9),(13,6.6),(12.4,9.1)]],k,dy=dy)); c.set_source_rgb(*eye); c.set_line_width(0.5*k); c.fill_preserve(); c.stroke()
def A(c,st): # dolu daire + koyu tilki
    c.arc(8,8,8,0,7); c.set_source(grad(st)); c.fill(); fox(c,0.7,DK,tuple(u(st[0])),dy=.55)
def B(c,st): # cember + tilki
    c.arc(8,8,8,0,7); c.set_source_rgb(*DK); c.fill(); c.arc(8,8,7.1,0,7); c.set_line_width(1.8); c.set_source(grad(st)); c.stroke(); fox(c,0.55,grad(st),DK,dy=.5)
def C(c,st): # tam boy tilki basi, zeminsiz
    fox(c,1,DK,DK,join=1.6) ; fox(c,0.9,grad(st),DK,(1,.97,.92))
def D(c,st): # dolu yuvarlak kare + beyaz/koyu tilki
    r=4; c.new_path(); c.arc(16-r,r,r,-math.pi/2,0); c.arc(16-r,16-r,r,0,math.pi/2); c.arc(r,16-r,r,math.pi/2,math.pi); c.arc(r,r,r,math.pi,1.5*math.pi); c.close_path(); c.set_source(grad(st)); c.fill(); fox(c,0.74,DK,tuple(u(st[0])),dy=.2)
F=dict(A=A,B=B,C=C,D=D)
def render(f,n,st):
    s=cairo.ImageSurface(cairo.FORMAT_ARGB32,n,n); c=cairo.Context(s); c.scale(n/16,n/16); f(c,st)
    return Image.frombuffer('RGBA',(n,n),bytes(s.get_data()),'raw','BGRa',0,1).copy()
import sys,struct,io
out=sys.argv[1] if len(sys.argv)>1 else '.'
N=[16,20,24,28,32,40,48,64]
for k,st in ST.items():
    # her boyut ayri cizilir (kucultme yok), PNG'li ICO
    b=[]
    for n in N: f=io.BytesIO(); render(A,n,st).save(f,'PNG'); b.append(f.getvalue())
    o=6+16*len(N); h=struct.pack('<HHH',0,1,len(N)); d=b''
    for n,x in zip(N,b): h+=struct.pack('<BBBBHHII',n,n,0,0,1,32,len(x),o); o+=len(x); d+=x
    open(f'{out}/sys-{k}.ico','wb').write(h+d)
