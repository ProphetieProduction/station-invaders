from .kit import *

def build():
    for z in (4,8):
        b = Batch(WALK,"Concourse_"+str(z))
        def run(a,t,side,rail=True):
            d = V((*t,z))-V((*a,z))
            along = d.normalized()
            norm = Z.cross(along)*side
            rail_offset = .512 if a[1]==5.85 else .65
            start = V((*a,z))
            mid = start+d*.5
            q = rot(math.atan2(d.y,d.x),3,'Z')
            b.box(G,mid-Z*.15,(d.length,1.4,.25),q=q)
            collider('Bridge',mid-Z*.1375,(d.length,1.4,.275),q)
            steps = math.ceil(d.length/1.5)
            for j in range(steps):
                p = start+d*((j+.5)/steps)
                b.box(S,p-Z*.028,(d.length/steps-.014,1.392,.056),q=q,style="panel")
                edge = p+norm*.696
                b.box(I,edge-Z*.17,(d.length/steps-.035,.075,.195),q=q,style="panel")
                b.box(G,edge-Z*.17,(.27,.088,.076),q=q)
                b.box(D,edge-Z*.17,(.202,.091,.043),q=q)
                if j%2==0:
                    b.box(E,edge-Z*.278,(.72,.115,.032),q=q,style="white")
                if rail:
                    post = start+norm*rail_offset+d*(j/steps)
                    b.box(S,post+Z*.45,(.052,.052,.9))
                    b.box(G,post+Z*.1,(.093,.085,.2))
            if rail:
                for h,r in ((.13,.017),(.54,.021),(.973,.027)):
                    p = start+norm*rail_offset+Z*h
                    b.pipe(S,[p,p+d],r)
                    collider("Rail",p+d/2,(d.length,2*r,2*r),q)
            for j in range(1,int(d.length//3)+1):
                p = start+along*(3*j-.25)
                b.box(G,p-Z*.202,(.14,1.62,.27),q=q)
                if abs(p.y)>.9:
                    b.beam(S,p-Z*.36+norm*.43,p-Z*1.08-norm*.85,.095)
        run((-11.6,-5.85),(11.6,-5.85),1)
        run((-10.18,-5.15),(-10.18,5.15),-1)
        run((10.18,-5.15),(10.18,5.15),1)
        if z==4:
            run((-11.6,5.85),(11.6,5.85),-1)
            b.box(S,(2,5.2,4.865),(.97,.21,.07),col="RailRest")
            b.box(S,(-9.52,2,3.965),(1.12,.8,.07),col="BridgeRest")
        else:
            run((-11.6,5.85),(-8.67,5.85),-1)
            run((8.67,5.85),(11.6,5.85),-1)
            run((6,-5.15),(6,-1.2),-1)
            run((-9.48,1.65),(-6.57,1.65),1,False)
            b.box(S,(-8,.61,7.71),(3,.87,.18),col="Cradle")
            b.box(G,(0,0,8.099),(.36,13.8,.202),col="Crossing")
            for x in (-.22,.22):
                b.box(S,(x,0,8.08),(.1,13.8,.22))
            for y in (-3.7,-1.8,0,1.8,3.7):
                b.box(D,(0,y,8.032),(.61,.24,.31))
