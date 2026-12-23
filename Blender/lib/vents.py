from .kit import *

def build():
    b = Batch(VENT,"T6_Trunk")
    # Hollow rectangular crown duct and transparent transfer run.
    for start,end,w,h,mat in [((2.595,.5,6.3),(11.55,.5,6.3),.51,.4,A),
                              ((4.56,1,11.284),(11.55,1,11.284),.64,.42,S)]:
        x0,y,z = start
        x1 = end[0]
        p = V(((x0+x1)*.5,y,z))
        length = x1-x0
        for side in (-1,1):
            b.box(mat,p+Z*side*(h*.5-.012),(length,w,.024),col="Duct")
            b.box(mat,p+Y*side*(w*.5-.012),(length,.024,h-.048),col="Duct")
            b.box(G,p+V((0,side*w*.5,-h*.5)),(length,.041,.054))
        for j in range(int(length)+1):
            a = p+X*(j-int(length)/2)
            for side in (-1,1):
                b.box(S,a+Z*side*(h*.5+.018),(.081,w+.052,.042))
                b.box(G,a+Y*side*(w*.5+.015),(.081,.038,h))
            if j%3==0:
                b.box(D,a+Y*(w*.5+.046),(.048,.029,h))
    for side in (-1,1):
        b.box(S,(11.43,.76+side*.341,8.796),(.677,.043,5.263),col="Riser")
        b.box(G,(11.43+side*.317,.76,8.796),(.044,.639,5.263),col="Riser")
    for i in range(7):
        b.box(S,(11.045,.76,6.382+i*.797),(.097,.815,.116))
    for j in range(2):
        # Two parallel channels in the service cabinet. A 32 mm undercut offers a shortcut.
        x = 9.19+j*.684
        b.box(S,(x,1.738,.026),(.68,1.31,.052),col="Track")
        for side in (-1,1):
            b.box(G,(x+.308*side,1.738,.316),(.06,1.31,.571),col="Jamb")
        b.box(G,(x,1.738,.628),(.681,1.31,.063),col="Cover")
        b.box(S,(x,1.738,.332),(.55,.057,.496),style="panel",col="Shutter")
        for k in range(6):
            b.box(G,(x,1.7,.181+.055*k),(.372,.032,.024))
        b.box(D,(x,1.693,.129),(.529,.069,.057))
    b.box(S,(9,1,11.043),(.726,.72,.061),col="Grille")
    for k in range(10):
        b.box(R,(8.749+.055*k,1,11.0115),(.028,.625,.023))
    for y in (-1,1):
        b.pipe(G,[(11.701,2.94*y,2.9),(11.701,2.94*y,6.981),(11.57,1.175*y,9.618),
                  (11.5,y,11.409)],.108,10)
        for i in range(4):
            b.cyl(D,(11.701,2.94*y,3.263+i),.139,.103,Z,10)
