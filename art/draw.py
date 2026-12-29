"""Draw Pippin on a 64px grid. Run from the repository root with Pillow installed."""
from PIL import Image, ImageDraw
from math import sin, cos, pi

actions = """Idle Walk Run Sit Loaf Stretch Yawn Groom Twitch Flick Look Sniff
Climb Perch Peek Hang Jump Fall Land Splat Scratch Slide Balance Drag
Zoom Chase Dizzy Wiggle Pounce Miss Box Stare Roll Collapse Sneeze Crab Dance Startle
Nap Dream Wake Sun Snooze Eat Happy Bonk Sulk Pet Alert Point Play""".split()
ink, fur, shade, white, pink = '#382533','#928590','#736772','#fff6eb','#ff9899'
light, blush, gold = '#b9a7ae','#eb727f','#ffcd62'

def sprite(a,i):
    im=Image.new('RGBA',(64,64))
    d=ImageDraw.Draw(im)
    t=i*pi/6
    s,c=sin(t),cos(t)
    def line(points,color=ink,w=1):
        d.line([(round(x),round(y)) for x,y in points],fill=color,width=w,joint='curve')
    def oval(x,y,w,h,color,stroke=ink):
        d.ellipse((round(x-w),round(y-h),round(x+w),round(y+h)),color,stroke)
    def poly(points,color,outline=None):
        d.polygon([(round(x),round(y)) for x,y in points],color,outline)
    def paw(x,y,r=4):
        oval(x,y,r,3,white)
        line([(x-1,y+1),(x-1,y+2)],light)
        line([(x+1,y+1),(x+1,y+2)],light)
    def star(x,y):
        poly([(x,y-4),(x+1,y-1),(x+4,y),(x+1,y+1),(x,y+4),(x-1,y+1),(x-4,y),(x-1,y-1)],gold,ink)
    def tail(points):
        for k,col in [(9,ink),(6,shade),(5,fur)]:
            line(points,col,k)
            for x,y in points: oval(x,y,k//2,k//2,col,None)
        x,y=points[-1]
        oval(x,y,3,3,white,None)
    def face(x,y,closed=False):
        for sign in (-1,1):
            def ear(points,col,out=None):
                poly([(x+sign*u,y+v) for u,v in points],col,out)
            h=3 if a=='Twitch' and i in (2,3,6) and sign>0 else 0
            ear([(7,-10),(14,-16+h),(17,-16+h),(18,-12),(17,1)],fur,ink)
            ear([(10,-8),(15,-14+h),(16,-4)],pink)
        oval(x,y+1,18,13,fur)
        # blend ear roots into the silhouette
        for z in (-1,1):
            poly([(x+9*z,y-11),(x+16*z,y-5),(x+16*z,y-2),(x+8*z,y-5)],fur)
        oval(x,y+7,15,6,white,None)
        poly([(x,y-7),(x-6,y+5),(x+6,y+5)],white)
        for z in (-1,1):
            u=x+8*z
            line([(x+z*5,y-5),(x+z*6,y-6)],light,2)
            if closed or (i==10 and a in ('Idle','Sit','Loaf','Pet','Box','Look')):
                k=2 if a in ('Nap','Dream','Snooze','Splat','Sun','Sulk') else -2
                line([(u-3,y+2),(u,y+k+2),(u+3,y+2)],ink,2)
            elif a=='Dizzy':
                line([(u-2,y),(u+2,y+4)],ink,2)
                line([(u-2,y+4),(u+2,y)],ink,2)
            else:
                r=4 if a in ('Stare','Startle','Alert','Fall','Bonk','Miss') else 3
                oval(u,y+2,r+1,4,gold)
                gaze=round(s) if a=='Look' else 0
                oval(u+gaze,y+1,r-1,3,ink)
                oval(u+gaze+1,y,1,1,white,None)
            line([(x+z*13,y+5),(x+z*19,y+4)],light)
            line([(x+z*13,y+7),(x+z*18,y+8)],light)
        if a in ('Yawn','Fall','Startle','Sneeze','Happy','Dance','Bonk','Miss','Zoom'):
            oval(x,y+9,2,round(2+abs(s)*2) if a=='Yawn' else 2,ink)
            line([(x-1,y+10),(x+1,y+10)],pink)
        else:
            line([(x-3,y+9),(x-1,y+9),(x,y+8),(x+1,y+9),(x+3,y+9)])
        poly([(x-2,y+6),(x+2,y+6),(x,y+8)],blush)
    asleep=a in ('Nap','Snooze','Dream','Sun')
    flat=a in ('Splat','Collapse','Land','Loaf','Wiggle','Stretch','Sniff','Eat','Pounce')
    air=a in ('Drag','Fall','Jump','Miss','Slide','Hang','Startle','Roll')
    side=a in ('Climb','Scratch','Slide','Hang')
    walk=a in ('Walk','Perch','Run','Zoom','Crab','Chase','Play','Balance')
    tall=a in ('Sit','Yawn','Groom','Twitch','Look','Dance','Happy','Bonk','Pet','Alert','Point','Dizzy','Stare','Sneeze','Sulk','Box','Peek') or side or air
    wave=round(s*2)
    x=30 if tall else 20
    y=30 if tall else 41
    if a in ('Splat','Collapse','Land'): y=49
    elif flat: y=45
    if a in ('Idle','Sit','Groom','Happy','Alert','Stare','Wake','Sulk','Pet'): y+=round(s*.8)
    if a=='Sneeze': y+=9 if i in (6,7,8) else -2
    if a=='Eat': y+=round(3*s)
    if a in ('Alert','Point','Drag','Fall','Jump','Miss','Startle'): y-=5
    if a in ('Dance','Dizzy','Balance','Crab'): x+=round(4*s)
    if a=='Bonk': y+=7 if i<4 else 0
    if a=='Peek': y+=round(7*s)
    if a in ('Stretch','Wake','Pounce'): y+=round(4*s)
    if walk: y-=round(abs(s)*2)
    if a in ('Jump','Dance','Startle'): y-=round(5*abs(s))
    if a=='Sulk': x+=6
    closed=asleep or a in ('Happy','Splat','Pet','Groom','Collapse','Sulk') or (a=='Sneeze' and i>5) or (a=='Yawn' and abs(s)>.4)
    if asleep:
        oval(34,48+round(s*.6),24,13,fur)
        paw(13,59)
        face(20,45,True)
        tail([(54,45),(58,52),(53,58),(45,59),(37,58+round(s))])
        if a in ('Dream','Nap'):
            for j in range(2):
                u,v=43+j*9,25-j*9-i//3
                line([(u,v),(u+5,v),(u,v+5),(u+5,v+5)],shade,2)
        if a=='Dream': paw(30+wave,59)
        if a=='Sun': star(48,19+wave)
        return im
    if tall:
        by=y+16
        if a in ('Box','Peek'): by=46
        tail([(40,by+5),(49,by+6),(55,by),(56,by-8),(54+wave,by-13)])
        oval(x,by,14,12,fur)
        oval(x,by,10,11,white,None)
        for z in (-1,1):
            py=min(60,by+10)
            if air: py+=z*wave
            if side: py-=4+z*wave
            paw(x+z*(14 if air else 10),py)
    else:
        by=47+round(s*.6)
        if a in ('Splat','Collapse','Land'): by=55
        if a in ('Zoom','Run'): by-=3
        if a in ('Wiggle','Stretch'): by-=4
        sway=round(s*(6 if a in ('Flick','Wiggle') else 3))
        tail([(47,by-3),(55,by-9),(57,by-18),(54,by-24),(47+sway,by-27)])
        for j,bx in enumerate([22,47,15,42]):
            f=t+j*pi/2
            dx=round(sin(f)*(7 if a in ('Zoom','Run') else 4)) if walk else 0
            py=59-round(4*max(0,cos(f))) if walk else 59
            line([(bx,by),(bx+dx,py)],ink,9)
            line([(bx,by),(bx+dx,py)],shade if j<2 else white,6)
            paw(bx+dx,py)
        oval(36,by,20,12 if by<50 else 6,fur)
        oval(34,by+6,15,5,white,None)
    face(x,y,closed)
    if flat and a!='Eat':
        paw(9,59)
        paw(31,60)
    if a=='Hang':
        line([(8,7),(52,7)],ink,2)
        for z in (-1,1):
            u=30+z*12
            line([(u,25),(u,8)],ink,8)
            line([(u,25),(u,8)],white,6)
            paw(u,7)
    elif side:
        for z in (-1,1):
            yy=y+7+z*round(6*s) if a=='Climb' else y+10+z*round(4*sin(2*t))
            line([(x+z*7,by),(7,yy)],ink,8)
            line([(x+z*7,by),(7,yy)],white,6)
            paw(6,yy)
    elif tall and a not in ('Peek','Box'):
        for z in (-1,1):
            u,v=x+z*6,min(59,by+11)
            if air or a=='Dance': u,v=x+z*17,y+10+z*wave*2
            if z<0 and a=='Point': u,v=5,26+wave
            if z<0 and a=='Groom': u,v=x-7,y+7+wave
            line([(x+z*6,by),(u,v)],ink,8)
            line([(x+z*6,by),(u,v)],white,6)
            paw(u,v)
    if a in ('Box','Peek'):
        if a=='Box':
            d.rectangle((10,44,54,62),'#cb875e',ink)
            poly([(10,44),(54,44),(61,50),(4,50)],'#ffca80',ink)
            oval(32,57,3,2,shade,None)
            for j in range(3): oval(29+j*3,54,1,1,shade,None)
        else:
            d.rectangle((0,49,63,63),fill=(0,0,0,0))
            line([(6,48),(58,48)],ink,2)
        paw(19,46)
        paw(44,46)
    if a in ('Bonk','Dizzy','Miss'):
        for j in range(3): star(30+17*cos(t+j*2.1),8+3*sin(t+j*2.1))
    if a=='Bonk' and i<5:
        line([(34,7),(48,14)],ink,4)
        line([(34,7),(48,14)],'#c88750',2)
        poly([(30,1),(39,4),(35,15),(26,12)],blush,ink)
    if a=='Eat':
        oval(19,56,14,4,'#b66a45')
        poly([(4,55),(34,55),(31,62),(7,62)],'#7ec6eb',ink)
        oval(19,58,3,1,white,None)
    if a in ('Happy','Pet'):
        v=14-i
        poly([(24,v),(27,v-2),(30,v),(33,v-2),(36,v),(30,v+6)],blush,ink)
    if a=='Play':
        oval(10+wave,54-abs(wave)*3,7,7,blush)
        for j in range(3): line([(4+wave+j*3,54-abs(wave)*3),(9+wave+j*3,49-abs(wave)*3)],pink)
    if a=='Crab':
        for x in (35,42,49):
            line([(x-3,35),(x,30),(x+3,35)],ink,2)
    if a=='Roll': im=im.rotate(i*30,center=(32,36))
    if a=='Chase' and i>=6: im=im.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    return im

sheet=Image.new('RGBA',(64*12,64*len(actions)))
for row,a in enumerate(actions):
    for i in range(12):
        sheet.paste(sprite(a,0 if a=='Snooze' else i),(i*64,row*64))
sheet.save('art/sprites.png',optimize=True)
icon=sprite('Sit',0)
icon.save('art/Pippin.ico',sizes=[(16,16),(32,32),(48,48),(64,64)])
for size in [44,150,50]:
    icon.resize((size,size),Image.Resampling.NEAREST).save(f'art/logo{size}.png')
with open('src/Core/Pose.cs','w') as out:
    out.write('// Generated by art/draw.py in sprite row order.\nnamespace Pippin;\n\npublic enum Pose { '+', '.join(actions)+' }\n')
