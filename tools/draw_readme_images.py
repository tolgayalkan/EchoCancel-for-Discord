import json,re
from playwright.sync_api import sync_playwright
W=json.load(open('waves.json'))
T=dict(
en=dict(h1='Speakers on.<br>Only <em>your voice</em> gets through.',p='EchoCancel removes game sound, videos and your friends’ voices from your microphone before they reach Discord.',chips=['Free and open source','Windows 10 / 11','No headset needed'],
 lanes=[('Your speakers play','games, videos, friends'),('Your microphone hears','your voice and all of that'),('Discord gets','only your voice')],
 parts=['Speakers only','You talk','Speakers only','You and speakers','','Speakers only'],sil='silence',
 spk='Your speakers',spk2='Everything your PC plays',mic='Your microphone',mic2='Your voice, plus the echo',dis='Discord',dis2='Input device: CABLE Output',
 l1='exact copy of the sound',l2='voice + echo',l3='only your voice',ec='removes the echo',
 cap=['Ready','You’re talking','Settings'],cap2=['Click the fox to turn it on or off','With the optional meters and stats on','Everything in one scroll'],
 st=[('talk','Talking','Your voice is on air'),('idle','Ready','Opens when you speak'),('wait','Waiting','Starting, or a device is missing'),('off','Off','Discord gets silence')]),
tr=dict(h1='Hoparlörün açık kalsın.<br>Yalnızca <em>senin sesin</em> gitsin.',p='EchoCancel oyun sesini, videoları ve arkadaşlarının sesini Discord’a ulaşmadan mikrofonundan siler.',chips=['Ücretsiz ve açık kaynak','Windows 10 / 11','Kulaklık gerekmez'],
 lanes=[('Hoparlörün çalıyor','oyun, video, arkadaşların'),('Mikrofonun duyuyor','sesin ve bunların hepsi'),('Discord’a giden','yalnızca senin sesin')],
 parts=['Yalnızca hoparlör','Sen konuşuyorsun','Yalnızca hoparlör','Sen ve hoparlör','','Yalnızca hoparlör'],sil='sessizlik',
 spk='Hoparlörün',spk2='Bilgisayarın çaldığı her şey',mic='Mikrofonun',mic2='Sesin ve hoparlörün yankısı',dis='Discord',dis2='Giriş aygıtı: CABLE Output',
 l1='sesin birebir kopyası',l2='ses + yankı',l3='yalnızca sesin',ec='yankıyı siler',
 cap=['Hazır','Konuşurken','Ayarlar'],cap2=['Açıp kapatmak için tilkiye bas','İsteğe bağlı çubuklar ve bilgiler açık','Hepsi tek kaydırmada'],
 st=[('talk','Konuşuyorsun','Sesin gidiyor'),('idle','Hazır','Sen konuşunca açılır'),('wait','Bekliyor','Açılıyor ya da bir aygıt eksik'),('off','Kapalı','Discord’a sessizlik gidiyor')]))
CSS='''@font-face{font-family:F;src:url(EchoSans.ttf)}@font-face{font-family:F;font-weight:500;src:url(EchoSansMedium.ttf)}@font-face{font-family:F;font-weight:600;src:url(EchoSansSemi.ttf)}@font-face{font-family:D;src:url(EchoDisplay.ttf)}
*{box-sizing:border-box;margin:0}body{background:transparent;width:1280px;font:20px/1.4 F;color:#fff}.c{position:relative;width:1280px;background:#000;border-radius:44px;overflow:hidden;border:1px solid #2a2a2d}
h1,h2,h3{font-family:D;font-weight:400;letter-spacing:-.01em}.s{color:#a5a5ab}
.ring{border-radius:50%;-webkit-mask:radial-gradient(farthest-side,transparent calc(100% - var(--w) - 1px),#000 calc(100% - var(--w)),#000 calc(100% - 1px),transparent)}
.or{background:conic-gradient(#1c0f02,#7a3503 50deg,#f0700c 120deg,#ff9a2a 210deg,#ffc866 290deg,#fff0d2)}.gr{background:conic-gradient(#03170b,#0b5a2c 50deg,#1fb45c 120deg,#46d982 210deg,#93f0b4 290deg,#e2ffe9)}'''
def hero(t,l):
    return f'''<div class=c style="height:600px"><div class="ring or" style="--w:80px;position:absolute;width:900px;height:900px;left:752px;top:-150px"></div>
<img src="{l}-talk-advanced.png" style="position:absolute;width:330px;right:78px;top:26px;filter:drop-shadow(0 24px 40px #000c)">
<div style="position:absolute;left:64px;top:60px;width:700px"><div style="display:flex;align-items:center;gap:16px;font:32px D"><img src="app.png" width=60>EchoCancel</div>
<h1 style="font-size:{52 if l=='en' else 50}px;line-height:1.1;margin:64px 0 22px">{t['h1'].replace('<em>','<span style="color:#8df0ae">').replace('</em>','</span>')}</h1><p style="font-size:23px;line-height:1.45;width:530px;color:#c9c9ce">{t['p']}</p></div>
<div style="position:absolute;left:64px;bottom:44px;display:flex;gap:10px">{''.join(f'<span style="font-size:18px;font-weight:500;padding:10px 20px;border-radius:24px;background:#1a1a1c">{c}</span>' for c in t['chips'])}</div></div>'''
def diff(t,l):
    X,WW,b=64,1152,[0,12,24,34,46,50,62]; o=f'<svg width=1280 height=640 style="display:block" font-family=F>'
    sx=lambda s:X+s/62*WW
    for i in (1,3): o+=f'<rect x={sx(b[i])} y=30 width={sx(b[i+1])-sx(b[i])} height=580 rx=24 fill="#141416"/>'
    for i,p in enumerate(t['parts']): o+=f'<text x={(sx(b[i])+sx(b[i+1]))/2} y=66 fill="#c9c9ce" font-size={17} text-anchor=middle>{p}</text>'
    for r,(w,c) in enumerate(zip(W,('#7f93ff','#ffb04a','#5be592'))):
        cy=208+r*180; pts=[(X+i/len(w)*WW,cy-v[0]*64) for i,v in enumerate(w)]+[(X+i/len(w)*WW,cy+w[i][1]*64) for i in range(len(w)-1,-1,-1)]
        o+=f'<line x1={X} x2={X+WW} y1={cy} y2={cy} stroke="#39393d" stroke-width=2 /><polygon points="{" ".join(f"{x:.1f},{y:.1f}" for x,y in pts)}" fill="{c}" stroke="{c}" stroke-width=1.4 stroke-linejoin=round />'
        a,s=t['lanes'][r]; o+=f'<text x={X} y={cy-78} font-family=D font-size=24 fill="#fff">{a}<tspan font-family=F font-size=18 fill="#a5a5ab" dx=12>{s}</tspan></text>'
        if r==2:
            for i in (0,2,5): o+=f'<text x={(sx(b[i])+sx(b[i+1]))/2} y={cy+30} fill="#a5a5ab" font-size=17 text-anchor=middle>{t["sil"]}</text>'
    return f'<div class=c style="height:640px">{o}</svg></div>'
IC=dict(s='<path d="M8 24v16h10l14 12V12L18 24zM42 24a12 12 0 0 1 0 16M50 16a24 24 0 0 1 0 32"/>',m='<rect x=22 y=6 width=20 height=32 rx=10 /><path d="M12 30a20 20 0 0 0 40 0M32 50v8"/>',d='<path d="M10 14h44v32H30L18 56V46h-8z"/><path d="M22 30h.1M32 30h.1M42 30h.1" stroke-width=6 />')
def how(t,l):
    ic=lambda k,c:f'<svg width=56 height=56 viewBox="0 0 64 64" fill=none stroke="{c}" stroke-width=4 stroke-linecap=round stroke-linejoin=round>{IC[k]}</svg>'
    node=lambda x,y,k,c,a,s:f'<div style="position:absolute;left:{x}px;top:{y}px;width:300px">{ic(k,c)}<h3 style="font-size:28px;margin-top:10px">{a}</h3><div class=s style="font-size:19px">{s}</div></div>'
    lab=lambda x,y,s,c:f'<text x={x} y={y} font-size=19 fill="{c}" text-anchor=middle>{s}</text>'
    return f'''<div class=c style="height:460px">{node(64,56,'s','#7f93ff',t['spk'],t['spk2'])}{node(64,270,'m','#ffb04a',t['mic'],t['mic2'])}{node(956,150,'d','#5be592',t['dis'],t['dis2'])}
<svg width=1280 height=460 style="position:absolute;left:0;top:0" font-family=F fill=none stroke-width=5 stroke-linecap=round>
<path d="M360 116 H440 C500 116 510 190 548 196" stroke="#7f93ff"/><path d="M360 330 H440 C500 330 510 270 548 264" stroke="#ffb04a"/><path d="M780 230 H914" stroke="#5be592"/><path d="M900 216 l16 14 l-16 14" stroke="#5be592" stroke-linejoin=round />
<g stroke=none>{lab(440,94,t['l1'],'#a9b7ff')}{lab(440,364,t['l2'],'#ffc97f')}{lab(850,206,t['l3'],'#8df0ae')}</g></svg>
<div class="ring gr" style="--w:21px;position:absolute;left:550px;top:115px;width:230px;height:230px"></div><img src="tray-talk.png" style="position:absolute;left:616px;top:181px;width:98px"><div style="position:absolute;left:530px;top:362px;width:270px;text-align:center"><b style="font:24px D">EchoCancel</b><div class=s style="font-size:19px">{t['ec']}</div></div></div>'''
def app(t,l):
    f=['ready','talk-advanced','settings']
    return '<div class=c style="padding:52px 48px 44px;background:#1b1209;border-color:#3a2a17;display:grid;grid-template-columns:repeat(3,1fr);gap:28px;align-items:end;text-align:center">'+''.join(f'<div><img src="{l}-{n}.png" width=346 style="display:block;margin:0 auto 22px"><h3 style="font-size:26px">{a}</h3><div style="font-size:18px;color:#c9bfb4">{b}</div></div>' for n,a,b in zip(f,t['cap'],t['cap2']))+'</div>'
def states(t,l):
    return '<div class=c style="padding:36px 40px;display:grid;grid-template-columns:repeat(4,1fr);gap:20px">'+''.join(f'<div style="text-align:center"><img src="sys-{k}.png" width=84 style="display:block;margin:0 auto 14px"><h3 style="font-size:24px">{a}</h3><div class=s style="font-size:18px;line-height:1.35">{b}</div></div>' for k,a,b in t['st'])+'</div>'
import sys; sys.path.insert(0,'/home/claude/tray'); import t as tr
for k,s in tr.ST.items(): tr.render(tr.A,256,s).save(f'sys-{k}.png')
import os
with sync_playwright() as p:
    b=p.chromium.launch(); pg=b.new_page(viewport=dict(width=1280,height=1000),device_scale_factor=2)
    os.makedirs('out',exist_ok=True)
    for l,t in T.items():
        for n,fn in dict(hero=hero,difference=diff,how=how,app=app,states=states).items():
            open('x.html','w').write(f'<!doctype html><meta charset=utf-8><style>{CSS}</style>{fn(t,l)}'); pg.goto('file:///home/claude/page/x.html'); pg.wait_for_timeout(250)
            pg.locator('.c').screenshot(path=f'out/{n}-{l}.png',omit_background=True)
