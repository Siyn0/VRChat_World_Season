"""Build GPT on the rose window bench in Blender. See README.md for export and preview."""
from pathlib import Path

import bpy
from math import sin, cos, pi, sqrt
from mathutils import Vector as V, Matrix
from mathutils.bvhtree import BVHTree


ROOT = Path(__file__).resolve().parents[2]
bpy.ops.wm.read_factory_settings(use_empty=True)

# Coordinates follow Snow.png. The vertical axis runs downwards from the top of
# the illustration, x is measured from its centre line and z points at the viewer.
# The seated pose folds the legs at the cushion and drapes the skirt over the edge.
UNIT = .00083
SEAT = 850
SKIN, FACE, HAIR, UNDER, WHITE, BOW, LILAC, HORN, TAIL, FIN, PETAL, CUFF, EAR, DRESS, LACE, CAP = range(16)
points, faces, tags, detail = [], [], [], []
X, Y, Z = V((1,0,0)), V((0,1,0)), V((0,0,1))
BODY, HEAD, WAVE, CASCADE, FEET = 0,16,32,48,64
group = BODY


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
    """Tapered sweep for horns, limbs and trims. Knot = x,y,z,half width."""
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
            t=i/(len(path)-1)
            row.append((p+offset*r,(cos(a),t)))
        rows.append(row)
    surface(rows, finish)



def lock(knots, side=1, shade=HAIR, steps=5, cols=12):
    """Flow between two drawn edges, with signed height for the changing ridge.

    Each section is two independent 3D points and a bow. Sections need not be
    horizontal. Their tilt carries the cross section around the curl and back.
    """
    rows = []
    samples = list(spline(knots,steps))
    for i,(x,y,z,b,c,d,h) in enumerate(samples):
        row = []
        span = V((b-x,c-y,d-z))
        t = i/(len(samples)-1)
        for j in range(cols+1):
            u = j/cols
            m = 2*u-1
            rise = (1-m*m)*(1+.12*m+.044*sin(6*m+t*4))
            pos = V((x,y,z)) + u*span + Z*(h*rise)
            # The shader measures edge width in the portrait coordinate system.
            row.append((V((pos.x*side,pos.y,pos.z)),(m,span.length*.5)))
        rows.append(row)
    surface(rows,shade,flip=(side<0) != (sum(k[-1] for k in knots)<0),closed=False)


def profile(knots, finish, n=64, folds=0):
    # Last coordinate controls the nose in face sections and folds in cloth.
    rows=[]
    for y,z,w,d,relief in spline(knots,4):
        row=[]
        for j in range(n):
            a=2*pi*j/n
            if finish==FACE:
                # Concentrate samples along the bridge and tip of the nose.
                a-=.5*sin(a)
            wave=0 if finish==FACE else relief*cos(folds*a)
            x=(w+wave)*sin(a)
            depth=(d+wave)*cos(a)
            if finish==FACE and depth>0:
                # Keep the eye area broad, then round the cheeks into the chin.
                jaw=min(1,max(0,(y-462)/58))
                depth=d*sqrt(max(0,1-abs(sin(a))**(2.75-.75*jaw)))
                # Blend into the cheeks with zero slope along both sides.
                depth+=relief*max(0,1-(x/24)**2)**2
            if finish==LACE:
                y0=y+.57*wave
                row.append((V((x,y0,z+depth)),(sin(a)*2,(y-566)/42)))
            else:
                row.append((V((x,y,z+depth)),(x,y)))
        rows.append(row)
    surface(rows,finish,caps=finish!=LACE)


def head():
    # A gradual bridge, short upturned tip and steep underside, all part of
    # the face surface. The final rings roll back under the chin.
    profile([(200,0,9,9,0),(248,0,115,124,0),(320,0,156,158,0),
             (397,8,164,164,0),(428,13,160,154,0),(442,16,157,149,.4),
             (448,17,155.5,147.3,2.1),(451,17.4,154,146.5,4),
             (455,18,153,145.5,8.3),
             (460,19,151,144,15),(462,19.5,150,143.3,17.7),
             (464,20,149,142.6,17.5),(469,22,145,140,14.4),
             (476,25,140,136.5,9.1),(482,29,134,131.5,7.4),
             (487,32,128,126,4.8),(494,38,120,117,1.2),
             (504,50,102,105,0),(514,59,81,92,0),(522,74,56,65,0),
             (526,89,30,36,0),(527,102,2,2,0)], FACE,160)
    # The scalp ends behind the fringe, above the eyes.
    rows=[]
    for i in range(32):
        row=[]
        for j in range(88):
            a=j*2*pi/88
            end=2.52-1.14*max(0,cos(a))**1.5
            b=.005+end*i/31
            r=sin(b)*(1+.008*cos(14*a))
            row.append((V((233*sin(a)*r,354-203*cos(b),-31+205*cos(a)*r)),(cos(a),i/31)))
        rows.append(row)
    surface(rows,CAP,caps=False)
    for s in (-1,1):
        strand([(142*s,449,23,26),(174*s,451,23,33),(206*s,452,26,24),
                (232*s,455,29,4)],SKIN,.62,20)
        strand([(151*s,455,41,10),(178*s,451,43,12),(203*s,451,43,6),
                (218*s,452,41,.4)],EAR,.34)
        # A single uninterrupted horn. The blue tip and curved bands use length UV.
        strand([(124*s,241,10,36),(151*s,216,27,41),(148*s,184,31,32),
                (143*s,151,33,24),(154*s,120,37,15),(176*s,104,42,2)],HORN,.91,32,7)
    # The little curl is a continuous C that lifts away from the crown.
    strand([(0,179,71,3),(-29,151,69,10),(-39,110,70,13),
            (-25,75,72,14),(6,56,76,11),(34,59,78,7),(50,72,80,.8)],WHITE,.65,18)


def fringe():
    for s in (-1,1):
        # Turned-out tufts directly above the pointed ears.
        lock([(122,229,-9,157,218,-36,4),(179,297,25,209,275,-16,22),
              (177,360,73,260,340,-7,29),(191,407,77,262,391,12,21),
              (231,449,59,252,421,43,14),(269,447,51,276,427,43,6),
              (288,419,42,289,417,42,0)],s)
        lock([(149,285,-17,159,280,-23,1),(211,334,28,238,325,14,9),
              (239,383,47,257,373,34,7),(243,419,53,250,422,48,3),
              (237,428,50,238,429,50,0)],s)
        # The temple is broad at the root. Two pointed tips leave the cheek clear.
        lock([(6,177,61,21,171,49,4),(55,219,139,104,202,96,21),
              (106,305,164,173,264,107,32),(133,388,145,192,351,88,38),
              (131,447,134,188,416,89,31),(114,468,125,165,456,111,16),
              (98,480,113,132,479,119,9),(98,481,111,99,482,111,0)],s)
        lock([(101,220,95,107,221,90,2),(155,284,125,174,276,105,8),
              (171,359,116,199,361,94,14),(166,426,121,194,426,104,11),
              (154,460,126,174,459,120,5),(152,475,120,153,475,120,0)],s)
        lock([(0,178,89,14,174,74,5),(35,208,151,64,196,125,13),
              (62,262,182,101,238,157,20),(65,317,194,130,301,158,26),
              (88,374,180,138,370,141,17),(111,399,158,132,396,145,9),
              (129,410,147,130,411,147,0)],s)
    # Staggered, unequal bangs. The point on the right curls back above the eye.
    lock([(-5,184,89,4,181,81,2),(-40,216,160,2,209,162,11),
          (-66,277,188,0,266,195,18),(-69,335,190,-7,325,199,16),
          (-61,385,186,-19,374,201,14),(-47,410,178,-26,402,194,6),
          (-22,421,181,-21,420,181,0)])
    lock([(-5,182,90,6,183,88,3),(-13,208,162,42,217,155,13),
          (-5,272,210,51,276,193,19),(5,326,217,58,317,190,22),
          (14,375,217,52,376,193,13),(21,409,201,35,402,191,7),
          (34,420,183,35,421,183,0)])
    lock([(-12,212,157,-7,206,152,0),(-38,263,194,1,251,202,16),
          (-43,324,203,30,309,220,18),(-39,379,204,32,368,217,20),
          (-26,405,202,17,398,211,12),(-10,418,195,5,410,205,6),
          (0,422,193,1,422,193,0)])
    lock([(-10,211,161,-9,210,161,0),(-28,249,197,-16,244,198,6),
          (-24,284,219,-10,275,219,5),(-5,304,228,0,296,229,4),
          (22,310,230,23,310,230,0)],cols=7)


def waves():
    # The crown opens into broad overlapping sheets at the back. Their crests
    # stay offset, so a second S curve can be read between each pair of valleys.
    for s in (-1,1):
        for i in range(3):
            x=i*66
            z=-228+i*27
            lock([(x*.48,196,-102,x*.56+28,206,-114,-7),
                  (x-37,304,-179,x+69,325,z+19,-25),
                  (x-34,417,z,x+79,427,z+32,-41),
                  (x-16,524+17*i,z+17,x+105,492+24*i,z+64,-51),
                  (x-48,612+9*i,z+24,x+82,610,z+51,-45),
                  (x-28,722-13*i,z+38,x+112,700-12*i,z+66,-43),
                  (x-11,787,z+53,x+86,780,z+59,-32),
                  (x+54,817-14*i,z+72,x+56,818-14*i,z+71,0)],s,UNDER)
        # The cool, deeper layer is visible through the openings in the foreground.
        lock([(52,349,-82,180,343,-111,12),(87,493,-72,217,467,-110,56),
              (90,568,-71,246,562,-102,45),(120,672,-73,232,653,-78,42),
              (154,749,-106,296,692,-92,54),(209,790,-87,316,762,-78,43),
              (255,802,-43,289,812,-37,17),(241,824,-8,242,825,-9,0)],s,UNDER)
        lock([(137,365,-75,182,373,-112,21),(174,442,-56,230,435,-75,22),
              (191,498,-53,249,518,-98,18),(236,563,-41,277,550,-86,16),
              (241,608,-43,266,616,-62,11),(216,610,-19,216,612,-20,0)],s,UNDER)
        # Ear loop and the thread running over the outer wave.
        lock([(184,390,-37,190,386,-46,2),(196,446,-11,224,439,-29,13),
              (228,475,3,258,459,-15,11),(252,504,13,271,491,-4,10),
              (249,532,12,263,528,-2,7),(235,536,5,236,538,5,0)],s)
        lock([(178,405,-41,187,414,-54,7),(198,481,-3,226,469,-15,18),
              (225,532,12,247,511,1,16),(276,559,27,294,536,8,15),
              (300,592,24,324,584,4,12),(291,616,19,308,614,4,8),
              (274,620,12,276,621,12,0)],s)
        # A reverse wave crossing the ear loop before dipping behind the next curl.
        lock([(201,412,-36,207,417,-39,0),(202,501,-8,224,493,-29,14),
              (257,543,-14,282,537,-41,14),(279,573,-12,300,560,-29,14),
              (267,598,-9,290,608,-14,13),(232,614,-5,264,636,-11,8),
              (239,643,-4,241,645,-4,0)],s,UNDER)
        # C-shaped loop. The inner edge curls inwards while the outside wraps around.
        lock([(212,577,-37,236,575,-51,6),(235,643,0,281,615,-16,19),
              (308,643,8,341,620,-16,15),(344,670,10,378,655,-11,19),
              (330,695,6,363,698,-10,13),(298,701,4,323,712,-6,7),
              (291,698,11,292,700,11,0)],s)
        lock([(127,398,-30,152,402,-46,13),(148,477,-7,198,485,-38,29),
              (140,533,4,202,566,-22,28),(172,602,2,245,629,-12,43),
              (239,663,21,317,638,17,36),(280,703,37,320,693,27,21),
              (274,720,28,301,721,26,10),(256,714,19,257,715,19,0)],s)
        lock([(186,562,-42,191,561,-44,0),(208,675,14,269,654,-2,30),
              (260,739,19,303,712,8,28),(313,784,11,333,746,21,16),
              (350,773,9,355,744,22,9),(374,732,14,374,730,15,0)],s)
        lock([(232,634,-15,234,633,-16,0),(238,715,40,278,695,5,32),
              (283,777,49,316,747,22,26),(296,798,58,333,797,37,18),
              (289,819,65,316,825,33,11),(276,832,52,277,832,52,0)],s)
        lock([(251,571,8,255,572,9,2),(254,625,43,271,623,30,14),
              (267,679,49,293,667,45,15),(292,707,54,304,699,41,8),
              (296,717,51,297,718,51,0)],s)
        lock([(187,634,-24,190,637,-24,2),(196,692,47,240,686,25,27),
              (238,751,53,279,724,53,21),(256,787,59,279,786,51,14),
              (246,808,62,255,816,52,7),(224,811,57,225,812,57,0)],s)
        # Foreground curls turning away from the puff sleeves.
        lock([(130,393,-6,169,397,-19,17),(146,478,37,194,477,23,26),
              (153,552,42,221,530,21,35),(189,617,67,238,594,38,26),
              (204,659,69,233,642,50,15),(189,675,68,214,683,52,11),
              (168,679,61,168,681,61,0)],s)
        lock([(157,482,6,162,482,4,1),(179,530,37,197,521,26,12),
              (214,577,54,247,567,41,16),(240,612,63,262,608,41,9),
              (230,647,57,231,648,57,0)],s)
        lock([(195,434,-66,208,443,-72,8),(189,497,-56,214,521,-67,18),
              (222,568,-29,257,553,-57,29),(251,604,-26,280,589,-48,21),
              (236,656,-9,271,637,-31,18),(227,681,5,245,675,-13,13),
              (251,707,13,252,707,13,0)],s,UNDER)
        lock([(154,505,-82,194,522,-92,9),(173,601,-57,219,583,-86,23),
              (213,680,-16,279,653,-61,41),(229,738,-2,276,729,-37,38),
              (223,784,-8,257,791,-25,18),(251,807,7,272,806,4,14),
              (268,820,14,269,819,14,0)],s,UNDER)
        # The two short cheek locks bend inward then turn back at the collar.
        lock([(125,405,74,153,413,52,9),(115,480,105,167,481,69,26),
              (91,520,116,141,536,92,18),(69,551,124,99,558,112,14),
              (76,587,137,91,574,127,8),(97,601,133,98,600,133,0)],s)


def camellia():
    # Overlapping white petals and the spiral heart on the right temple.
    centre = V((166,316,168))
    normal = Matrix.Rotation(.34,3,'Y') @ Matrix.Rotation(-.17,3,'X')
    for j in range(10):
        angle = (j%5)*2*pi/5 + (0 if j<5 else .63)
        rot = normal @ Matrix.Rotation(angle,3,'Z')
        r = 1 if j<5 else .59
        pos = centre + rot @ V((0,-27*r,2 if j<5 else 16))
        ball(pos,V((22,24,11))*r,PETAL,rot@Matrix.Rotation(.38,3,'Y'),18,12)
    strand([(*(centre+normal@V((r*cos(a),r*sin(a),26))),2.1)
            for r,a in [(1,0),(3,1.6),(5,3.1),(7,4.7),(10,6.2),(12,7.8)]],LILAC,n=8)


def bow(centre, size, basis, waist=False):
    for s in (-1,1):
        def pos(x,y,z):
            return V(centre)+basis@V((x*s*size,y*size,z*size))
        # Broad, slightly concave loops.
        rows=[]
        for x,y,z,h,d in spline([(0,0,0,.07,.06),(.29,.02,.03,.20,.12),
                                  (.83,.08,.03,.37,.16),(1,.09,.02,.3,.11),
                                  (1.07,.1,0,.08,.03)],4):
            row=[]
            for i in range(18):
                a=i*pi/9
                row.append((pos(x,y+h*cos(a),z+d*sin(a)),(cos(a),x)))
            rows.append(row)
        surface(rows,BOW,flip=s<0)
        if waist:
            # Sit on the pleats all the way across the lap.
            strand([(s*8,661,133,8),(s*15,681,171,11),(s*22,699,234,12),
                    (s*31,719,299,14),(s*39,733,342,14),(s*42,739,350,14)],
                   BOW,.24,guide=-Y)
        else:
            strand([(*pos(.08,.03,0),5),(*pos(.28,.55,.18),7),
                    (*pos(.49,1,.31),8),(*pos(.61,1.42,.34),9)],
                   BOW,.25,guide=basis@Z)
    ball(centre,V((.21,.23,.19))*size,BOW,basis)


def dress():
    strand([(0,482,0,25),(0,534,0,26),(0,578,0,49)],SKIN,n=24)
    profile([(527,0,13,20,0),(548,0,78,55,0),(575,0,99,64,0),(600,0,92,62,0)],SKIN)
    profile([(574,0,66,58,0),(600,1,85,76,4),(629,2,87,79,4),
             (654,2,78,71,1),(676,3,91,79,0)],WHITE,80,10)
    profile([(568,0,70,55,0),(566,0,82,78,4),(574,0,88,84,4),
             (604,0,100,94,7),(608,0,97,93,6),(607,0,83,73,0)],LACE,112,14)
    profile([(653,2,88,78,0),(657,2,91,80,0),(670,3,94,83,0),
             (676,3,91,82,0)],BOW)
    bow((0,652,126),58,Matrix.Rotation(-.71,3,'X'),waist=True)


def lap():
    # Shape and height vary with angle to keep the seat flat and the front closed.
    def layer(path,finish,caps):
        rows=[]
        for y,rear,z,w,d,f in spline(path,4):
            row=[]
            for i in range(144):
                a=2*pi*i/144
                wave=cos(18*a+.18)+.12*sin(36*a)
                fold=f*wave
                h=rear+(y-rear)*max(0,cos(a))**2.5 + .58*fold
                x=(w+fold)*sin(a)
                p=V((x,h,z+(d+fold)*cos(a)))
                if finish==LACE:
                    row.append((p,(sin(a)*5,(y-880)/60)))
                else:
                    row.append((p,(x,h)))
            rows.append(row)
        surface(rows,finish,caps=caps)
    layer([(748,742,107,142,172,3),(814,783,125,180,235,6),
           (924,824,135,225,252,9),(986,845,133,238,254,9)],LILAC,True)
    layer([(670,666,6,91,81,1),(720,705,85,135,170,4),
           (748,733,115,173,225,5),(792,763,130,196,251,6),
           (859,795,137,219,259,7),(888,806,136,222,261,8)],DRESS,False)
    layer([(880,798,136,223,263,7),(897,807,136,232,270,10),
           (932,830,132,256,285,13),(940,837,131,258,286,12)],LACE,False)
    for s in (-1,1):
        rot=Matrix.Rotation(s*.78,3,'Y')@Matrix.Rotation(-.21,3,'X')
        bow((186*s,829,333),37,rot)


def sleeves():
    global group
    for s in (-1,1):
        # Puff, scalloped shoulder trim and bell sleeve, with a narrow wrist band.
        ball((s*107,612,27),(54,51,55),WHITE,Matrix.Rotation(-s*.38,3,'Z'),40,18,8)
        axis=V((s*.41,.88,.35)).normalized()
        rot=Y.rotation_difference(axis).to_matrix()
        ball((s*127,646,45),(54,18,58),LACE,rot,40,12,10)
        group=WAVE if s<0 else BODY
        strand([(s*122,641,44,37),(s*141,678,75,46),(s*183,717,135,59),
                (s*214,744,184,59),(s*214,773,214,38)],WHITE,.96,30,6,ridge=.044)
        axis=V((s*.25,.72,.71)).normalized()
        rot=Y.rotation_difference(axis).to_matrix()
        strand([(s*213,754,202,46),(s*212,767,216,48),
                (s*210,786,232,45),(s*210,789,235,27)],
               CUFF,1,26)
        # The four fingers fan slightly out from the padded palm.
        ball((210*s,797,245),(34,31,19),SKIN,rot)
        ball((182*s,805,256),(12,21,11),SKIN,Matrix.Rotation(s*.46,3,'Z'))
        for j in range(4):
            x=189+j*14
            tip=835-2*(j-1)**2
            strand([(s*x,803,252,9),(s*(x+j-1),818,256,8.6),
                    (s*(x+3*j-4),tip-3,260,7),(s*(x+3*j-4),tip+1,259,3)],SKIN,.95,12,3)
        group=BODY


def shoes():
    global group
    group=FEET
    for s in (-1,1):
        # Legs start well inside the closed underskirt.
        strand([(s*51,852,319,38),(s*52,933,320,37),(s*54,1034,311,33),
                (s*55,1107,318,27)],SKIN,1,24)
        centre=V((s*58,1132,341))
        m=Matrix.Rotation(.28,3,'X')@Matrix.Rotation(s*.08,3,'Y')
        def pos(x,y,z):
            return centre+m@V((x,y,z))
        ball(pos(0,24,0),(55,24,80),BOW,m,32)
        ball(pos(0,13,0),(55,23,78),WHITE,m,32)
        ball(pos(0,-4,5),(51,34,77),WHITE,m,28)
        # One continuous tufted toe, with a lilac four-petal motif.
        flower=m@Matrix.Rotation(.39,3,'X')
        rows=[]
        for i in range(16):
            b=(i/15-.5)*(pi-.012)
            row=[]
            for j in range(72):
                a=j*pi/36
                r=cos(b)*(1+.054*cos(10*a)*cos(b))
                v=V((57*r*cos(a),49*r*sin(a),35*sin(b)))
                row.append((pos(0,-8,61)+flower@v,(v.x,v.y)))
            rows.append(row)
        surface(rows,WHITE)
        for j in range(4):
            a=j*pi/2
            ball(pos(0,-8,61)+flower@V((10*cos(a),10*sin(a),34)),
                 (7.5,7.5,4),LILAC,flower,12,8)
        ball(pos(0,-8,61)+flower@Z*36,(5,5,4),WHITE,n=12,rings=8)
    group=BODY


def dragon_tail():
    path=[(42,797,-69,53),(203,794,-95,57),(333,797,-45,53),
          (416,803,64,47),(426,807,174,41),(395,842,252,35),
          (345,884,290,28),(313,919,295,18),(324,948,286,10),(349,941,276,.3)]
    strand(path,TAIL,n=28,steps=7,guide=Y)
    samples=list(spline(path,7))
    for i in range(15,43,5):
        p=V(samples[i][:3])
        d=(V(samples[i+1][:3])-p).normalized()
        r=samples[i][3]
        up=(-Y).lerp(X,min(1,(i-15)/14))
        up=(up-d*up.dot(d)).normalized()
        strand([(*(p+up*r*.66),r*.63),(*(p+up*r*1.11+d*r*.18),r*.44),
                (*(p+up*r*1.41+d*r*.80),.23)],FIN,.39,14,5,guide=up.cross(d))


def occlusion(mesh):
    """Cosine-weighted local visibility, smoothed along the topology before export."""
    bvh = BVHTree.FromPolygons(points, faces)
    count = 28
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
    for p in points:
        p.y=SEAT-p.y
    faces[:]=[f[::-1] for f in faces]
    mesh.from_pydata([(-p.x*UNIT,p.z*UNIT,p.y*UNIT) for p in points], [], faces)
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


group=HEAD
head()
fringe()
camellia()
group=CASCADE
waves()
group=BODY
dress()
lap()
sleeves()
shoes()
dragon_tail()
export()
