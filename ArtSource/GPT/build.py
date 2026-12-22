"""Build GPT on the rose window bench in Blender. See README.md for export and preview."""
from pathlib import Path

import bpy
from math import sin, cos, pi, radians, sqrt, exp
from mathutils import Vector as V, Matrix
from mathutils.bvhtree import BVHTree


ROOT = Path(__file__).resolve().parents[2]
bpy.ops.wm.read_factory_settings(use_empty=True)

# Sculpt in millimetres, facing +Z, Y up. The origin rests on the cushion.
# UV0 contains the finish and ambient occlusion. UV1 stays in the rest pose.
SKIN, FACE, HAIR, LILAC, WHITE, RIBBON, FLOUNCE, HORN, TAIL, FIN, PETAL, GOLD, PEACH, DRESS, LACE, SATIN = range(16)
points, faces, tags, detail = [], [], [], []
X, Y, Z = V((1, 0, 0)), V((0, 1, 0)), V((0, 0, 1))

# Upper four bits are motion groups, see GPT.shader.
BODY, HEAD, WAVE, CASCADE, FEET = 0,16,32,48,64
group = BODY
pivot = V((54,554,38))
tilt = (Matrix.Rotation(radians(-9),3,'Z') @ Matrix.Rotation(radians(-8),3,'Y')
        @ Matrix.Rotation(radians(-10),3,'X'))


def head_point(p):
    return pivot + tilt @ (V(p)-Y*100)


def spline(knots, steps):
    """Uniform Catmull-Rom through the cross sections supplied by the sculpt."""
    for i in range(len(knots)-1):
        a, b = knots[max(i-1, 0)], knots[i]
        c, d = knots[i+1], knots[min(i+2, len(knots)-1)]
        for j in range(steps):
            t = j / steps
            yield tuple(q + .5*t*(r-p+t*(2*p-5*q+4*r-s+t*(3*(q-r)+s-p)))
                        for p, q, r, s in zip(a, b, c, d))
    yield knots[-1]


def surface(rows, finish, flip=False, caps=True, closed=True):
    """Join a ring grid without a seam. UVs share the vertex order."""
    first = len(points)
    for i, row in enumerate(rows):
        n = len(row)
        for j, (p, uv) in enumerate(row):
            if group == HEAD:
                p = head_point(p)
            points.append(p)
            tags.append(finish + group)
            detail.append(uv)
            if i and (closed or j+1<n):
                b = first+i*n+j
                c = first+i*n+(j+1) % n
                f = (b-n, c-n, c, b)
                faces.append(f[::-1] if flip else f)
    if caps and closed:
        bottom = tuple(range(first, first+n))
        top = tuple(range(len(points)-n, len(points)))
        faces.extend((bottom if flip else bottom[::-1], top[::-1] if flip else top))


def ball(centre, size, finish, rot=None, n=20, rings=12, flutes=0):
    rows = []
    for i in range(rings+1):
        b = (i/rings-.5)*(pi-.016)
        row = []
        for j in range(n):
            a = 2*pi*j/n
            r = cos(b)*(1 + .043*cos(flutes*a)*cos(b) if flutes else 1)
            v = V((size[0]*r*sin(a), size[1]*sin(b), size[2]*r*cos(a)))
            p = V(centre) + (rot @ v if rot else v)
            row.append((p, (cos(a), i/rings)))
        rows.append(row)
    surface(rows, finish)


def strand(knots, finish, depth=1., n=14, steps=5, guide=Z, ridge=0):
    """Sweep a tapered curl along its transported frame. Knot = x,y,z,half width."""
    samples = list(spline(knots, steps))
    path = [V(k[:3]) for k in samples]
    rows = []
    wide = None
    for i, (p, k) in enumerate(zip(path, samples)):
        tangent = (path[min(i+1, len(path)-1)]-path[max(i-1, 0)]).normalized()
        if wide is None:
            wide = guide.cross(tangent).normalized()
        wide = (wide-tangent*wide.dot(tangent)).normalized()
        deep = tangent.cross(wide)
        row = []
        for j in range(n):
            a = 2*pi*j/n
            r = max(k[3], .15)
            offset = wide*cos(a) + deep*depth*sin(a)*(1-ridge*cos(6*a))
            row.append((p+offset*r, (cos(a), i/(len(path)-1))))
        rows.append(row)
    surface(rows, finish)



def sheet(knots, side=1, height=.36, guide=None, shade=HAIR, cols=10):
    """Open hair sheet. Each section controls the ridge and two free borders."""
    samples = list(spline(knots, 5))
    path = [V(k[:3]) for k in samples]
    rows = []
    for i,p in enumerate(path):
        tangent = (path[min(i+1,len(path)-1)]-path[max(0,i-1)]).normalized()
        normal = guide or V((p.x,p.y-105,p.z))
        wide = normal.cross(tangent).normalized()
        out = tangent.cross(wide)
        row = []
        for j in range(cols+1):
            u = j*2/cols-1
            width = max(.04,samples[i][3 if u<0 else 4])
            arc = height*width*(.85*u*u+.24*u**4+.04*sin(u*6))
            v = p + wide*width*u - out*arc
            row.append((V((side*v.x,v.y,v.z)), (u,i/(len(path)-1))))
        rows.append(row)
    surface(rows,shade,flip=side>0,closed=False)


def face():
    # A pointed chin, mouth plane, full cheekbones, recessed eyes and a nose bridge.
    profile = [(0,2,63,2),(5,21,54,18),(16,44,36,42),(29,61,20,62),
               (44,73,9,77),(65,78,4,84),(93,80,2,88),(117,82,1,89),
               (154,76,-2,76),(183,56,0,55),(196,26,1,26),(200,2,2,2)]
    rows = []
    for y,w,centre,d in spline(profile,5):
        row=[]
        for j in range(96):
            a = j*2*pi/96
            x = w*sin(a)
            z = centre+d*cos(a)
            if cos(a)>0:
                z += (11*exp(-(x/7.2)**2-((y-42)/7)**2)
                      + 5*exp(-(x/8)**2-((y-52)/16)**2)
                      + 3*exp(-(x/14)**2-((y-23)/5)**2)
                      - 2.8*exp(-((abs(x)-33)/20)**2-((y-67)/13)**2)
                      + 5.2*exp(-((abs(x)-40)/23)**2-((y-45)/14)**2))*cos(a)
            row.append((V((x,y,z)),(x,y-65)))
        rows.append(row)
    surface(rows,FACE)
    for s in (-1,1):
        # Swept elf ears with a warm concha and a drop earring.
        strand([(s*64,49,2,14),(s*82,53,2,17),(s*103,61,-4,9),(s*130,78,-21,.4)],SKIN,.53)
        strand([(s*77,50,9,6),(s*87,54,10,9),(s*106,63,0,3),(s*116,69,-7,.3)],PEACH,.3)
        ball((s*86,42,10),(4,4,4), GOLD,n=12,rings=6)
        strand([(s*86,42,10,1),(s*87,25,11,.65),(s*87,17,11,.8)],GOLD,n=8)
        strand([(s*87,24,11,.2),(s*87,12,11,4),(s*87,9,11,.3)],RIBBON,n=12)
        strand([(58*s,169,14,14),(74*s,188,17,18),(78*s,207,14,13),
                (75*s,224,12,8),(85*s,246,9,.3)],HORN,n=22)
        for y,x,z,r in [(193,76,17,18),(203,78,15,15.5),(216,76,13,11)]:
            ball((s*x,y,z),(r,1.6,r),GOLD if y==193 else PETAL,
                 Matrix.Rotation(s*.24,3,'Z'),20,6)


def hair():
    # Nested crown sections leave an irregular part. The low fringe divides
    # only as it reaches the eyebrows, with wisps peeling off at the temples.
    cap=[]
    for i in range(22):
        row=[]
        for j in range(80):
            a = j*2*pi/80
            start = -1.04+1.23*max(0,cos(a))**2
            b = start+(pi/2-.003-start)*i/21
            r = cos(b)*(1+.008*cos(19*a))
            row.append((V((95*sin(a)*r,107+106*sin(b),-6+102*cos(a)*r)),
                        (.72*sin(a*13),1-i/21)))
        cap.append(row)
    surface(cap,HAIR,caps=False)
    for s in (-1,1):
        sheet([(1,210,10,3,3),(37,206,44,20,24),(71,181,58,30,31),
               (88,135,57,30,33),(93,95,44,23,22),(101,78,37,10,12),(122,83,26,.3,.3)],s)
        sheet([(4,210,9,3,4),(31,208,49,14,17),(65,178,77,24,29),
               (77,133,80,23,24),(76,78,68,20,22),(68,41,59,14,13),(49,21,65,.1,.1)],s)
        sheet([(43,191,56,4,6),(79,160,63,9,13),(87,99,60,8,11),
               (84,52,45,6,8),(76,22,43,4,6),(61,-4,58,.2,.2)],s)
        sheet([(62,166,72,.1,.1),(78,119,83,6,8),(79,76,75,4,5),
               (70,48,70,3,3),(53,35,72,.1,.1)],s,cols=6)
        sheet([(6,209,15,6,8),(27,207,54,19,20),(52,181,87,25,26),
               (57,132,106,24,23),(62,97,94,15,14),(74,70,74,.1,.2)],s)
        sheet([(0,210,20,3,4),(16,205,65,13,20),(32,166,101,18,25),
               (39,129,112,12,20),(48,102,103,7,9),(63,86+s*5,90,.2,.4)],s)
        sheet([(19,198,61,.1,.2),(46,166,103,6,6),(50,121,113,3,3),(59,81,90,.1,.1)],s,cols=6)
    sheet([(1,209,21,3,4),(-9,204,69,18,22),(-21,166,110,24,19),
           (-28,118,109,15,18),(-38,94,100,8,6),(-50,82,87,.2,.2)])
    sheet([(1,208,27,4,4),(11,198,78,20,21),(19,153,113,20,24),
           (18,108,111,17,15),(26,85,99,9,6),(34,78,92,.1,.1)])
    sheet([(-2,210,26,4,5),(-7,201,73,16,15),(-5,161,118,20,18),
           (8,116,121,17,17),(10,91,108,11,10),(-3,67,97,.1,.1)])
    sheet([(-12,183,96,.2,.2),(-19,143,119,6,8),(-14,98,112,4,6),(1,78,100,.1,.1)])
    sheet([(-6,177,104,.1,.1),(-6,144,124,5,5),(6,121,127,5,4),(25,113,122,.2,.2)],height=.24)
    strand([(1,209,22,2),(-10,229,21,5),(-8,254,19,5),(6,268,18,4),
            (22,270,20,2.3),(31,263,27,.1)],HAIR,.45)
    blossom((78,128,88),24,Matrix.Rotation(.65,3,'Y') @ Matrix.Rotation(-.18,3,'X'))
    for i in range(3):
        ball((86+i*2,106-5*i,74-4*i),(2.3,2.3,2.3),GOLD,n=10,rings=6)


def long_hair():
    # Flow around the shoulders in asymmetric waves. Keep the gap next to the neck.
    global group
    group = CASCADE
    for i in range(-4,5):
        x = i*23+42
        z = -114 + abs(i)*8
        dx = 23*sin(i*1.8)
        sheet([(x*.47+19,600,8,8,10),(x,547,z+47,28,29),
               (x*1.19,439,z,37,39),(x*1.42+dx-44,331,z-19,41,38),
               (x*1.7-40,209,z+7,39,42),(x*1.65+dx-55,115,z-4,43,34),
               (x*1.93-61,42,z-22,31,24),(x*2.17+dx-73,18,z+8,19,20),
               (x*2.4+dx-60,24+14*cos(i),z+53,.4,.2)],guide=-Z,shade=LILAC if i%3==0 else HAIR)
    for s in (-1,1):
        def curl(rows,depth=.63,cols=10):
            sheet([(x*s+o,y,z,l,r) for x,o,y,z,l,r in rows],height=depth,
                  guide=V((s*.44,0,1)),cols=cols)
        curl([(41,55,587,4,9,13),(85,52,531,-1,37,44),(91,36,433,-26,53,60),
              (161,22,335,-36,64,61),(137,18,239,-42,58,56),(222,2,148,-34,56,52),
              (207,0,67,-49,35,42),(257,0,27,-32,21,19),(301,0,53,11,.1,.2)])
        curl([(63,50,558,-14,18,15),(87,40,455,-7,36,38),(145,20,369,-20,38,54),
              (185,12,319,-10,32,31),(166,0,218,17,27,29),(207,0,158,5,25,21),
              (247,0,109,24,13,10),(235,0,85,39,.2,.2)])
        curl([(67,40,556,-6,5,6),(103,48,462,-7,12,15),(185,20,352,-18,13,15),
              (210,3,300,-20,7,7),(196,0,244,19,.1,.1)],.32,6)
        curl([(184,1,237,-7,8,13),(223,0,188,1,11,12),(257,0,159,-22,6,7),
              (260,0,125,-24,4,4),(247,0,103,-21,.2,.1)],.35,6)
        # Long locks in front drift in a narrower arc across the bodice.
        curl([(61,55,548,51,5,6),(76,50,496,64,17,21),(80,45,430,89,19,24),
              (66,32,374,137,24,21),(83,23,320,135,18,20),
              (104,24,285+28*s,125,11,16),(92,25,261+26*s,140,6,5),(67,24,258+25*s,145,.1,.1)],.46)
        curl([(71,47,485,69,.2,.2),(59,40,411,120,4,6),(50,37,366,154,4,5),
              (64,25,322,157,3,4),(84,21,300,154,.2,.2)],.34,6)
    group = BODY


def blossom(centre, size, rot):
    for i in range(10):
        a = i*2*pi/5 + (.56 if i>=5 else 0)
        m = rot @ Matrix.Rotation(a,3,'Z')
        p = V(centre) + m @ V((0,.49,.08)) * size
        if i >= 5:
            p = V(centre) + m @ V((0,.28,.28)) * size
        ball(p, V((.39,.55,.18))*size*(.68 if i>=5 else 1),
             PETAL, m @ Matrix.Rotation(.36,3,'Y') @ Matrix.Rotation(.18,3,'X'), 14, 8)
    ball(V(centre)+rot@Z*size*.4, (size*.17,)*3, GOLD, n=14, rings=8)



def torso():
    # (height, horizontal offset, depth offset, width, depth, pleat)
    def fabric(profile,finish,n=72,folds=12):
        rows = []
        for y,x,z,w,d,f in spline(profile,3):
            row=[]
            for j in range(n):
                a=2*pi*j/n
                wave=f*(cos(folds*a)+.16*sin(2*folds*a))
                p=V((x+(w+wave)*sin(a),y-9*sin(a),(d+wave)*cos(a)+z))
                row.append((p,(sin(a),y)))
            rows.append(row)
        surface(rows,finish)
    strand([(41,385,28,45),(45,418,29,34),(48,456,30,31),(53,498,39,38)],SKIN,.88,26)
    fabric([(133,8,7,117,97,3),(196,15,10,89,73,3),(243,20,16,78,65,1),
            (280,25,22,84,78,3),(325,32,31,103,94,4),(352,35,31,109,88,4),
            (379,39,31,124,72,2),(392,42,26,121,55,2),(413,44,29,49,41,0)],WHITE)
    fabric([(359,37,31,132,97,5),(371,38,33,137,88,6),
            (395,42,32,113,66,5),(412,43,29,71,54,4),(424,44,29,42,39,2)],PETAL,100,20)
    fabric([(355,37,31,132,98,5),(359,37,31,134,99,5),(363,37,31,132,97,5)],RIBBON,100,20)
    fabric([(413,44,29,42,41,0),(418,44,29,44,43,0),(431,45,30,40,39,0)],SATIN)
    fabric([(428,45,29,42,40,2),(441,46,30,41,39,3)],LACE,84,14)
    fabric([(200,16,10,100,88,1),(230,19,15,87,73,1),(257,22,19,89,79,1)],SATIN)
    for y,x,z,w,d in [(212,16,12,98,86),(253,22,19,90,81)]:
        fabric([(y-2,x,z,w,d,1),(y,x,z,w+1,d+1,1),(y+2,x,z,w,d,1)],GOLD)
    for i in range(5):
        ball((24+2*i,270+i*16,[103,113,122,127,129][i]),(4,4,4),GOLD,n=10,rings=6)
    for s in (-1,1):
        strand([(23+s*14,254,101,2),(22-s*13,235,95,1.6),(19+s*14,209,100,1.6)],RIBBON,n=8)
        strand([(19+s*49,255,76,1.3),(22+s*53,277,92,1.4),(31+s*65,328,112,1.8),
                (35+s*71,351,112,1.6)],SATIN,n=8)
    ribbon((37,361,139),39)
    ball((37,361,149),(10,12,5),GOLD)
    ball((37,361,153),(7,9,5),FIN)


def ribbon(centre,size,rot=Matrix.Identity(3)):
    for s in (-1,1):
        def part(path,shade,depth):
            strand([(*(V(centre)+rot@V((s*x,y,z))*size),size*w) for x,y,z,w in path],shade,depth,12,3,guide=rot@Z)
        part([(0,0,0,.11),(.46,.1,.05,.25),(.99,.17,-.05,.42),
              (1.09,.17,.02,.32),(.88,.14,.19,.23),(.5,.08,.26,.14),(0,0,.06,.08)],RIBBON,.29)
        part([(.13,0,0,.1),(.39,-.37,0,.18),(.56,-1.06,.04,.22),(.87,-1.6,.14,.2)],RIBBON,.18)
        part([(.3,-.04,.04,.06),(.47,-.47,.06,.07),(.69,-1.1,.12,.052),(.99,-1.45,.17,.01)],GOLD,.28)
    ball(centre,V((.26,.28,.23))*size,SATIN)


def skirt():
    # A long bell skirt gathered over the knees. The back fans out on the cushion.
    # Each row controls front and back hem height separately.
    def layer(knots,finish):
        rows=[]
        for front,back,offset,z,w,d,fold in spline(knots,4):
            row=[]
            for i in range(144):
                a=2*pi*i/144
                u=cos(a)
                phase=18*a+.011*front
                f=fold*(.85*cos(phase)+.23*cos(2*phase+.44))
                y=back+(front-back)*max(0,u)**2.6 + f*.36
                p=V((offset+sin(a)*(w+f),y,z+u*(d+f)))
                row.append((p,(min(i,144-i)/8,len(rows)*.25)))
            rows.append(row)
        surface(rows,finish,caps=finish==LILAC)
        return rows
    layer([(-88,8,-41,167,302,302,8),(-41,31,-41,165,288,309,11),
           (34,71,-39,159,265,298,12),(110,104,-27,151,212,242,10)],LILAC)
    layer([(-69,14,-44,171,320,318,14),(-53,21,-44,171,315,314,14),
           (-5,48,-42,169,282,303,12),(21,58,-40,160,268,281,11)],FLOUNCE)
    fabric=layer([(-5,42,-42,168,296,318,13),(28,56,-41,167,288,315,13),
           (76,76,-36,166,276,284,12),(110,98,-35,163,244,274,10),
           (138,120,-30,149,212,241,8),(159,141,-23,112,174,200,6),
           (178,177,5,32,121,119,4),(200,200,14,9,89,74,3),(218,218,16,13,74,62,1)],DRESS)
    for s in (-1,1):
        a=2*pi*16*s/144
        rot=Matrix.Rotation(a,3,'Y') @ Matrix.Rotation(-.32,3,'X')
        ribbon(fabric[8][16*s][0]+rot@Z*4,24,rot)


def blend_hand(start, first_face):
    """Unify the finger webs and palm at modelling time, before baking visibility."""
    mesh=bpy.data.meshes.new('Palm')
    mesh.from_pydata(points[start:],[],[tuple(i-start for i in f) for f in faces[first_face:]])
    mesh.update()
    obj=bpy.data.objects.new('Palm',mesh)
    bpy.context.scene.collection.objects.link(obj)
    bpy.context.view_layer.objects.active=obj
    obj.select_set(True)
    mesh.remesh_voxel_size=2.15
    bpy.ops.object.voxel_remesh()
    smooth=obj.modifiers.new('Knuckles','SMOOTH')
    smooth.factor=.74
    smooth.iterations=6
    bpy.ops.object.modifier_apply(modifier=smooth.name)
    reduce=obj.modifiers.new('Simplify','DECIMATE')
    reduce.ratio=.48
    bpy.ops.object.modifier_apply(modifier=reduce.name)
    del points[start:],tags[start:],detail[start:],faces[first_face:]
    for v in obj.data.vertices:
        points.append(v.co.copy())
        tags.append(SKIN+group)
        detail.append((0,0))
    faces.extend(tuple(start+i for i in f.vertices) for f in obj.data.polygons)
    bpy.data.objects.remove(obj,do_unlink=True)


def arms():
    global group
    # Short puffed shoulder and gathered bishop sleeves.
    for s in (-1,1):
        x=40+s*111
        rot=Matrix.Rotation(s*.41,3,'Z')
        ball((x,355-s*10,19),(56,64,60),WHITE,rot,40,16,8)
        # Align the cuff to the upper arm as it leaves the shoulder.
        axis=V((s*.36,-1,.42 if s<0 else .02)).normalized()
        ring=Y.rotation_difference(axis).to_matrix()
        centre=V((x+s*21,306-s*10,48 if s<0 else 16))
        ball(centre,(56,13,57),SATIN,ring)
        ball(centre+axis*11,(57,11,57),PETAL,ring,36,10,9)
        blossom(centre+V((s*33,0,43)),13,Matrix.Rotation(s*.6,3,'Y'))
    strand([(155,359,13,38),(192,279,13,46),(221,184,18,50),
            (249,98,33,62),(269,42,82,39)],WHITE,.9,24,6,ridge=.063)
    # The right palm rests on the cushion. Fingertips make a gentle arc.
    ball((269,42,82),(43,17,43),RIBBON,Matrix.Rotation(-.72,3,'X'))
    ball((274,31,91),(45,18,44),LACE,Matrix.Rotation(-.72,3,'X'),32,12,8)
    start, first_face=len(points),len(faces)
    ball((286,17,112),(35,15,45),SKIN,Matrix.Rotation(.31,3,'Y'))
    for i,length in enumerate([50,57,53,40]):
        x=272+i*14
        strand([(x,17,120,8),(x+7,13,137,7),(x+i*4+10,10,125+length,6),
                (x+i*4+10,8,130+length,.8)],SKIN,n=10,steps=3)
    strand([(265,18,123,13),(246,11,148,10),(242,10,166,.3)],SKIN,n=10)
    blend_hand(start,first_face)
    strand([(-69,374,23,44),(-95,312,44,43),(-131,236,92,49),
            (-143,211,117,48),(-144,195,121,22)],WHITE,.93,24,ridge=.05)
    ball((-141,213,116),(50,53,50),WHITE)
    group=WAVE
    strand([(-138,204,108,47),(-158,248,145,54),(-173,289,180,58),
            (-196,350,212,46),(-206,390,224,27)],WHITE,.96,28,5,ridge=.067)
    for y,z,r,shade in [(368,218,46,SATIN),(378,221,42,GOLD),(383,224,42,RIBBON),(394,228,44,PETAL)]:
        ball((-203,y,z),(r,11,r),shade,Matrix.Rotation(.34,3,'X') @ Matrix.Rotation(.25,3,'Z'),
             32,9,8 if shade==PETAL else 0)
    start, first_face=len(points),len(faces)
    strand([(-206,386,223,21),(-211,406,231,19),(-215,440,234,30),
            (-215,457,236,31),(-215,469,237,19)],SKIN,.49,20)
    ball((-215,440,234),(33,35,16),SKIN)
    # Fingers are slightly bent, splayed and unequal in length.
    for i,(length,angle) in enumerate([(38,-11),(52,-6),(57,2),(51,10)]):
        x=-237+i*14.8
        strand([(x,445,237,9),(x,461,237,8.3),(x+angle*.55,460+length*.45,236,6.7),
                (x+angle*.85,460+length*.72,239,6),(x+angle,459+length,244,5.4),
                (x+angle,464+length,247,.45)],SKIN,n=12,steps=4)
    strand([(-204,419,239,12),(-194,431,242,15),(-180,440,246,9),
            (-169,452,247,6.4),(-167,457,248,.4)],SKIN,n=12)
    blend_hand(start,first_face)
    group=BODY


def feet():
    global group
    group=FEET
    # White stockings under the flounces, ankles loosely crossed.
    for s in (-1,1):
        x=-39-59*s
        z=350+63*s
        strand([(-57+s*53,53,364+s*17,49),(-58+s*54,-49,355+s*29,47),
                (-58+s*32,-127,355+s*51,44),(x,-235,z,29),(x,-292,z,25)],LACE,n=22)
        base=V((x,-286,z))
        for dy,r,shade in [(20,33,RIBBON),(14,34,GOLD),(5,40,PETAL)]:
            ball(base+Y*dy,(r,9,r),shade,n=32,rings=8,flutes=8 if dy==5 else 0)
        m=Matrix.Rotation(-.23+s*.1,3,'Y') @ Matrix.Rotation(.43+.09*s,3,'X')
        def pos(dx,dy,dz):
            return base+m@V((dx,dy,dz))
        ball(pos(0,-34,34),(45,15,93),SATIN,m)
        ball(pos(0,-26,34),(46,12,93),RIBBON,m)
        ball(pos(0,-11,31),(45,27,89),WHITE,m)
        ball(pos(0,2,3),(32,29,43),LACE,m)
        for j in range(12):
            a=2*pi*j/12
            ball(pos(35*sin(a),7,76+33*cos(a)),(14,15,17),PETAL,m,12,8)
        ball(pos(0,7,76),(41,19,43),WHITE,m)
        blossom(pos(0,24,83),17,m @ Matrix.Rotation(-1.31,3,'X'))
    group=BODY


def tail():
    path=[(32,44,-92,52),(170,52,-140,52),(308,41,-91,47),
          (412,45,-21,43),(464,47,79,38),(438,53,143,29),
          (397,115,176,23),(413,182,163,13),(465,202,131,.1)]
    strand(path,TAIL,n=24,steps=8,guide=Y)
    samples=list(spline(path,8))
    for i in range(18,58,5):
        p=V(samples[i][:3])
        d=(V(samples[i+1][:3])-p).normalized()
        r=samples[i][3]
        up=Y.lerp(X,max(0,(i-35)/23)).normalized()
        up=(up-d*up.dot(d)).normalized()
        strand([(*(p+up*r*.62),r*.55),(*(p+up*r*1.06+d*r*.23),r*.48),
                (*(p+up*r*1.47+d*r*.96),.25)],FIN,.36,12,4,guide=up.cross(d))


def occlusion(mesh):
    """Cosine-weighted local visibility, smoothed along the topology before export."""
    bvh = BVHTree.FromPolygons(points, faces)
    count = 42
    rays = []
    for i in range(count):
        r = sqrt((i+.5)/count)
        a = i*2.39996323
        rays.append(V((r*cos(a),r*sin(a),sqrt(1-r*r))))
    result = []
    for p, v in zip(points,mesh.vertices):
        n = v.normal
        n = V((-n.x,n.z,n.y))
        frame = Z.rotation_difference(n)
        start = p+n*.35
        coverage = 0
        for ray in rays:
            hit = bvh.ray_cast(start,frame @ ray,83)[3]
            if hit is not None:
                coverage += (1-hit/83)**1.3
        result.append(1-coverage/count)
    edges = [tuple(e.vertices) for e in mesh.edges]
    for _ in range(2):
        sums = [x*4 for x in result]
        weights = [4]*len(result)
        for a,b in edges:
            sums[a] += result[b]
            sums[b] += result[a]
            weights[a] += 1
            weights[b] += 1
        result = [s/w for s,w in zip(sums,weights)]
    return result


def export():
    mesh = bpy.data.meshes.new('GPT')
    mesh.from_pydata([(-p.x*.001,p.z*.001,p.y*.001) for p in points], [], faces)
    mesh.update()
    for poly in mesh.polygons:
        poly.use_smooth=True
    ao = occlusion(mesh)
    mesh.uv_layers.new(name='Finish')
    mesh.uv_layers.new(name='Detail')
    for loop in mesh.loops:
        i = loop.vertex_index
        mesh.uv_layers[0].data[loop.index].uv = (tags[i],ao[i])
        mesh.uv_layers[1].data[loop.index].uv = detail[i]
    obj = bpy.data.objects.new('GPT',mesh)
    bpy.context.scene.collection.objects.link(obj)
    bpy.context.view_layer.objects.active=obj
    obj.select_set(True)
    print('GPT',len(points),'vertices',sum(len(f)-2 for f in faces),'triangles')
    bpy.ops.export_scene.fbx(filepath=str(ROOT/'Assets/Season/Models/GPT.fbx'),
                             use_selection=True, object_types={'MESH'}, apply_unit_scale=True,
                             apply_scale_options='FBX_SCALE_UNITS', bake_anim=False,
                             bake_space_transform=True, axis_forward='-Z', axis_up='Y', path_mode='STRIP')


long_hair()
group = HEAD
face()
hair()
group = BODY
torso()
skirt()
arms()
feet()
tail()
export()
