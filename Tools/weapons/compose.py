import sys
from PIL import Image, ImageDraw, ImageFont
W='/tmp/claude-0/-home-claude/6e8e3615-99ff-5da5-8755-bcf05d1bd992/scratchpad/'
sys.path.insert(0,W+'wpn'); import designs
F=W+'fonts/BalooBhaijaan2-Bold.ttf'; FS=W+'fonts/BalooBhaijaan2-SemiBold.ttf'
def font(sz,bold=True): return ImageFont.truetype(F if bold else FS, sz, layout_engine=ImageFont.Layout.RAQM)
BG=(246,241,232,255); INK=(46,34,30,255); SOFT=(120,104,92,255); CARD=(255,252,246,255); LINE=(226,214,196,255)
SHEET_W=2000
im=Image.new('RGBA',(SHEET_W,4300),BG); d=ImageDraw.Draw(im)

def text(x,y,s,sz,col=INK,anchor='ma',bold=True):
    d.text((x,y),s,font=font(sz,bold),fill=col,anchor=anchor,direction='rtl' if any('؀'<=c<='ۿ' for c in s) else None)

def date_icon(x,y,s=1.0):
    d.ellipse((x-9*s,y-12*s,x+9*s,y+12*s),fill=(122,58,26,255)); d.ellipse((x-5*s,y-8*s,x-1*s,y-1*s),fill=(196,120,72,255))

def price(x,y,p):
    if p is None: return
    if p==0: text(x,y,'مجاني',30,(46,140,90,255)); return
    s=f'{p:,}'; w=d.textlength(s,font=font(30))
    text(x-14,y,s,30,(150,90,30,255)); date_icon(x+w/2+4,y+20,0.9)

def fit(path,bw,bh):
    a=Image.open(path).convert('RGBA'); a.thumbnail((bw,bh),Image.LANCZOS); return a

def card(x,y,w,h):
    d.rounded_rectangle((x,y,x+w,y+h),radius=28,fill=CARD,outline=LINE,width=3)

def section(y,title,sub):
    text(SHEET_W-60,y,title,58,INK,'ra'); text(SHEET_W-60,y+78,sub,28,SOFT,'ra',bold=False)
    return y+140

y=50
text(SHEET_W/2,y,'النبّاطة والسهام والحصى',76,INK); y+=100
text(SHEET_W/2,y,'مسودة للاختيار: قل لي وش تخلي ووش تغيّر · الأسعار بالتمر وتقبل التعديل',30,SOFT,bold=False); y+=90

# --- slingshots: 6 a row, right to left
y=section(y,'النبّاطات ومخابيها','من المستوى ١ · لكل نبّاطة مخباة على خصره بنفس التصميم، الحصى ينطلق من النبّاطة ويرجع لها')
cw,ch=300,470; gap=18; x0=SHEET_W-60
for i,(n,name,p,_) in enumerate(designs.SLINGS):
    r,c=divmod(i,6); x=x0-(c+1)*cw-c*gap; yy=y+r*(ch+gap)
    card(x,yy,cw,ch); a=fit(W+'wpn/svg/'+n+'.png',210,330); im.alpha_composite(a,(int(x+28),int(yy+22)))
    po=fit(W+'wpn/svg/pouch_'+n[3:]+'.png',120,124); im.alpha_composite(po,(int(x+cw-po.width-14),int(yy+215)))
    text(x+cw/2,yy+372,name,36); price(x+cw/2,yy+418,p)
y+=2*(ch+gap)+40

# --- bows and the quiver
y=section(y,'الأقواس وجعابها','أغلى شي في المحل · لكل قوس سحب وإطلاق خاص فيه وجعبة على ظهره بنفس التصميم، والسهام ترجع لها لحالها')
cw,ch=440,560
items=list(designs.BOWS)
for i,(n,name,p,_) in enumerate(items):
    x=x0-(i+1)*cw-i*gap; card(x,y,cw,ch); a=fit(W+'wpn/svg/'+n+'.png',230,440); im.alpha_composite(a,(int(x+10),int(y+15+(440-a.height)/2)))
    q=fit(W+'wpn/svg/quiver_'+n[4:]+'.png',190,330); im.alpha_composite(q,(int(x+cw-q.width-6),int(y+110)))
    text(x+cw/2,y+462,name,36); price(x+cw/2,y+508,p)
    if n=='bow_warrior': text(x+cw/2,y+12,'الأغلى',26,(176,40,52,255))
y+=ch+60

# --- rocks with trails: 3 a row
y=section(y,'الحصى وأثره','كل حصاة لها أثر وراها · مع القوس يصير لون السهم من نفس الحصاة ويمشي وراه نفس الأثر')
cw,ch=600,250
for i,(n,name,p,_) in enumerate(designs.ROCKS):
    r,c=divmod(i,3); x=x0-(c+1)*cw-c*gap-10; yy=y+r*(ch+gap)
    card(x,yy,cw,ch); a=fit(W+'wpn/svg/'+n+'.png',560,175); im.alpha_composite(a,(int(x+(cw-a.width)/2),int(yy+10)))
    text(x+cw-30,yy+186,name,36,INK,'ra'); 
    if p==0: text(x+90,yy+186,'مجاني',30,(46,140,90,255))
    else:
        s=f'{p:,}'; text(x+80,yy+186,s,30,(150,90,30,255)); date_icon(x+130,yy+206,0.9)
y+=4*(ch+gap)+40

# --- the focused face and the hip pouch
y=section(y,'وجه التركيز','وهو يصوّب يضيّق عيونه ويطلّع طرف لسانه، ولما يشدّ للآخر يغمّض عين وحدة')
head=Image.open(W+'parts/head_base.png').convert('RGBA'); hair=Image.open(W+'parts/hair_kadash.png').convert('RGBA')
labels=['عادي','يصوّب','يشدّ للآخر']
cw,ch=380,470
for i,f in enumerate([W+'ic/face_default.png',W+'wpn/faces/face_focus.png',W+'wpn/faces/face_focus2.png']):
    c=Image.new('RGBA',head.size,(0,0,0,0))
    for part in (head,hair,Image.open(f).convert('RGBA')): c.alpha_composite(part)
    c=c.crop((120,120,660,720)); c.thumbnail((340,380),Image.LANCZOS)
    x=x0-(i+1)*cw-i*gap; card(x,y,cw,ch); im.alpha_composite(c,(int(x+(cw-c.width)/2),y+18)); text(x+cw/2,y+400,labels[i],36)
y+=ch+60
im=im.crop((0,0,SHEET_W,y))
im.convert('RGB').save(W+'wpn/design_sheet.png',quality=92)
print(im.size)
