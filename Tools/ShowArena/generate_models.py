"""Generate standalone, Y-up OBJ source meshes for Show Arena."""
from math import sin, cos, pi, sqrt
from pathlib import Path

OUT = Path(__file__).resolve().parents[2] / "Assets/ShowArena/Models"
COLORS = {
    "midnight": "25253C", "red": "DA384E", "ivory": "FFF0D8",
    "skin": "F4AF80", "hair": "493044", "steel": "65738B",
    "guard": "393549", "visor": "293B60", "cyan": "65DDFF",
    "gold": "F0B45F", "slate": "65576D", "warm": "746578",
    "light": "827485", "wall": "393249", "purple": "634E80",
    "trim": "A47B81", "spark": "FFAD35", "dust": "C99D83",
}

def add(a, b): return tuple(x+y for x, y in zip(a, b))
def sub(a, b): return tuple(x-y for x, y in zip(a, b))
def mul(a, t): return tuple(x*t for x in a)
def cross(a, b):
    return (a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0])
def norm(a): return mul(a, 1/sqrt(sum(x*x for x in a)))

class Mesh:
    def __init__(self, name):
        self.lines = ["# Show Arena | Y up", "mtllib ShowArena.mtl", "o "+name]
        self.n = 0
    def mat(self, name): self.lines.append("usemtl "+name)
    def face(self, points):
        for p in points:
            self.lines.append("v %.5f %.5f %.5f" % p)
        self.lines.append("f "+" ".join(str(i) for i in range(self.n+1, self.n+len(points)+1)))
        self.n += len(points)
    def ball(self, c, r, sides=10, rows=6):
        def p(u,v):
            return add(c,(r[0]*cos(v)*cos(u),r[1]*sin(v),r[2]*cos(v)*sin(u)))
        for j in range(rows):
            v0, v1 = -pi/2+pi*j/rows, -pi/2+pi*(j+1)/rows
            for i in range(sides):
                u0,u1 = 2*pi*i/sides,2*pi*(i+1)/sides
                self.face([p(u0,v0),p(u0,v1),p(u1,v1),p(u1,v0)])
    def block(self, c, s):
        pts=[add(c,(x*s[0]/2,y*s[1]/2,z*s[2]/2))
             for x,y,z in [(-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),
                           (-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)]]
        for f in [(0,3,2,1),(4,5,6,7),(0,4,7,3),(1,2,6,5),(3,7,6,2),(0,1,5,4)]:
            self.face([pts[i] for i in f])
    def limb(self, a, b, r):
        axis=norm(sub(b,a))
        u=norm(cross(axis,(0,0,1) if abs(axis[2])<.9 else (1,0,0)))
        v=cross(axis,u)
        def p(c,t): return add(c,add(mul(u,r*cos(t)),mul(v,r*sin(t))))
        for i in range(10):
            t,s=2*pi*i/10,2*pi*(i+1)/10
            self.face([p(a,t),p(a,s),p(b,s),p(b,t)])
    def wedge(self, r0,r1,y,low,a,b,steps=2):
        def p(r,h,t): return (r*sin(t),h,r*cos(t))
        for i in range(steps):
            t,s=a+(b-a)*i/steps,a+(b-a)*(i+1)/steps
            self.face([p(r1,y,t),p(r1,y,s),p(r0,y,s),p(r0,y,t)])
            self.face([p(r1,y,s),p(r1,y,t),p(r1,low,t),p(r1,low,s)])
            self.face([p(r0,y,t),p(r0,y,s),p(r0,low,s),p(r0,low,t)])
    def save(self, name):
        (OUT/(name+".obj")).write_text("\n".join(self.lines)+"\n",encoding="utf-8")

def character(enemy):
    m=Mesh("ArenaGuard" if enemy else "ArenaRunner")
    for side in (-1,1):
        x=side*.2
        m.mat("midnight"); m.limb((x,.94,0),(x*1.14,.53,side*.04),.14)
        m.ball((x*1.14,.53,side*.04),(.12,.10,.12))
        m.mat("guard" if enemy else "red")
        m.limb((x*1.14,.53,side*.04),(x*1.2,.17,0),.11)
        m.mat("midnight"); m.block((x*1.2,.11,.075),(.26,.19,.43))
        m.mat("red" if enemy else "ivory"); m.block((x*1.2,.035,.075),(.27,.07,.44))
    m.mat("midnight"); m.ball((0,.94,0),(.34,.18,.20))
    m.mat("guard" if enemy else "red"); m.ball((0,1.25,0),(.385,.33,.22))
    m.block((0,1.55,0),(.43,.17,.36))
    m.mat("steel"); m.block((0,1,0),(.67,.10,.42))
    m.mat("ivory" if not enemy else "red"); m.block((0,1,.23),(.16,.12,.06))
    m.block((0,1.36,.205),(.43,.075,.055))
    for side in (-1,1):
        a=(side*.39,1.42,0); b=(side*.54,1.16,-.015); c=(side*.57,.96,.12)
        m.mat("red" if enemy else "ivory"); m.ball(a,(.135,.12,.15))
        m.mat("guard" if enemy else "red"); m.limb(a,b,.11)
        m.mat("steel"); m.limb(b,c,.09)
        m.mat("midnight"); m.ball(c,(.095,.11,.095))
    if enemy:
        m.mat("guard"); m.ball((0,1.83,0),(.33,.32,.325))
        m.mat("visor"); m.ball((0,1.84,.235),(.28,.125,.125))
        m.mat("cyan"); m.block((0,1.87,.36),(.30,.028,.02))
        m.mat("red")
        for s in (-1,1): m.ball((s*.30,1.83,0),(.06,.105,.105))
    else:
        m.mat("skin"); m.ball((0,1.82,0),(.29,.305,.27))
        for s in (-1,1): m.ball((s*.29,1.80,0),(.065,.09,.065))
        m.mat("midnight")
        for s in (-1,1): m.ball((s*.12,1.84,.245),(.04,.065,.025))
        m.mat("hair"); m.ball((0,2.02,-.06),(.325,.195,.305))
        for i in range(5):
            m.ball(((i-2)*.12,2.10+.04*cos(i*1.7),-.10),(.085,.175,.115),8,4)
        m.mat("red")
        m.face([(-.12,1.58,-.12),(.12,1.58,-.12),(.21,1.42,-.72),(-.06,1.45,-.72)])
        m.face([(-.06,1.45,-.72),(.21,1.42,-.72),(.14,1.54,-1.16),(-.11,1.57,-1.04)])
    m.save("ArenaGuard" if enemy else "ArenaRunner")

def arena():
    m=Mesh("ShowArena")
    m.mat("wall"); m.wedge(.01,24.2,-.055,-.5,0,2*pi,96)
    for row in range(8):
        for s in range(48):
            m.mat(("slate","warm","light")[(s*17+row*13+s//3)%3])
            a=(s+(row%2)*.5)*2*pi/48
            m.wedge(.14+row*3,.10+(row+1)*3,0,-.04,a+.001,a+2*pi/48-.001)
    m.mat("wall"); m.wedge(24.15,25,1.4,-.5,0,2*pi,96)
    m.mat("trim"); m.wedge(24,25.12,1.5,1.32,0,2*pi,96)
    for tier in range(4):
        r,y=25+1.2*tier,1.4+tier*.75
        m.mat("purple"); m.wedge(r,r+1.2,y,y-.8,0,2*pi,96)
        for i in range(100):
            a=2*pi*(i+.3*(tier%2))/100
            c=( (r+.62)*sin(a),y+.26,(r+.62)*cos(a))
            m.mat(("red","purple","trim")[i%3]); m.ball(c,(.18,.26,.16),5,3)
            m.mat("gold"); m.ball(add(c,(0,.27,0)),(.12,.13,.12),5,3)
    m.mat("wall"); m.wedge(29.9,30.4,5.3,3.7,0,2*pi,96)
    m.mat("trim"); m.wedge(29.8,30.5,5.38,5.2,0,2*pi,96)
    m.mat("wall"); m.block((0,5.8,-29.2),(10,4.1,.5))
    m.mat("purple"); m.block((0,5.8,-28.9),(9.5,3.6,.08))
    m.mat("gold"); m.block((0,5.55,-28.8),(1.8,.28,.05))
    for j in (-1,0,1): m.block((j*.61,6.12,-28.8),(.5,.85,.05))
    m.save("ShowArena")

def effects():
    for name,rad,width,angle,mat in [
        ("LightSweep",1.65,.34,225,"cyan"),("GroundPulse",1,.10,360,"cyan")]:
        m=Mesh(name); m.mat(mat)
        def p(r,t): return (r*sin(t),0,r*cos(t))
        for i in range(72):
            t,s=i/72,(i+1)/72
            a,b=(t-.5)*angle*pi/180,(s-.5)*angle*pi/180
            w0=width*(1 if angle==360 else sin(pi*t)**.65)
            w1=width*(1 if angle==360 else sin(pi*s)**.65)
            m.face([p(rad-w0,a),p(rad,a),p(rad,b),p(rad-w1,b)])
            m.face([p(rad,a),p(rad+w0*.22,a),p(rad+w1*.22,b),p(rad,b)])
        m.save(name)
    m=Mesh("SparkDiamond"); m.mat("spark")
    mid=[(1,0,0),(0,0,1),(-1,0,0),(0,0,-1)]
    for i in range(4):
        a,b=mid[i],mid[(i+1)%4]
        m.face([(0,1,0),a,b]); m.face([(0,-1,0),b,a])
    m.save("SparkDiamond")
    m=Mesh("DustPuff"); m.mat("dust"); m.ball((0,0,0),(1,.65,1),9,5); m.save("DustPuff")

if __name__ == "__main__":
    OUT.mkdir(parents=True,exist_ok=True)
    lines=["# Show Arena palette"]
    for name,h in COLORS.items():
        rgb=[int(h[i:i+2],16)/255 for i in (0,2,4)]
        lines.extend(["newmtl "+name,"Kd %.5f %.5f %.5f" % tuple(rgb),"Ka 0.1 0.1 0.1",""])
    (OUT/"ShowArena.mtl").write_text("\n".join(lines),encoding="utf-8")
    character(False); character(True); arena(); effects()
