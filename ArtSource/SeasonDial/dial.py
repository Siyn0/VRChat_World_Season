"""Build the original dial UV atlas and the Arachne chassis parts list. Units are mm."""
import json, math, random
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import numpy as np
from math import sin, cos, pi, radians
here = Path(__file__).resolve().parent
dest = here.parent.parent/'Assets/Season/Models/SeasonDial'
tmp = here.parent.parent/'Logs/Dial'
tmp.mkdir(exist_ok=True,parents=True)
dest.mkdir(exist_ok=True,parents=True)
rng=random.Random(738)
# Base colour, metal fraction, smoothness. Swatches are addressed by index.
pal={
 'Brass':('cc8739',.79,.71),'Gold':('ffcf71',.72,.79),'Patina':('845331',.69,.57),
 'Night':('112038',.32,.58),'Edge':('273d51',.54,.7),'Ink':('100f1e',.27,.52),
 'Rose':('a43759',.31,.66),'Jade':('09655a',.34,.67),'Amber':('af4520',.36,.67),'Ice':('175491',.33,.67),
 'Petal':('ffacb8',.09,.62),'Leaf':('7ce5ae',.08,.6),'Maple':('ff9331',.16,.64),'Frost':('acf4ff',.16,.72),
 'Ivory':('ffefbe',.18,.61),'Blush':('de5577',.12,.58),'Snow':('fff1dd',.05,.55),'Bark':('573027',.16,.49),
 'Peacock':('14989a',.32,.78),'Wood':('6d3422',.12,.46),'Glass':('95ebf5',0,.96)}
seasons=['Rose','Jade','Amber','Ice']
light=['Petal','Leaf','Maple','Frost']
parts=[]
def add(name,shape,pos,dims,key,stand=False,rx=0,rz=0,hole=0,bevel=0):
    x,y,z=pos
    if not stand:
        a=radians(25)
        y,z=y*cos(a)-z*sin(a),151+y*sin(a)+z*cos(a)
        if not rz:rx+=25
    c,m,r=pal[key]
    part=dict(name=name,shape=shape,position=[round(i*.001,7) for i in (x,z,-y)],
              size=[i*.001 for i in dims],rotation=[rx,0,rz],
              material=dict(name=key,color='#'+c,metallic=m,roughness=r))
    if hole:part['radius']=hole*.001
    if bevel:part['bevel']=bevel*.001
    parts.append(part)
def drum(name,d,h,z,key,b=0,x=0,y=0,st=False):
    add(name,'cylinder',(x,y,z),(d,h,d),key,st,bevel=b)
def hoop(name,r,t,z,h,key):
    add(name,'ring',(0,0,z),(2*r,h,2*r),key,hole=r-t)
for i,x in enumerate([-152,152]):
    for j,y in enumerate([-113,113]):
        drum('BaseFoot%d%d'%(i,j),36,10,5,'Patina',2,x,y,True)
        drum('BaseShoe%d%d'%(i,j),38,3,8,'Gold',.8,x,y,True)
for i,(w,d,z,h,b,k) in enumerate([(400,293,14,11,5,'Wood'),(395,290,21,4,1.7,'Brass'),(382,280,30,16,6,'Wood'),(373,271,39,4,1.6,'Gold'),(369,267,42,4,1.6,'Night')]):
    add('BaseTier%d'%i,'cube',(0,0,z),(w,h,d),k,True,bevel=b)
for i,x in enumerate([-113,113]):
    for j,y in enumerate([-65,84]):
        high=151+y*math.tan(radians(25))-43/cos(radians(25))
        for k,(d,z,h,c) in enumerate([(54,48,9,'Brass'),(46,55,6,'Patina'),(35,(high+55)/2,high-55,'Wood'),(39,61,4,'Gold'),(40,high-6,6,'Brass')]):
            drum('BasePillar%d%d%d'%(i,j,k),d,h,z,c,1.2,x,y,True)
drum('Rear',411,9,-42,'Patina',2)
drum('Body',423,34,-24,'Wood',4)
drum('Case',431,9,-6,'Brass',2)
drum('Plate',422,4,-2,'Night',.7)
for i,(r,t,z,h,k) in enumerate([(211,6,-36,3,'Gold'),(212,6,-31,2,'Brass'),(212,6,-15,2,'Gold'),(213,6,-11,2,'Patina'),
    (215,10,1,6,'Brass'),(214,3,4,3,'Gold'),(210,4,4,2,'Night'),(206,3,3,4,'Gold'),
    (150,4,2,4,'Brass'),(147,1,4,1,'Gold'),(112,3,2,3,'Gold'),(91,3,2,4,'Brass'),
    (49,7,5,10,'Patina'),(48,5,10,4,'Gold'),(43,3,12,5,'Peacock')]):
    hoop('Rim%02d'%i,r,t,z,h,k)
for i in range(4):
    x,y=176*sin(i*pi/2),176*cos(i*pi/2)
    for j,(r,z,h,key) in enumerate([(33,3,5,'Patina'),(31.5,6,4,'Gold'),(29,8,3,'Night'),(27.5,10,3,seasons[i])]):
        drum('Seal%d_%d'%(i,j),r*2,h,z,key,.65,x,y)
# Local X is the winding axis. Its y and z are constant along the shaft.
for j,(x,d,h,c) in enumerate([(217,17,15,'Brass'),(224,24,5,'Night'),(229,32,6,'Gold'),(241,36,19,'Brass'),(252,30,5,'Patina'),(255,23,4,'Gold'),(257,17,3,'Jade')]):
    add('Winder%d'%j,'cylinder',(x,0,-23),(d,h,d),c,rz=90,bevel=1.1)
(tmp/'parts.json').write_text(json.dumps(parts),encoding='utf-8')
if __name__!='__main__': raise RuntimeError('Run directly')
# The top 1820 rows are the face. Below are a walnut band and lettering for the nameplate.
N=2048
def rgb(s):return tuple(bytes.fromhex(s))
Y,X=np.mgrid[:N,:N].astype('f')
x,y=(X-1024)/4,(910-Y)/4
r=np.hypot(x,y)
a=np.arctan2(x,y)
noise=np.random.default_rng(58).normal(0,1,(N,N)).astype('f')
im=np.zeros((N,N,3),'f')
im[:]=rgb('0c1c32')
mask=np.zeros((N,N,4),'uint8')
mask[:]=[65,0,0,131]
for k,c in enumerate(seasons):
    s=(r>147)&(np.floor((a+pi/4)/(pi/2))%4==k)
    factor=.8+.22*np.cos((r-176)*.1)+.035*np.sin(r*4+a*36)+.05*np.sin(70*a+2*np.sin(r*.44))
    im[s]=factor[s,None]*rgb(pal[c][0])
    mask[s]=[85,0,0,155]
im[(r<146)&(r>111)]=rgb('122d43')
im[(r<110)&(r>90)]=rgb('244755')
grain=Y+.012*X+3*np.sin(X/91)+1.7*np.sin(X/42+Y/31)+np.sin(X/230)*6
g=.85+.15*np.sin(grain*.28)+.08*np.sin(grain*1.75)+.09*np.sin(grain*3.52)+.19*np.sin(grain*.081+X/320)
im[1824:]=g[1824:,:,None]*rgb('753622')
mask[1824:]=[18,0,0,109]
im=np.clip(im+noise[:,:,None]*2,0,255).astype('uint8')
base=Image.fromarray(im)
metal=Image.fromarray(mask)
D=ImageDraw.Draw(base)
M=ImageDraw.Draw(metal)
def xy(x,y):return (round(1024+4*x),round(910-4*y))
def polar(t,r):return xy(r*sin(radians(t)),r*cos(radians(t)))
def shade(c):return rgb(pal[c][0]),(int(255*pal[c][1]),0,0,int(255*pal[c][2]))
def line(ps,c='Gold',w=2):
    for d,k in zip([D,M],shade(c)):d.line(ps,k,w,joint='curve')
def circle(t,r,rad,c):
    x,y=polar(t,r)
    for d,k in zip([D,M],shade(c)):d.ellipse((x-rad*4,y-rad*4,x+rad*4,y+rad*4),k)
def ring(r,c='Gold',w=2):
    for d,k in zip([D,M],shade(c)):d.ellipse([xy(-r,r),xy(r,-r)],outline=k,width=w)
def polygon(p,c):
    for d,k in zip([D,M],shade(c)):d.polygon(p,k)
def text(s,x,y,angle,sz,c):
    font=ImageFont.truetype('C:/Windows/Fonts/simkai.ttf',sz)
    glyph=Image.new('L',(sz*5,sz*2))
    ImageDraw.Draw(glyph).text((sz*2.5,sz),s,font=font,anchor='mm',fill=255)
    glyph=glyph.rotate(angle,Image.Resampling.BICUBIC,expand=True)
    for target,k in zip([base,metal],shade(c)):
        target.paste(k,(int(x-glyph.width/2),int(y-glyph.height/2)),glyph)
# Constellations, fine radial divisions and engine-turned borders.
for i in range(280):circle(rng.uniform(0,360),rng.uniform(45,87),rng.choice([.2,.3,.38,.55]),'Ivory')
for i in range(12):
    points=[(30*i+3+7*j,rng.uniform(55,80)) for j in range(4)]
    line([polar(*p) for p in points],'Brass',1)
    for t,d in points:circle(t,d,.9,'Gold')
for d in [54,85,94,107,115,142,153,156,198,201]:ring(d,'Gold',2)
for i in range(240):
    t=i*1.5
    line([polar(t,106),polar(t,96 if i%5==0 else 101)],'Gold',4 if i%10==0 else 2)
    if i%10==0:circle(t,96,1.1,'Ivory')
for i in range(144):
    t=i*2.5
    line([polar(t-1.25,201),polar(t,198),polar(t+1.25,201)],'Gold',2)
    circle(t,154.5,.6,'Ivory')
terms='春分 清明 谷雨 立夏 小满 芒种 夏至 小暑 大暑 立秋 处暑 白露 秋分 寒露 霜降 立冬 小雪 大雪 冬至 小寒 大寒 立春 雨水 惊蛰'.split()
for i,s in enumerate(terms):
    t=i*15
    line([polar(t-7.5,117),polar(t-7.5,140)],'Brass',2)
    circle(t-7.5,129,1,'Gold')
    # Each term reads upright from the nearest point on the outer rim.
    text(s,*polar(t,129),180-t,51 if i%3==0 else 45,light[i//6] if i%6==0 else 'Ivory')
# Each enamel quadrant has mirrored gilded stems and small almond-shaped leaves.
for i in range(4):
    for side in (-1,1):
        def vine(u):return (i*90+side*(9+32*u),175+6*sin(u*pi*2))
        line([polar(*vine(j/100)) for j in range(101)],'Gold',3)
        for j in range(1,14):
            u=j/15
            t,r0=vine(u)
            sign=(-1)**j
            end=r0+sign*(7+3*sin(j*1.4))
            p=[polar(t,r0),polar(t+side*.6,end),polar(t+side*2.7,end+sign*3),polar(t+side*1.6,r0+sign*2)]
            polygon(p,light[i] if j%3 else 'Gold')
            line([p[0],p[2]],'Gold',2)
            circle(t,193 if sign==1 else 161,.85,'Gold')
        t=i*90+45*side
        line([polar(t,151),polar(t,204)],'Gold',6)
        for dist in [164,190]:
            polygon([polar(t-2.1,dist),polar(t,dist+8),polar(t+2.1,dist),polar(t,dist-8)],'Gold')
            circle(t,dist,2,'Night')
for i,k in enumerate(pal):
    px=12+i%7*30
    py=12+i//7*30
    for d,c in zip([D,M],shade(k)):d.rectangle((px,py,px+25,py+25),c)
for d,c in zip([D,M],shade('Night')):d.rectangle((0,1970,1023,2047),c)
text('岁  时  仪',512,2007,0,70,'Gold')
base.save(dest/'Dial.png')
metal.save(dest/'Finish.png')
print('Parts:',len(parts))
