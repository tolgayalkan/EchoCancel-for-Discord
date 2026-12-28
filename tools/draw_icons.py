import cairocffi as cairo, math, sys
from PIL import Image
OUT='/home/claude/icons/'
# Renk paletleri: (koyu, orta, açık)
PAL = {
  'app':  ((176,18,24),(214,38,40),(235,72,60)),     # 13 numaradaki kırmızı
  'idle': ((214,104,0),(245,135,20),(255,170,70)),   # turuncu
  'talk': ((20,150,70),(34,190,95),(90,220,140)),     # yeşil
  'off':  ((95,95,104),(130,130,140),(165,165,175)),  # gri
  'wait': ((200,150,0),(235,185,30),(250,210,90)),    # sarı-amber
}
def rgb(c): return tuple(v/255 for v in c)

def fox(ctx, pal, cut_bg=None):
    d,m,l = [rgb(c) for c in pal]
    def poly(pts, col):
        ctx.move_to(*pts[0]); [ctx.line_to(*p) for p in pts[1:]]; ctx.close_path(); ctx.set_source_rgb(*col); ctx.fill()
    # gövde/kuyruk
    poly([(62,236),(168,128),(174,236)], m)
    poly([(56,236),(128,206),(174,236)], l)
    poly([(168,128),(212,118),(216,206),(174,236)], d)
    poly([(184,150),(208,144),(202,236),(182,236)], m)
    # boyun/göğüs
    poly([(150,84),(180,108),(208,70),(212,122),(168,130)], m)
    # baş
    poly([(130,20),(160,58),(150,84)], d)          # sol kulak
    poly([(160,16),(180,42),(162,48)], d)          # sağ kulak
    poly([(150,48),(228,26),(202,70),(165,72)], m) # alın/burun
    poly([(158,58),(202,70),(180,108),(150,84)], l)# yanak
    poly([(222,22),(232,26),(226,32)], (0.12,0.08,0.08)) # burun ucu
    # ses çubukları
    xs = list(range(22, 212, 17))
    for i,x in enumerate(xs):
        t = (x-26)/(210-26)
        h = 16 + 92*math.exp(-((t-0.32)/0.28)**2)
        if t > 0.62: h = max(10, 32*(1-t)/0.38+10)
        y0 = 120 - h/2
        W = 10.0; r = 5.0
        def rr():
            ctx.new_path()
            ctx.arc(x+r, y0+r, r, math.pi, 1.5*math.pi); ctx.arc(x+W-r, y0+r, r, 1.5*math.pi, 0)
            ctx.arc(x+W-r, y0+h-r, r, 0, 0.5*math.pi); ctx.arc(x+r, y0+h-r, r, 0.5*math.pi, math.pi); ctx.close_path()
        if x >= 150:   # gövdenin içinden geçen kısım: oyuk
            rr()
            if cut_bg is None: ctx.set_operator(cairo.OPERATOR_CLEAR); ctx.fill(); ctx.set_operator(cairo.OPERATOR_OVER)
            else: ctx.set_source_rgb(*rgb(cut_bg)); ctx.fill()
        else:
            rr(); ctx.set_source_rgb(*m if i%2 else d); ctx.fill()

def render(size, pal, bg=None, pad=0):
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, size, size); ctx = cairo.Context(s)
    if bg:
        rad = size*0.22; ctx.new_path()
        ctx.arc(size-rad, rad, rad, -math.pi/2, 0); ctx.arc(size-rad, size-rad, rad, 0, math.pi/2)
        ctx.arc(rad, size-rad, rad, math.pi/2, math.pi); ctx.arc(rad, rad, rad, math.pi, 1.5*math.pi); ctx.close_path()
        ctx.set_source_rgb(*rgb(bg)); ctx.fill()
    sc = (size - 2*pad) / 256
    ctx.translate(pad, pad); ctx.scale(sc, sc)
    if bg: ctx.translate(14, 6); ctx.scale(0.89, 0.89)
    fox(ctx, pal, cut_bg=bg)
    buf = bytes(s.get_data())
    im = Image.frombuffer('RGBA', (size,size), buf, 'raw', 'BGRA', 0, 1)
    return im

def ico(name, pal, bg=None):
    sizes=[16,20,24,32,40,48,64,128,256]
    imgs=[render(z, pal, bg) for z in sizes]
    imgs[-1].save(OUT+name+'.ico', sizes=[(z,z) for z in sizes], append_images=imgs[:-1])
    imgs[-1].save(OUT+name+'.png')
    return imgs

app = ico('app', PAL['app'], bg=(250,240,225))
for k in ['idle','talk','off','wait']: ico('tray-'+k, PAL[k])
# önizleme: koyu görev çubuğu üzerinde 16/24/32 boyutlar
prev = Image.new('RGBA',(560,170),(32,32,36,255))
x=10
for k in ['app','tray-idle','tray-talk','tray-off','tray-wait']:
    big = Image.open(OUT+k+'.png').resize((96,96), Image.LANCZOS); prev.alpha_composite(big,(x,8))
    for j,z in enumerate([16,24,32]):
        im = render(z, PAL['app' if k=='app' else k.split('-')[1]], (250,240,225) if k=='app' else None)
        prev.alpha_composite(im.resize((z*2,z*2), Image.NEAREST),(x+j*34, 112 if z<32 else 106))
    x+=110
prev.save(OUT+'preview.png')
print('ok')
