"""Weapon and ammo designs for الحق التمر in the game's flat style (three-stroke tubes like the original نبّاطة)."""
import math, os, re, subprocess
W='/tmp/claude-0/-home-claude/6e8e3615-99ff-5da5-8755-bcf05d1bd992/scratchpad/wpn/'

def tube(d, dark, mid, light, w=12.2, op=1.0, extra=''):
    return (f'<g opacity="{op}" {extra}><path d="{d}" fill="none" stroke="{dark}" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round"/>'
            f'<path d="{d}" transform="translate(-1.2 -1.2)" fill="none" stroke="{mid}" stroke-width="{w*0.62:.2f}" stroke-linecap="round" stroke-linejoin="round"/>'
            f'<path d="{d}" transform="translate(-2.3 -2.3)" fill="none" stroke="{light}" stroke-width="{w*0.19:.2f}" stroke-linecap="round" stroke-linejoin="round" opacity="0.9"/></g>')

def svg(body, vb=(-34,-40,68,100), defs=''):
    x,y,w,h=vb
    m=re.search(r'<!--B-->(.*?)<!--/B-->', body, re.S)
    if m: body=m.group(1)+body.replace(m.group(0),'')
    return f'<svg xmlns="http://www.w3.org/2000/svg" width="{w*5}" height="{h*5}" viewBox="{x} {y} {w} {h}"><defs>{defs}</defs>{body}</svg>'

# the fork: junction J (0,0), prong tips (-15,-24) and (15,-24), handle to (0,36)
FORK='M15 -24 Q 13 -9 0 0 Q -13 -9 -15 -24 M0 0 L 0 36'
LT,RT=(-15,-24),(15,-24)

BANDS_BEHIND=True
def bands(col, pouch=('#5E3A22','#8A5A36'), w=4.4):
    # pulled back: from each tip down past the handle to the pouch, with a pebble in it (drawn behind the fork by svg())
    b=(f'<path d="M-15 -24 L -6.5 47" fill="none" stroke="{col}" stroke-width="{w}" stroke-linecap="round"/>'
       f'<path d="M15 -24 L 6.5 47" fill="none" stroke="{col}" stroke-width="{w}" stroke-linecap="round"/>'
       f'<g transform="translate(0 48)"><rect x="-9" y="-5" width="18" height="10" rx="4.8" fill="{pouch[0]}"/><rect x="-9" y="-5" width="18" height="7.4" rx="3.7" fill="{pouch[1]}"/>'
       f'<ellipse cx="0" cy="-3.4" rx="4.6" ry="3.4" fill="#B09E84"/><ellipse cx="-1" cy="-4.2" rx="3.4" ry="2.4" fill="#DCD0BC"/></g>')
    return '<!--B-->'+b+'<!--/B-->' 

def tips(dark, mid, r=6.1):
    return ''.join(f'<circle cx="{x}" cy="{y}" r="{r}" fill="{dark}"/><circle cx="{x-1.2}" cy="{y-1.2}" r="{r*0.72:.2f}" fill="{mid}"/>' for x,y in (LT,RT))

def wrap(y, col, w=14, h=5.4):
    return f'<rect x="{-w/2}" y="{y-h/2}" width="{w}" height="{h}" rx="{h/2}" fill="{col}"/>'

# ---------------------------------------------------------------- slingshots
def sl_default():
    return svg(tube(FORK,'#8C5428','#BE7C40','#E3A86A')+wrap(18,'#2EC4A0')+wrap(27,'#2EC4A0')+tips('#8C5428','#BE7C40')+bands('#EE5A4A'))

def sl_sadu():
    pat=('<pattern id="sadu" width="8" height="20" patternUnits="userSpaceOnUse" x="-4" y="9">'
         '<rect width="8" height="20" fill="#B3262E"/><rect y="0" width="8" height="2.6" fill="#1E1A22"/><rect y="17.4" width="8" height="2.6" fill="#1E1A22"/>'
         '<path d="M0 10 L4 5 L8 10 L4 15 Z" fill="#F4ECDC"/><path d="M2.2 10 L4 7.6 L5.8 10 L4 12.4 Z" fill="#1E1A22"/>'
         '<rect y="4" width="8" height="0.9" fill="#F4ECDC"/><rect y="15.1" width="8" height="0.9" fill="#F4ECDC"/></pattern>')
    tass=''.join(f'<path d="M{x} {y+5} l -1.6 9 M{x} {y+5} l 0 10 M{x} {y+5} l 1.6 9" stroke="{c}" stroke-width="1.5" stroke-linecap="round"/><circle cx="{x}" cy="{y+5.5}" r="2.2" fill="#1E1A22"/>'
                for (x,y),c in ((LT,'#B3262E'),(RT,'#B3262E')))
    body=(tube(FORK,'#3F1E12','#6E3420','#9C5638')+f'<rect x="-7" y="9" width="14" height="20" rx="3" fill="url(#sadu)"/>'
          +tips('#3F1E12','#6E3420')+tass+bands('#1E1A22',('#7A1F1F','#B3262E')))
    return svg(body,defs=pat)

def sl_palm():
    notches=''.join(f'<path d="M{-15+i*0.0} 0" />' for i in range(0))
    n=''
    for t in (0.25,0.5,0.75):
        for sgn in (-1,1):
            x=sgn*(15*(1-t)**2*1+13*2*t*(1-t)*0+0); 
    # notches along each prong (quadratic) and handle
    def q(p0,p1,p2,t):
        return ((1-t)**2*p0[0]+2*t*(1-t)*p1[0]+t*t*p2[0], (1-t)**2*p0[1]+2*t*(1-t)*p1[1]+t*t*p2[1])
    for p0,p1 in (((15,-24),(13,-9)),((-15,-24),(-13,-9))):
        for t in (0.3,0.62):
            x,y=q(p0,p1,(0,0),t)
            n+=f'<path d="M{x-4.6:.1f} {y+1.4:.1f} Q {x:.1f} {y-1.4:.1f} {x+4.6:.1f} {y+1.4:.1f}" fill="none" stroke="#8A5A1E" stroke-width="1.3" stroke-linecap="round"/>'
    for y in (6,):
        n+=f'<path d="M-4.6 {y} Q 0 {y-2.4} 4.6 {y}" fill="none" stroke="#8A5A1E" stroke-width="1.3" stroke-linecap="round"/>'
    weave='<pattern id="khous" width="6" height="6" patternUnits="userSpaceOnUse" x="-3" y="12"><rect width="6" height="6" fill="#D9B25F"/><path d="M0 6 L6 0 M-1 1 L1 -1 M5 7 L7 5" stroke="#B98E3E" stroke-width="2.2"/><path d="M0 0 L6 6" stroke="#EED08A" stroke-width="1.2"/></pattern>'
    dates=('<path d="M0 2 Q -5 6 -8 12" fill="none" stroke="#6B4A2A" stroke-width="1"/>'
           +''.join(f'<g transform="translate({x} {y}) rotate({r})"><ellipse rx="2.6" ry="3.6" fill="#6B2E12"/><ellipse cx="-0.8" cy="-1.3" rx="0.8" ry="1.3" fill="#B0603A"/></g>'
                    for x,y,r in ((-10,14,-15),(-6,15.5,10),(-8,18.5,0))))
    body=(tube(FORK,'#9A6B2B','#C9963F','#F1D28E')+n+'<rect x="-7" y="12" width="14" height="17" rx="3" fill="url(#khous)"/>'
          +tips('#9A6B2B','#C9963F')+bands('#3E7D3A',('#5C3A1A','#86592E'))+dates)
    return svg(body,defs=weave)

def sl_najdi():
    cols=['#D9483B','#2F6DB5','#F2B530','#2E9E63']
    tri=''
    def q(p0,p1,p2,t):
        return ((1-t)**2*p0[0]+2*t*(1-t)*p1[0]+t*t*p2[0], (1-t)**2*p0[1]+2*t*(1-t)*p1[1]+t*t*p2[1])
    k=0
    for p0,p1 in (((15,-24),(13,-9)),((-15,-24),(-13,-9))):
        for t in (0.18,0.42,0.66):
            x,y=q(p0,p1,(0,0),t); c=cols[k%4]; k+=1
            tri+=f'<path d="M{x-2.6:.1f} {y+1.6:.1f} L {x:.1f} {y-2.4:.1f} L {x+2.6:.1f} {y+1.6:.1f} Z" fill="{c}"/>'
    hand=''.join(f'<rect x="-6.2" y="{8+i*4.6:.1f}" width="12.4" height="3.2" rx="1" fill="{cols[i%4]}"/>' for i in range(5))
    hand+=''.join(f'<path d="M{-6+i*4} 31 L {-4+i*4} 28 L {-2+i*4} 31 Z" fill="{cols[(i+1)%4]}"/>' for i in range(3))
    body=(tube(FORK,'#B7AFA2','#EDE6DA','#FFFFFF')+tri+hand+tips('#2F6DB5','#5B8FD6')+bands('#2F6DB5',('#1F3F73','#2F6DB5')))
    return svg(body)

def feather_wing(sgn):
    # a wing sweeping from the junction out to the tip, three feather fingers at the end
    s=sgn
    p=(f'M0 0 C {s*6} -6 {s*12} -14 {s*15} -27 C {s*17} -24 {s*18} -20 {s*17.5} -16 C {s*20} -15 {s*21} -11 {s*20} -8 '
       f'C {s*21} -6 {s*20.5} -3 {s*18.5} -1.5 C {s*13} 2 {s*6} 4 0 6 Z')
    return (f'<path d="{p}" fill="#7B4A2A"/><path d="{p}" transform="translate({-s*1.2} -1.6) scale(0.86)" fill="#C08A55"/>'
            f'<path d="M{s*4} -1 C {s*9} -6 {s*12} -13 {s*14.5} -22" fill="none" stroke="#F1D9B0" stroke-width="1.3" stroke-linecap="round"/>'
            f'<path d="M{s*8} 1 C {s*12} -2 {s*15} -6 {s*17} -10" fill="none" stroke="#5E3620" stroke-width="1" stroke-linecap="round"/>')

def sl_falcon():
    tail=('<path d="M-4 4 L -6.5 36 Q 0 40 6.5 36 L 4 4 Z" fill="#7B4A2A"/><path d="M-2.6 6 L -4.4 34 Q 0 37 4.4 34 L 2.6 6 Z" fill="#C08A55"/>'
          '<path d="M0 8 L 0 35 M-2 10 L -3 33 M2 10 L 3 33" stroke="#7B4A2A" stroke-width="0.8"/>'
          '<path d="M-6 22 Q 0 25 6 22" fill="none" stroke="#5E3A22" stroke-width="3.2" stroke-linecap="round"/><circle cx="5" cy="27" r="2.6" fill="#E6B422"/><circle cx="4.3" cy="26.2" r="0.9" fill="#FFF3B0"/>')
    head=('<circle cx="0" cy="-1" r="7.4" fill="#5E3620"/><circle cx="0" cy="-1.6" r="6.4" fill="#8A5A36"/>'
          '<path d="M-4.6 0 Q -1 5.5 0 5.8 Q 1 5.5 4.6 0 Q 2 2 0 2 Q -2 2 -4.6 0 Z" fill="#F4E4C4"/>'
          '<circle cx="-2.7" cy="-2.6" r="1.9" fill="#1E1A22"/><circle cx="2.7" cy="-2.6" r="1.9" fill="#1E1A22"/><circle cx="-3.2" cy="-3.2" r="0.6" fill="#fff"/><circle cx="2.2" cy="-3.2" r="0.6" fill="#fff"/>'
          '<path d="M-1.6 -0.4 L 1.6 -0.4 L 0 3.4 Z" fill="#F2B530"/><path d="M-4.2 -0.6 Q -3.6 2.2 -2.4 3" fill="none" stroke="#3B2416" stroke-width="1"/><path d="M4.2 -0.6 Q 3.6 2.2 2.4 3" fill="none" stroke="#3B2416" stroke-width="1"/>')
    body=feather_wing(-1)+feather_wing(1)+tail+head+bands('#A86B3C',('#5E3A22','#8A5A36'))
    return svg(body)

def sl_pearl():
    pearl=lambda x,y,r: (f'<circle cx="{x}" cy="{y}" r="{r}" fill="url(#pearlg)"/><circle cx="{x-r*0.35:.1f}" cy="{y-r*0.38:.1f}" r="{r*0.28:.1f}" fill="#fff"/>')
    defs=('<radialGradient id="pearlg" cx="0.4" cy="0.35" r="0.7"><stop offset="0" stop-color="#FFFFFF"/><stop offset="0.6" stop-color="#EDE6F2"/><stop offset="1" stop-color="#C9BBD6"/></radialGradient>'
          '<linearGradient id="nacre" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#FFFFFF"/><stop offset="0.5" stop-color="#F7D9EC"/><stop offset="1" stop-color="#BDEBF2"/></linearGradient>')
    inlay=''.join(f'<path d="M{x} {y-2.4} L {x+1.8} {y} L {x} {y+2.4} L {x-1.8} {y} Z" fill="url(#nacre)"/>' for x,y in ((-10.5,-12),(10.5,-12),(-5.5,-4),(5.5,-4),(0,8)))
    rope=''.join(f'<path d="M-5.6 {y} L 5.6 {y-3}" stroke="#C9A66B" stroke-width="2.4" stroke-linecap="round"/><path d="M-5.6 {y+0.8} L 5.6 {y-2.2}" stroke="#A88446" stroke-width="0.9"/>' for y in range(14,32,3))
    body=(tube(FORK,'#3E2614','#6B4423','#9A6A3E')+inlay+rope+pearl(-15,-24,6)+pearl(15,-24,6)+bands('#DDE3EA',('#3E2614','#6B4423'),w=3.4))
    return svg(body,defs=defs)

def sl_rose():
    pet=''
    for i,a in enumerate((-70,-35,0,35,70,180)):
        c=('#C98A6B','#E9B79A','#F4D2BE')[i%3]
        pet+=f'<g transform="rotate({a})"><ellipse cx="0" cy="-6.5" rx="4.2" ry="7" fill="#A8644A"/><ellipse cx="-0.6" cy="-7" rx="3.2" ry="5.8" fill="{c}"/><path d="M0 -1 L 0 -11" stroke="#FBE6D9" stroke-width="0.7"/></g>'
    tipcr=''.join(f'<g transform="translate({x} {y})"><path d="M0 -6.5 L 4.6 0 L 0 6 L -4.6 0 Z" fill="#A8644A"/><path d="M0 -5 L 3.2 -0.4 L 0 4 L -3.2 -0.4 Z" fill="#F4D2BE"/><path d="M0 -5 L 0 4" stroke="#FFFFFF" stroke-width="0.6" opacity="0.8"/></g>' for x,y in (LT,RT))
    body=tube(FORK,'#A8644A','#D99A7E','#F6CDB8')+wrap(20,'#C98A6B')+wrap(28,'#E9B79A')+tipcr+bands('#D8B27A',('#8E5A3E','#C98A6B'))+pet
    return svg(body)

def sl_neon():
    defs='<filter id="glow" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="2.2"/></filter>'
    edge=f'<path d="{FORK}" fill="none" stroke="#22E1FF" stroke-width="14.5" stroke-linecap="round" stroke-linejoin="round" filter="url(#glow)" opacity="0.85"/>'
    core=f'<path d="{FORK}" fill="none" stroke="#7FF3FF" stroke-width="13.6" stroke-linecap="round" stroke-linejoin="round"/>'
    body=(edge+core+tube(FORK,'#14142C','#24244C','#3C3C78',w=11.2)
          +''.join(f'<circle cx="{x}" cy="{y}" r="7" fill="#FF3FD1" filter="url(#glow)"/><circle cx="{x}" cy="{y}" r="4.6" fill="#FF8FE6"/><circle cx="{x-1}" cy="{y-1}" r="1.6" fill="#fff"/>' for x,y in (LT,RT))
          +'<path d="M-15 -24 Q -12 -2 -8 13 M15 -24 Q 12 -2 8 13" fill="none" stroke="#FF3FD1" stroke-width="5" filter="url(#glow)"/>'
          +bands('#FF8FE6',('#5A1450','#A0288C'),w=3.2)
          +'<rect x="-5" y="12" width="10" height="16" rx="2" fill="#22E1FF" opacity="0.25"/><path d="M-3 16 L 3 16 M-3 20 L 3 20 M-3 24 L 3 24" stroke="#7FF3FF" stroke-width="1.2"/>')
    return svg(body,defs=defs)

def sl_gold():
    gem=lambda x,y,c1,c2: f'<g transform="translate({x} {y})"><path d="M0 -6 L 5.2 -1.5 L 3.2 5 L -3.2 5 L -5.2 -1.5 Z" fill="{c1}"/><path d="M0 -6 L 2.4 -1 L 0 4.4 L -2.4 -1 Z" fill="{c2}"/><circle cx="-1.6" cy="-2.6" r="1" fill="#fff"/></g>'
    fil=('<path d="M-4 12 q 4 3 0 6 q -4 3 0 6 q 4 3 0 6" fill="none" stroke="#8A6212" stroke-width="1"/>'
         '<path d="M4 12 q -4 3 0 6 q 4 3 0 6 q -4 3 0 6" fill="none" stroke="#8A6212" stroke-width="1"/>')
    body=(tube(FORK,'#8A6212','#D4A21C','#FFE07A')+fil+'<circle cx="0" cy="34" r="3.2" fill="#FFE07A"/>'
          +'<circle cx="-15" cy="-24" r="6.4" fill="#8A6212"/><circle cx="15" cy="-24" r="6.4" fill="#8A6212"/>'+gem(-15,-24,'#9E0F22','#E8384F')+gem(15,-24,'#9E0F22','#E8384F')
          +bands('#7A0E1C',('#4A0812','#7A0E1C'))+'<g transform="translate(0 1)"><path d="M0 -5 L 4 0 L 0 5 L -4 0 Z" fill="#137A44"/><path d="M0 -3.4 L 2 0 L 0 3.4 L -2 0 Z" fill="#3FD08A"/></g>')
    return svg(body)

def sl_shemagh():
    defs=('<pattern id="chk" width="4" height="4" patternUnits="userSpaceOnUse"><rect width="4" height="4" fill="#FFFFFF"/>'
          '<rect width="2" height="2" fill="#E8384F"/><rect x="2" y="2" width="2" height="2" fill="#E8384F"/><rect x="2" y="0" width="1" height="1" fill="#F7B5BF"/></pattern>')
    base=f'<path d="{FORK}" fill="none" stroke="#B02A3C" stroke-width="12.6" stroke-linecap="round" stroke-linejoin="round"/>'
    cloth=f'<path d="{FORK}" fill="none" stroke="url(#chk)" stroke-width="10.4" stroke-linecap="round" stroke-linejoin="round"/>'
    agal='<ellipse cx="0" cy="3" rx="7.6" ry="2.6" fill="none" stroke="#1E1A22" stroke-width="2.6"/><ellipse cx="0" cy="7.4" rx="7" ry="2.4" fill="none" stroke="#1E1A22" stroke-width="2.6"/>'
    fringe=''.join(f'<path d="M{x-3} {y-5} l -1 -5 M{x} {y-6} l 0 -5 M{x+3} {y-5} l 1 -5" stroke="#FFFFFF" stroke-width="1.3" stroke-linecap="round"/>' for x,y in (LT,RT))
    body=base+cloth+agal+''.join(f'<circle cx="{x}" cy="{y}" r="6" fill="#B02A3C"/><circle cx="{x-1}" cy="{y-1}" r="4.3" fill="url(#chk)"/>' for x,y in (LT,RT))+fringe+bands('#E8384F',('#7A1F1F','#B02A3C'))
    return svg(body,defs=defs)

def sl_melon():
    stripes=''
    def q(p0,p1,p2,t):
        return ((1-t)**2*p0[0]+2*t*(1-t)*p1[0]+t*t*p2[0], (1-t)**2*p0[1]+2*t*(1-t)*p1[1]+t*t*p2[1])
    for p0,p1 in (((15,-24),(13,-9)),((-15,-24),(-13,-9))):
        for t in (0.12,0.32,0.52,0.72):
            x,y=q(p0,p1,(0,0),t)
            stripes+=f'<path d="M{x-3.8:.1f} {y-1:.1f} q 3.8 1.6 7.6 0" fill="none" stroke="#1F5E25" stroke-width="1.6" stroke-linecap="round"/>'
    slice_=('<path d="M-9 8 L 9 8 L 0 36 Z" fill="#2E7D32"/><path d="M-7.2 9.6 L 7.2 9.6 L 0 33 Z" fill="#C8F0A0"/><path d="M-6.2 10.6 L 6.2 10.6 L 0 31 Z" fill="#F0485E"/>'
            +''.join(f'<ellipse cx="{x}" cy="{y}" rx="0.8" ry="1.3" fill="#1E1A22" transform="rotate(15 {x} {y})"/>' for x,y in ((-2.6,14),(2.4,15),(0,20),(-1.4,25),(1.6,24))))
    tipsm=''.join(f'<circle cx="{x}" cy="{y}" r="6" fill="#2E7D32"/><circle cx="{x}" cy="{y}" r="4.6" fill="#F0485E"/><ellipse cx="{x-1.8}" cy="{y+1.2}" rx="0.6" ry="1" fill="#1E1A22"/><ellipse cx="{x+1.8}" cy="{y+1.2}" rx="0.6" ry="1" fill="#1E1A22"/><ellipse cx="{x}" cy="{y-1.6}" rx="0.6" ry="1" fill="#1E1A22"/>' for x,y in (LT,RT))
    body=tube('M15 -24 Q 13 -9 0 0 Q -13 -9 -15 -24 M0 0 L 0 9','#2E7D32','#6DBF5A','#C8F0A0')+stripes+slice_+tipsm+bands('#FF6F91',('#B03A5B','#FF6F91'))
    return svg(body)

SLINGS=[('sl_default','نبّاطة الحارة',0,sl_default),('sl_shemagh','الشماغ',300,sl_shemagh),('sl_palm','جريد النخل',350,sl_palm),
        ('sl_melon','البطيخة',400,sl_melon),('sl_sadu','السدو',500,sl_sadu),('sl_najdi','الباب النجدي',600,sl_najdi),
        ('sl_rose','وردة الصحراء',700,sl_rose),('sl_pearl','اللؤلؤ',800,sl_pearl),('sl_falcon','الصقر',1000,sl_falcon),
        ('sl_neon','النيون',1000,sl_neon),('sl_gold','الذهب',1500,sl_gold)]

def render(name, s, scale=1.0):
    p=W+'svg/'+name+'.svg'; open(p,'w').write(s)
    out=W+'svg/'+name+'.png'
    subprocess.run(['rsvg-convert','-z',str(scale),'-o',out,p],check=True)
    return out

if __name__=='__main__':
    for n,_,_,f in SLINGS: render(n,f())
    print('ok')

# ---------------------------------------------------------------- bows (target to the left, string on the right)
def limb(sgn, reach=14, tip=9, top=52):
    s=sgn
    return f'M0 {s*10} C 3 {s*26} {reach-2} {s*(top-14)} {reach} {s*(top-8)} C {reach+1} {s*(top-5)} {reach-1} {s*(top-2)} {tip} {s*top}'

def arrow(x0=13.5, x1=-30, shaft='#C9A66B', head=('#5C6670','#B8C2CC'), fl=('#E8384F','#FFFFFF'), y=0):
    return (f'<path d="M{x0} {y} L {x1+5} {y}" stroke="#8A6A3A" stroke-width="2.6" stroke-linecap="round"/><path d="M{x0} {y-0.5} L {x1+5} {y-0.5}" stroke="{shaft}" stroke-width="1.4"/>'
            f'<path d="M{x1} {y} L {x1+7} {y-3.6} L {x1+5.5} {y} L {x1+7} {y+3.6} Z" fill="{head[0]}"/><path d="M{x1+1.4} {y-0.3} L {x1+6.4} {y-2.6} L {x1+5.4} {y-0.3} Z" fill="{head[1]}"/>'
            f'<path d="M{x0-1} {y} L {x0-8} {y-5} L {x0-12} {y-5} L {x0-6} {y} Z" fill="{fl[0]}"/><path d="M{x0-1} {y} L {x0-8} {y+5} L {x0-12} {y+5} L {x0-6} {y} Z" fill="{fl[0]}"/>'
            f'<path d="M{x0-3} {y} L {x0-8} {y-3} L {x0-10} {y-3} Z" fill="{fl[1]}" opacity="0.8"/><circle cx="{x0}" cy="{y}" r="1.4" fill="#3A2A1A"/>')

def bvb(): return (-34,-60,60,120)

def bow_bedouin():
    d=limb(-1)+' '+limb(1)
    tass='<path d="M-1 6 l -3 14 M-1 6 l 0 15 M-1 6 l 3 14" stroke="#B3262E" stroke-width="1.6" stroke-linecap="round"/><circle cx="-1" cy="7" r="2.4" fill="#1E1A22"/>'
    body=(f'<path d="M9 -52 L 9 52" stroke="#F4ECDC" stroke-width="1.3"/>'+tube(d,'#6B3E1E','#A2652F','#D79A5C',w=7.5)
          +'<rect x="-4.5" y="-9" width="9" height="18" rx="3" fill="#3E2614"/><path d="M-4.5 -6 L 4.5 -3 M-4.5 -1 L 4.5 2 M-4.5 4 L 4.5 7" stroke="#5E3A22" stroke-width="1.2"/>'
          +tass+arrow(9))
    return svg(body,vb=bvb())

def bow_crescent():
    defs='<linearGradient id="silv" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#8E9AAE"/><stop offset="0.55" stop-color="#E8EEF8"/><stop offset="1" stop-color="#B9C3D4"/></linearGradient>'
    cres='M10 -50 C -26 -36 -26 36 10 50 C -12 32 -12 -32 10 -50 Z'
    stars=''.join(f'<path d="M0 0 L {x} {y}" stroke="#E6B422" stroke-width="0.6"/><g transform="translate({x} {y})"><path d="M0 -3.4 L 1 -1 L 3.4 -1 L 1.5 0.6 L 2.2 3 L 0 1.6 L -2.2 3 L -1.5 0.6 L -3.4 -1 L -1 -1 Z" fill="#FFD447"/></g>' for x,y in ((-6,14),(-1,19)))
    body=(f'<path d="M10 -50 L 10 50" stroke="#FFFFFF" stroke-width="1.3"/><path d="{cres}" fill="#6E7A90"/><path d="{cres}" transform="translate(-0.8 0)" fill="url(#silv)"/>'
          +'<path d="M-9 -20 C -13 -8 -13 8 -9 20" fill="none" stroke="#FFFFFF" stroke-width="1.2" opacity="0.8"/>'
          +'<rect x="-14.5" y="-7" width="8" height="14" rx="3" fill="#B8860B"/><rect x="-13.5" y="-6" width="5.4" height="12" rx="2.4" fill="#E6B422"/>'+stars+arrow(10))
    return svg(body,vb=bvb(),defs=defs)

def wing_limb(sgn):
    s=sgn
    out=f'M0 {s*8} C 4 {s*22} 10 {s*36} 13 {s*50} C 9 {s*48} 7 {s*46} 6 {s*42} C 3 {s*44} 1 {s*42} 0 {s*38} C -2 {s*36} -3 {s*30} -2 {s*24} C -4 {s*20} -4 {s*14} -3 {s*8} Z'
    return (f'<path d="{out}" fill="#7B4A2A"/><path d="{out}" transform="translate(0.6 {-s*0.8}) scale(0.92)" fill="#C08A55"/>'
            f'<path d="M1 {s*12} C 4 {s*24} 8 {s*36} 11 {s*47}" fill="none" stroke="#F1D9B0" stroke-width="1.1" stroke-linecap="round"/>')

def bow_falcon():
    head=('<g transform="translate(-4 0)"><circle r="7" fill="#5E3620"/><circle r="6" fill="#8A5A36"/><path d="M-6 1 L -11 3 L -6 4.4 Z" fill="#F2B530"/>'
          '<circle cx="-2.6" cy="-1.6" r="1.8" fill="#1E1A22"/><circle cx="-3" cy="-2" r="0.6" fill="#fff"/><path d="M-4 1 Q -1 6 3 4" fill="#F4E4C4"/></g>')
    body=f'<path d="M12.5 -49 L 12.5 49" stroke="#E6B422" stroke-width="1.3"/>'+wing_limb(-1)+wing_limb(1)+head+arrow(12.5)
    return svg(body,vb=bvb())

def bow_warrior():
    d=limb(-1,reach=12,tip=7,top=42)+' '+limb(1,reach=12,tip=7,top=42)
    blades=''.join(f'<path d="M7 {s*42} L 1 {s*49} L 10 {s*45} Z" fill="#C9D2DC"/><path d="M7 {s*42} L 3 {s*47} L 8.6 {s*44.4} Z" fill="#FFFFFF"/>' for s in (-1,1))
    gold=f'<path d="{d}" fill="none" stroke="#E6B422" stroke-width="1" transform="translate(-2.6 0)"/>'
    tass='<path d="M-2 8 l -2 11 M-2 8 l 0 12 M-2 8 l 2 11" stroke="#1E1A22" stroke-width="1.4"/><path d="M-3 11 l 2 0 M-3 14 l 2 0" stroke="#B3262E" stroke-width="1.6"/>'
    body=(f'<path d="M7 -42 L 7 42" stroke="#F4ECDC" stroke-width="1.2"/>'+tube(d,'#121218','#2A2A34','#55556A',w=7)+gold+blades
          +'<rect x="-4.6" y="-8" width="9.2" height="16" rx="3" fill="#8E1B24"/><rect x="-4.6" y="-8" width="9.2" height="2.2" fill="#E6B422"/><rect x="-4.6" y="5.8" width="9.2" height="2.2" fill="#E6B422"/>'
          +'<path d="M-4.6 -3 L 4.6 0 M-4.6 1 L 4.6 4" stroke="#B3262E" stroke-width="1.2"/><g transform="translate(-6 0)"><path d="M0 -3 L 2.4 0 L 0 3 L -2.4 0 Z" fill="#E8384F"/><circle cx="-0.6" cy="-0.8" r="0.6" fill="#fff"/></g>'
          +tass+arrow(7,x1=-27,fl=('#1E1A22','#E6B422')))
    return svg(body,vb=bvb())

BOWS=[('bow_bedouin','قوس البدو',1800,bow_bedouin),('bow_crescent','قوس الهلال',2200,bow_crescent),
      ('bow_falcon','قوس الصقر',2600,bow_falcon),('bow_warrior','قوس المحارب',3500,bow_warrior)]

# ---------------------------------------------------------------- rocks with their trails (flying right; trail to the left)
import random
def rvb(): return (-150,-28,180,56)

def rock_shape(r=9.5, seed=1, rot=10):
    rnd=random.Random(seed); pts=[]
    for i in range(9):
        a=i/9*2*math.pi; k=r*(0.82+0.22*rnd.random()); pts.append((k*math.cos(a), k*0.86*math.sin(a)))
    d='M'+' L '.join(f'{x:.1f} {y:.1f}' for x,y in pts)+' Z'
    return d

def rock(base, light, glint='#FFFFFF', r=9.5, seed=1, extra=''):
    d=rock_shape(r,seed)
    return (f'<g transform="rotate(12)"><path d="{d}" fill="{base}" stroke="{base}" stroke-width="2.2" stroke-linejoin="round"/>'
            f'<path d="{d}" transform="translate(-1.2 -1.3) scale(0.8)" fill="{light}" stroke="{light}" stroke-width="1.6" stroke-linejoin="round"/>'
            f'<ellipse cx="-3.2" cy="-3.2" rx="2.8" ry="1.6" fill="{glint}" opacity="0.9"/>{extra}</g>')

def rk_plain():
    dust=''.join(f'<circle cx="{-18-i*13}" cy="{(i%2)*3-1}" r="{5-i*0.6:.1f}" fill="#D8CCB6" opacity="{0.55-i*0.07:.2f}"/>' for i in range(7))
    return svg(dust+rock('#B09E84','#DCD0BC','#F6F0E6'),vb=rvb())

def flame(x, s, c1, c2, c3, op=1):
    return (f'<g transform="translate({x} 0) scale({s})" opacity="{op}"><path d="M18 0 C 6 -10 -10 -9 -22 -2 C -10 -4 -6 2 -20 6 C -6 8 8 8 18 0 Z" fill="{c1}"/>'
            f'<path d="M16 0 C 6 -6 -4 -6 -12 -1 C -4 -1 -2 3 -10 5 C 0 6 8 5 16 0 Z" fill="{c2}"/><path d="M14 0 C 8 -3 2 -3 -2 0 C 2 2 8 2 14 0 Z" fill="{c3}"/></g>')

def rk_meteor():
    defs='<filter id="gl" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="2"/></filter>'
    tr=flame(-16,1.15,'#E8452C','#FF9A2E','#FFE27A')+flame(-46,0.85,'#E8452C','#FF9A2E','#FFE27A',0.8)+flame(-74,0.6,'#E8452C','#FF9A2E','#FFE27A',0.55)
    emb=''.join(f'<circle cx="{-20-i*15}" cy="{((i*37)%13)-6}" r="{1.6-i*0.12:.1f}" fill="#FFB347" opacity="{0.9-i*0.09:.2f}"/>' for i in range(9))
    cr='<path d="M-7 -1 L -3 -3 L -1 1 L 3 -1 L 6 2 M-2 4 L 0 1" stroke="#FF7A1A" stroke-width="1.5" fill="none" stroke-linecap="round" stroke-linejoin="round"/>'
    return svg(tr+emb+'<circle r="13" fill="#FF7A1A" filter="url(#gl)" opacity="0.6"/>'+rock('#3A2A2A','#5A4040','#FF9A5A',extra=cr),vb=rvb(),defs=defs)

def rk_water():
    defs='<radialGradient id="wd" cx="0.35" cy="0.35" r="0.75"><stop offset="0" stop-color="#BFE8FF"/><stop offset="0.6" stop-color="#3FA9F5"/><stop offset="1" stop-color="#1C6FD1"/></radialGradient>'
    rib=''
    for i,(w,op) in enumerate(((9,0.55),(6,0.6),(3,0.7))):
        rib+=f'<path d="M-6 0 C -30 {-8+i*2} -55 {8-i*2} -80 0 S -120 -6 -140 0" fill="none" stroke="{("#5CC2FF","#9BDCFF","#E6F7FF")[i]}" stroke-width="{w}" stroke-linecap="round" opacity="{op}"/>'
    drops=''.join(f'<path d="M{-30-i*22} {(-1)**i*9} q 2 -4 0 -6 q -2 2 0 6 z" fill="#5CC2FF" opacity="0.8"/><circle cx="{-40-i*22}" cy="{(-1)**(i+1)*10}" r="2" fill="none" stroke="#9BDCFF" stroke-width="0.9"/>' for i in range(5))
    drop='<g transform="rotate(-90)"><path d="M0 -12 C 6 -4 9 2 9 5 A 9 9 0 0 1 -9 5 C -9 2 -6 -4 0 -12 Z" fill="url(#wd)"/><ellipse cx="-3" cy="2" rx="2" ry="3" fill="#fff" opacity="0.8"/></g>'
    return svg(rib+drops+drop,vb=rvb(),defs=defs)

def rk_lightning():
    defs='<filter id="gl2" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="1.6"/></filter>'
    def bolt(y0,sc,op):
        pts=[(-10,y0)]; x=-10; rnd=random.Random(int(y0*10+sc*7))
        while x>-140: x-=rnd.uniform(10,18); pts.append((x, y0+rnd.uniform(-7,7)*sc))
        d='M'+' L '.join(f'{a:.0f} {b:.1f}' for a,b in pts)
        return (f'<path d="{d}" fill="none" stroke="#22E1FF" stroke-width="{4*sc}" filter="url(#gl2)" opacity="{op}"/>'
                f'<path d="{d}" fill="none" stroke="#FFFFFF" stroke-width="{1.4*sc}" opacity="{op}"/>')
    sparks=''.join(f'<path d="M{-25-i*20} {(-1)**i*12} l 3 -3 l -1 4 l 3 -2" fill="none" stroke="#7FF3FF" stroke-width="1"/>' for i in range(5))
    cr='<path d="M-7 0 L -3 -3 L -1 1 L 3 -2 L 6 1 M-1 1 L 0 5" stroke="#7FF3FF" stroke-width="1.5" fill="none" stroke-linejoin="round"/>'
    return svg(bolt(0,1,1)+bolt(-4,0.6,0.7)+sparks+'<circle r="12" fill="#22E1FF" filter="url(#gl2)" opacity="0.5"/>'+rock('#2B3245','#46506A','#9EF3FF',extra=cr),vb=rvb(),defs=defs)

def leaf(x,y,a,s,c1,c2,op=1):
    return (f'<g transform="translate({x} {y}) rotate({a}) scale({s})" opacity="{op}"><path d="M-7 0 C -3 -5 3 -5 7 0 C 3 5 -3 5 -7 0 Z" fill="{c1}"/>'
            f'<path d="M-6 0 L 6 0" stroke="{c2}" stroke-width="0.8"/><path d="M-2 0 l 2 -2 M1 0 l 2 -2 M-2 0 l 2 2 M1 0 l 2 2" stroke="{c2}" stroke-width="0.5"/></g>')

def rk_mint():
    lv=''.join(leaf(-22-i*16, math.sin(i*1.3)*9, i*47, 1.25-i*0.1, ('#3DBE6C','#2E9E57','#7ED68F')[i%3], '#1F6E3A', 1-i*0.09) for i in range(8))
    sw='<path d="M-8 2 C -40 14 -70 -12 -110 4" fill="none" stroke="#A8E6B5" stroke-width="2" opacity="0.5" stroke-dasharray="4 5"/>'
    return svg(sw+lv+rock('#4F7A3E','#79A85E','#DDF5C8'),vb=rvb())

def petal(x,y,a,s,op):
    return (f'<g transform="translate({x} {y}) rotate({a}) scale({s})" opacity="{op}"><path d="M0 -6 C 6 -6 7 2 0 6 C -7 2 -6 -6 0 -6 Z" fill="#F06A8F"/>'
            f'<path d="M0 -4 C 3.6 -4 4.2 1 0 3.8 C -2 2 -2.4 -2 0 -4 Z" fill="#FFB3C8"/></g>')

def rk_rose():
    pt=''.join(petal(-20-i*15, math.sin(i*1.7)*10, i*61, 1.15-i*0.08, 1-i*0.1) for i in range(8))
    return svg(pt+rock('#E58AA5','#F7C1D1','#FFFFFF'),vb=rvb())

def star4(x,y,s,c,op=1):
    return f'<path transform="translate({x} {y}) scale({s})" d="M0 -6 Q 1 -1 6 0 Q 1 1 0 6 Q -1 1 -6 0 Q -1 -1 0 -6 Z" fill="{c}" opacity="{op}"/>'

def rk_suhail():
    defs='<linearGradient id="nt" x1="1" y1="0" x2="0" y2="0"><stop offset="0" stop-color="#5B7BFF" stop-opacity="0.6"/><stop offset="1" stop-color="#5B7BFF" stop-opacity="0"/></linearGradient>'
    st='<path d="M-4 -5 L -140 -2 L -140 2 L -4 5 Z" fill="url(#nt)"/>'+''.join(star4(-18-i*15, ((i*29)%17)-8, 1-i*0.08, ('#FFD447','#FFFFFF')[i%2], 1-i*0.1) for i in range(9))
    specks=''.join(f'<circle cx="{x}" cy="{y}" r="0.9" fill="#FFFFFF"/>' for x,y in ((-3,-2),(2,1),(-1,3),(3,-3)))
    return svg(st+rock('#1F2A5C','#33458A','#AFC2FF',extra=specks),vb=rvb(),defs=defs)

def rk_pearl():
    defs='<radialGradient id="pg2" cx="0.38" cy="0.35" r="0.75"><stop offset="0" stop-color="#FFFFFF"/><stop offset="0.6" stop-color="#EEE6F6"/><stop offset="1" stop-color="#C2B3D8"/></radialGradient>'
    bub=''.join(f'<circle cx="{-18-i*15}" cy="{math.sin(i*1.9)*9:.1f}" r="{4.4-i*0.35:.1f}" fill="#E4F6FF" fill-opacity="0.25" stroke="#7CC6EA" stroke-width="1.2" opacity="{1-i*0.09:.2f}"/><circle cx="{-19.5-i*15}" cy="{math.sin(i*1.9)*9-1.6:.1f}" r="1" fill="#fff"/>' for i in range(9))
    return svg(bub+'<circle r="9.5" fill="url(#pg2)"/><circle cx="-3.4" cy="-3.6" r="2.6" fill="#fff"/><path d="M-6 4 Q 0 8 6 4" stroke="#F3C6E0" stroke-width="1.2" fill="none" opacity="0.8"/>',vb=rvb(),defs=defs)

def rk_sand():
    rnd=random.Random(4)
    puffs=''.join(f'<circle cx="{-16-i*15+rnd.uniform(-4,4):.1f}" cy="{rnd.uniform(-7,7):.1f}" r="{6.5-i*0.6:.1f}" fill="#E8C68A" opacity="{0.75-i*0.08:.2f}"/>' for i in range(8))
    arcs=''.join(f'<path d="M{-12-i*22} {(-1)**i*3} q -10 {(-1)**i*-9} -22 {(-1)**i*-2}" fill="none" stroke="#C9944A" stroke-width="1.4" stroke-linecap="round" opacity="{0.9-i*0.15:.2f}"/>' for i in range(5))
    grains=''.join(f'<circle cx="{-15-rnd.random()*120:.0f}" cy="{rnd.uniform(-11,11):.1f}" r="{rnd.uniform(0.6,1.5):.1f}" fill="#A8742F" opacity="0.8"/>' for i in range(28))
    bandsx='<path d="M-7 -2 Q 0 0 7 -3 M-6 3 Q 0 5 6 2" stroke="#B87E3A" stroke-width="1.2" fill="none"/>'
    return svg(puffs+arcs+grains+rock('#C98F45','#E6B36A','#FFF0C8',extra=bandsx),vb=rvb())

def rk_oud():
    defs='<filter id="sm" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="1.4"/></filter>'
    wisps=''
    for i in range(5):
        x=-14-i*24; a=9-i
        wisps+=f'<path d="M{x} 0 c -6 {-a} -14 {-a} -18 -2 s 2 {a} -8 {a}" fill="none" stroke="{("#9C8AB4","#B9AECB","#7E6E96")[i%3]}" stroke-width="{4.2-i*0.5:.1f}" stroke-linecap="round" filter="url(#sm)" opacity="{0.85-i*0.14:.2f}"/>'
    grain='<path d="M-6 -3 Q 0 -1 6 -4 M-7 1 Q 0 3 7 0 M-5 4 Q 0 6 5 4" stroke="#24150D" stroke-width="0.9" fill="none"/><circle cx="7" cy="-1" r="1.6" fill="#FF8A3D"/>'
    return svg(wisps+rock('#3B2418','#5C3A26','#C9A07A',extra=grain),vb=rvb(),defs=defs)

def rk_rainbow():
    cols=['#E8384F','#FF8A3D','#FFD447','#3DBE6C','#3FA9F5','#5B5BD6','#B04CD8']
    rib=''.join(f'<path d="M-6 {(i-3)*2.2:.1f} C -40 {(i-3)*2.2-8:.1f} -80 {(i-3)*2.2+8:.1f} -135 {(i-3)*1.2:.1f}" fill="none" stroke="{c}" stroke-width="2.4" stroke-linecap="round" opacity="0.92"/>' for i,c in enumerate(cols))
    spr=''.join(f'<rect x="{x}" y="{y}" width="3" height="1.2" rx="0.6" fill="{c}" transform="rotate({r} {x} {y})"/>' for x,y,r,c in ((-4,-4,30,'#E8384F'),(2,-5,-20,'#3FA9F5'),(-1,2,60,'#FFD447'),(4,1,10,'#3DBE6C'),(-5,1,-40,'#B04CD8')))
    return svg(rib+rock('#F4F0F7','#FFFFFF','#FFFFFF',extra=spr),vb=rvb())

def flake(x,y,s,op):
    arms=''.join(f'<path d="M0 0 L 0 -6 M0 -3.6 l -1.8 -1.6 M0 -3.6 l 1.8 -1.6" transform="rotate({a})" stroke="#7CC6EA" stroke-width="1.3" stroke-linecap="round"/>' for a in range(0,360,60))
    return f'<g transform="translate({x} {y}) scale({s})" opacity="{op}">{arms}</g>'

def rk_ice():
    defs='<linearGradient id="ic" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#FFFFFF"/><stop offset="0.5" stop-color="#BDEBFF"/><stop offset="1" stop-color="#6CC7F0"/></linearGradient>'
    fl=''.join(flake(-20-i*15, math.sin(i*2.1)*9, 1.1-i*0.07, 1-i*0.09) for i in range(9))
    cry='<path d="M0 -11 L 9 -3 L 6 9 L -6 9 L -9 -3 Z" fill="#4FA8D8"/><path d="M0 -11 L 9 -3 L 6 9 L -6 9 L -9 -3 Z" transform="scale(0.85)" fill="url(#ic)"/><path d="M0 -9 L 0 7 M-7 -2 L 7 -2" stroke="#FFFFFF" stroke-width="0.8" opacity="0.8"/>'
    return svg('<path d="M-5 -4 L -120 0 L -5 4 Z" fill="#DDF4FF" opacity="0.35"/>'+fl+cry,vb=rvb(),defs=defs)

ROCKS=[('rk_plain','حصاة',0,rk_plain),('rk_sand','عجاج',200,rk_sand),('rk_mint','نعناع',250,rk_mint),('rk_rose','ورد الطائف',300,rk_rose),
       ('rk_pearl','لؤلؤة',300,rk_pearl),('rk_water','موجة',350,rk_water),('rk_ice','ثلج',350,rk_ice),('rk_oud','بخور',400,rk_oud),
       ('rk_suhail','سهيل',450,rk_suhail),('rk_rainbow','قوس قزح',500,rk_rainbow),('rk_lightning','برق',600,rk_lightning),('rk_meteor','شهاب',700,rk_meteor)]

# ---------------------------------------------------------------- quiver and hip pouch
def quiver():
    sadu='<rect x="-9" y="-30" width="18" height="7" fill="#B3262E"/><path d="M-9 -26.5 l 3 -3 l 3 3 l 3 -3 l 3 3 l 3 -3 l 3 3" fill="none" stroke="#F4ECDC" stroke-width="1.2"/>'
    fl=''.join(f'<g transform="translate({x} -38) rotate({r})"><path d="M0 8 L 0 -6" stroke="#8A6A3A" stroke-width="1.6"/><path d="M0 -6 L -3 -11 L -3 -4 Z M0 -6 L 3 -11 L 3 -4 Z" fill="{c}"/></g>' for x,r,c in ((-5,-12,'#E8384F'),(0,0,'#FFFFFF'),(5,10,'#FFD447'),(2,5,'#E8384F')))
    body=('<g transform="rotate(14)">'+fl+'<path d="M-10 -32 L 10 -32 L 8 34 Q 0 38 -8 34 Z" fill="#7A4A28"/><path d="M-8 -30 L 8 -30 L 6.4 32 Q 0 35 -6.4 32 Z" fill="#A86B3C"/>'
          +sadu+'<path d="M-4 -20 L -3 30" stroke="#C98A55" stroke-width="2" opacity="0.6"/><path d="M12 -26 C 30 -10 30 20 12 30" fill="none" stroke="#5E3A22" stroke-width="3"/></g>')
    return svg(body,vb=(-34,-60,68,110))

def hip_pouch():
    body=('<path d="M-4 -26 C -10 -16 -6 -8 0 -6 C 6 -8 10 -16 4 -26" fill="none" stroke="#5E3A22" stroke-width="2"/>'
          '<path d="M-16 -6 C -18 12 -10 22 0 22 C 10 22 18 12 16 -6 Z" fill="#7A4A28"/><path d="M-14 -5 C -15 10 -8 19 0 19 C 8 19 15 10 14 -5 Z" fill="#A86B3C"/>'
          '<path d="M-17 -8 L 17 -8 L 15 -2 L -15 -2 Z" fill="#5E3A22"/><circle cx="-9" cy="-10" r="4" fill="#B09E84"/><circle cx="-10" cy="-11" r="2.6" fill="#DCD0BC"/><circle cx="1" cy="-11" r="3.6" fill="#B09E84"/>'
          '<rect x="-7" y="4" width="14" height="8" rx="1.5" fill="#B3262E"/><path d="M-7 8 l 3.5 -3 l 3.5 3 l 3.5 -3 l 3.5 3" fill="none" stroke="#F4ECDC" stroke-width="1"/>'
          '<path d="M-2 -8 l -3 7 M2 -8 l 3 7" stroke="#F4ECDC" stroke-width="1.2"/>')
    return svg(body,vb=(-30,-34,60,62))

EXTRA=[('quiver','الجعبة (للسهام)',None,quiver),('hip_pouch','المخباة (للحصى)',None,hip_pouch)]

if __name__=='__main__':
    for lst in (BOWS,ROCKS,EXTRA):
        for n,_,_,f in lst: render(n,f())
    print('ok2')

# ---------------------------------------------------------------- a مخباة for every نبّاطة, a جعبة for every قوس
PVB=(-30,-34,60,62)
BODY='M-16 -6 C -18 12 -10 22 0 22 C 10 22 18 12 16 -6 Z'
INNER='M-14 -5 C -15 10 -8 19 0 19 C 8 19 15 10 14 -5 Z'
def pouch_base(dark, light, rim, string, deco='', peek=True, body=BODY, inner=INNER, defs=''):
    s=(f'<path d="M-4 -26 C -10 -16 -6 -8 0 -6 C 6 -8 10 -16 4 -26" fill="none" stroke="{string}" stroke-width="2.2"/>'
       f'<path d="{body}" fill="{dark}"/><path d="{inner}" fill="{light}"/>')
    if peek: s+='<circle cx="-8" cy="-10" r="4" fill="#B09E84"/><circle cx="-9" cy="-11" r="2.6" fill="#DCD0BC"/><circle cx="2" cy="-11" r="3.6" fill="#B09E84"/><circle cx="1.2" cy="-11.8" r="2.2" fill="#DCD0BC"/>'
    s+=f'<path d="M-17 -8 L 17 -8 L 15 -2 L -15 -2 Z" fill="{rim}"/><path d="M-2 -8 l -3 7 M2 -8 l 3 7" stroke="{string}" stroke-width="1.3"/>'+deco
    return svg(s,vb=PVB,defs=defs)

def po_default(): return pouch_base('#7A4A28','#A86B3C','#5E3A22','#EE5A4A','<rect x="-12" y="5" width="24" height="4" rx="2" fill="#2EC4A0"/><path d="M-10 12 L 10 12" stroke="#7A4A28" stroke-width="1" stroke-dasharray="2 2"/>')
def po_shemagh():
    defs='<pattern id="chk2" width="4" height="4" patternUnits="userSpaceOnUse"><rect width="4" height="4" fill="#FFFFFF"/><rect width="2" height="2" fill="#E8384F"/><rect x="2" y="2" width="2" height="2" fill="#E8384F"/></pattern>'
    deco='<ellipse cx="0" cy="-5" rx="17" ry="3" fill="none" stroke="#1E1A22" stroke-width="2.4"/>'+''.join(f'<path d="M{x} 21 l 0 5" stroke="#FFFFFF" stroke-width="1.2" stroke-linecap="round"/>' for x in range(-8,10,3))
    return pouch_base('#B02A3C','url(#chk2)','#B02A3C','#1E1A22',deco,defs=defs)
def po_palm():
    defs='<pattern id="kh2" width="6" height="6" patternUnits="userSpaceOnUse"><rect width="6" height="6" fill="#D9B25F"/><path d="M0 6 L6 0 M-1 1 L1 -1 M5 7 L7 5" stroke="#B98E3E" stroke-width="2.2"/><path d="M0 0 L6 6" stroke="#EED08A" stroke-width="1.2"/></pattern>'
    deco=('<g transform="translate(9 8)">'+''.join(f'<g transform="translate({x} {y}) rotate({r})"><ellipse rx="2.4" ry="3.4" fill="#6B2E12"/><ellipse cx="-0.7" cy="-1.2" rx="0.7" ry="1.2" fill="#B0603A"/></g>' for x,y,r in ((0,0,-10),(4,1.5,12),(2,4.5,0)))+'</g>'
          +'<path d="M-15 -5 C -10 -3 10 -3 15 -5" stroke="#3E7D3A" stroke-width="2"/>')
    return pouch_base('#9A6B2B','url(#kh2)','#3E7D3A','#3E7D3A',deco,defs=defs)
def po_melon():
    body='M-17 -6 C -19 14 -9 23 0 23 C 9 23 19 14 17 -6 Z'
    deco=('<path d="M-14 -4 C -15 10 -7 18 0 18 C 7 18 15 10 14 -4 Z" fill="#F0485E"/><path d="M-14 -4 C -15 10 -7 18 0 18 C 7 18 15 10 14 -4" fill="none" stroke="#C8F0A0" stroke-width="2"/>'
          +''.join(f'<ellipse cx="{x}" cy="{y}" rx="0.9" ry="1.5" fill="#1E1A22" transform="rotate({r} {x} {y})"/>' for x,y,r in ((-6,3,-20),(0,6,0),(6,3,20),(-3,11,-10),(3,11,10))))
    return pouch_base('#2E7D32','#6DBF5A','#1F5E25','#FF6F91',deco,body=body)
def po_sadu():
    defs=('<pattern id="sadu2" width="8" height="26" patternUnits="userSpaceOnUse" x="-4" y="-6"><rect width="8" height="26" fill="#B3262E"/><rect y="0" width="8" height="3" fill="#1E1A22"/>'
          '<path d="M0 12 L4 6 L8 12 L4 18 Z" fill="#F4ECDC"/><path d="M2.2 12 L4 9 L5.8 12 L4 15 Z" fill="#1E1A22"/><rect y="21" width="8" height="3" fill="#1E1A22"/></pattern>')
    tass=''.join(f'<path d="M{x} 20 l -1.4 7 M{x} 20 l 0 8 M{x} 20 l 1.4 7" stroke="#1E1A22" stroke-width="1.3"/>' for x in (-8,8))
    return pouch_base('#3F1E12','url(#sadu2)','#1E1A22','#B3262E',tass,defs=defs)
def po_najdi():
    cols=['#D9483B','#2F6DB5','#F2B530','#2E9E63']
    deco=''.join(f'<path d="M{-12+i*6} 8 L {-9+i*6} 3 L {-6+i*6} 8 Z" fill="{cols[i%4]}"/>' for i in range(5))+''.join(f'<rect x="{-9+i*6}" y="11" width="4" height="3" fill="{cols[(i+2)%4]}"/>' for i in range(4))
    return pouch_base('#B7AFA2','#F4EFE6','#2F6DB5','#2F6DB5',deco)
def po_rose():
    deco='<g transform="translate(0 7)">'+''.join(f'<g transform="rotate({a})"><ellipse cx="0" cy="-4" rx="2.6" ry="4.4" fill="#A8644A"/><ellipse cx="-0.4" cy="-4.2" rx="1.9" ry="3.6" fill="{c}"/></g>' for a,c in ((-60,'#E9B79A'),(-20,'#F4D2BE'),(20,'#E9B79A'),(60,'#F4D2BE'),(180,'#C98A6B')))+'</g>'
    return pouch_base('#A8644A','#E2AE94','#C98A6B','#D8B27A',deco)
def po_pearl():
    defs='<radialGradient id="pg3" cx="0.4" cy="0.35" r="0.7"><stop offset="0" stop-color="#FFFFFF"/><stop offset="0.6" stop-color="#EDE6F2"/><stop offset="1" stop-color="#C9BBD6"/></radialGradient><linearGradient id="nac2" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#FFFFFF"/><stop offset="0.5" stop-color="#F7D9EC"/><stop offset="1" stop-color="#BDEBF2"/></linearGradient>'
    deco=('<circle cx="0" cy="-5" r="3.4" fill="url(#pg3)"/><circle cx="-1" cy="-6" r="1" fill="#fff"/>'
          +''.join(f'<path d="M{x} {y-2.4} L {x+1.8} {y} L {x} {y+2.4} L {x-1.8} {y} Z" fill="url(#nac2)"/>' for x,y in ((-8,6),(0,10),(8,6),(-4,14),(4,14))))
    return pouch_base('#3E2614','#6B4423','#5C3A1E','#C9A66B',deco,defs=defs)
def po_falcon():
    flap='<path d="M-17 -8 C -12 4 12 4 17 -8 Z" fill="#5E3A22"/><path d="M-15 -7 C -10 2 10 2 15 -7 Z" fill="#7B4A2A"/>'
    feathers=''.join(f'<g transform="translate({x} 12) rotate({r})"><path d="M0 -7 C 3 -3 3 3 0 8 C -3 3 -3 -3 0 -7 Z" fill="{c}"/><path d="M0 -6 L 0 7" stroke="#5E3620" stroke-width="0.6"/></g>' for x,r,c in ((-6,-18,'#C08A55'),(0,0,'#F1D9B0'),(6,18,'#C08A55')))
    bell='<circle cx="11" cy="16" r="2.6" fill="#E6B422"/><circle cx="10.3" cy="15.3" r="0.9" fill="#FFF3B0"/>'
    return pouch_base('#5E3620','#8A5A36','#5E3A22','#A86B3C',flap+feathers+bell,peek=False)
def po_neon():
    defs='<filter id="gl3" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="1.4"/></filter>'
    deco=(f'<path d="{INNER}" fill="none" stroke="#22E1FF" stroke-width="2.4" filter="url(#gl3)"/><path d="{INNER}" fill="none" stroke="#7FF3FF" stroke-width="0.9"/>'
          '<path d="M-17 -8 L 17 -8" stroke="#FF3FD1" stroke-width="2.4" filter="url(#gl3)"/><circle cx="0" cy="7" r="3" fill="#FF8FE6" filter="url(#gl3)"/><circle cx="0" cy="7" r="1.6" fill="#fff"/>')
    return pouch_base('#14142C','#24244C','#3C3C78','#FF8FE6',deco,defs=defs)
def po_gold():
    deco=('<path d="M-15 -2 C -14 12 -8 19 0 19 C 8 19 14 12 15 -2" fill="none" stroke="#E6B422" stroke-width="1.6"/>'
          '<g transform="translate(0 7)"><path d="M0 -5 L 4.4 -1.2 L 2.8 4.2 L -2.8 4.2 L -4.4 -1.2 Z" fill="#9E0F22"/><path d="M0 -5 L 2 -0.8 L 0 3.6 L -2 -0.8 Z" fill="#E8384F"/><circle cx="-1.4" cy="-2" r="0.8" fill="#fff"/></g>'
          '<path d="M-6 15 q 6 3 12 0" stroke="#E6B422" stroke-width="1" fill="none"/>')
    return pouch_base('#4A0812','#7A0E1C','#D4A21C','#E6B422',deco)

POUCHES={'sl_default':po_default,'sl_shemagh':po_shemagh,'sl_palm':po_palm,'sl_melon':po_melon,'sl_sadu':po_sadu,'sl_najdi':po_najdi,
         'sl_rose':po_rose,'sl_pearl':po_pearl,'sl_falcon':po_falcon,'sl_neon':po_neon,'sl_gold':po_gold}

QVB=(-34,-60,68,110)
def quiver_base(dark, light, band, strap, fl, deco='', defs=''):
    arrows=''.join(f'<g transform="translate({x} -38) rotate({r})"><path d="M0 8 L 0 -6" stroke="#8A6A3A" stroke-width="1.6"/><path d="M0 -6 L -3 -11 L -3 -4 Z M0 -6 L 3 -11 L 3 -4 Z" fill="{c}"/></g>'
                   for (x,r),c in zip(((-5,-12),(0,0),(5,10),(2,5)),fl))
    s=('<g transform="rotate(14)">'+arrows+f'<path d="M-10 -32 L 10 -32 L 8 34 Q 0 38 -8 34 Z" fill="{dark}"/><path d="M-8 -30 L 8 -30 L 6.4 32 Q 0 35 -6.4 32 Z" fill="{light}"/>'
       +band+deco+f'<path d="M12 -26 C 30 -10 30 20 12 30" fill="none" stroke="{strap}" stroke-width="3"/></g>')
    return svg(s,vb=QVB,defs=defs)

def qv_bedouin():
    band='<rect x="-9" y="-30" width="18" height="7" fill="#B3262E"/><path d="M-9 -26.5 l 3 -3 l 3 3 l 3 -3 l 3 3 l 3 -3 l 3 3" fill="none" stroke="#F4ECDC" stroke-width="1.2"/>'
    tass='<path d="M-8 6 l -3 12 M-8 6 l -1 13 M-8 6 l 1 12" stroke="#B3262E" stroke-width="1.5"/><circle cx="-8" cy="6" r="2" fill="#1E1A22"/>'
    return quiver_base('#7A4A28','#A86B3C',band,'#5E3A22',('#E8384F','#FFFFFF','#E8384F','#1E1A22'),tass)
def qv_crescent():
    band='<rect x="-9" y="-30" width="18" height="5" fill="#E6B422"/>'
    deco=('<path d="M2 -12 C -6 -10 -6 2 2 4 C -2 0 -2 -8 2 -12 Z" fill="#FFD447"/>'
          +''.join(f'<path transform="translate({x} {y}) scale(0.5)" d="M0 -6 Q 1 -1 6 0 Q 1 1 0 6 Q -1 1 -6 0 Q -1 -1 0 -6 Z" fill="#FFFFFF"/>' for x,y in ((4,10),(-3,18),(3,24),(-2,-18))))
    return quiver_base('#1C2550','#2E3B7A',band,'#B9C3D4',('#FFD447','#FFFFFF','#B9C3D4','#FFD447'),deco)
def qv_falcon():
    feath=''.join(f'<g transform="translate({x} {y})"><path d="M0 -6 C 4 -2 4 4 0 7 C -4 4 -4 -2 0 -6 Z" fill="{c}"/><path d="M0 -5 L 0 6" stroke="#5E3620" stroke-width="0.6"/></g>'
                  for x,y,c in ((-4,-14,'#C08A55'),(3,-8,'#F1D9B0'),(-3,0,'#C08A55'),(3,8,'#F1D9B0'),(-3,16,'#C08A55'),(2,24,'#F1D9B0')))
    head='<g transform="translate(0 -26)"><circle r="5" fill="#5E3620"/><circle r="4.2" fill="#8A5A36"/><circle cx="-1.6" cy="-1" r="1.2" fill="#1E1A22"/><path d="M-4 1 L -7 2.4 L -4 3 Z" fill="#F2B530"/></g>'
    return quiver_base('#5E3620','#7B4A2A','',"#E6B422",('#C08A55','#F1D9B0','#C08A55','#5E3620'),feath+head)
def qv_warrior():
    band='<rect x="-9.6" y="-31" width="19.2" height="4" fill="#E6B422"/><rect x="-8.4" y="26" width="16" height="3" fill="#E6B422"/>'
    deco=('<path d="M-8 -20 L 8 -16 M-8 -12 L 8 -8" stroke="#B3262E" stroke-width="2.2"/><path d="M-7 4 L 0 -2 L 7 4 L 0 10 Z" fill="#C9D2DC"/><path d="M-3.4 4 L 0 1 L 3.4 4 L 0 7 Z" fill="#E8384F"/>'
          '<path d="M-10 -32 L -8 34" stroke="#E6B422" stroke-width="0.9"/><path d="M10 -32 L 8 34" stroke="#E6B422" stroke-width="0.9"/>')
    return quiver_base('#121218','#2A2A34',band,'#8E1B24',('#1E1A22','#E6B422','#1E1A22','#B3262E'),deco)

QUIVERS={'bow_bedouin':qv_bedouin,'bow_crescent':qv_crescent,'bow_falcon':qv_falcon,'bow_warrior':qv_warrior}

if __name__=='__main__':
    for k,f in POUCHES.items(): render('pouch_'+k[3:],f())
    for k,f in QUIVERS.items(): render('quiver_'+k[4:],f())
    print('ok3')
