# Venus cloud skybox generator (T-000824, revision after refusal).
# Usage: python generate_venus_skybox.py 2048 VenusClouds_Equirect_2048.png
# Needs numpy, Pillow, scipy, numba.
# Lower hemisphere: ray-marched heightfield of a cumulus deck seen from above
# (domain-warped worley domes), coloured from the surface height: cream and gold
# rounded tops, copper and dark amber hollows, light distance haze.
# Upper hemisphere: isotropic cloud ceiling on a plane seen from below, which
# perspective compresses into layered golden bands toward the horizon.
# A thin bright haze band softens the horizon.
import sys
OUT = sys.argv[2] if len(sys.argv) > 2 else "VenusClouds_Equirect_2048.png"
import numpy as np, sys, time
from numba import njit, prange
from PIL import Image
from scipy.ndimage import gaussian_filter

@njit(cache=False)
def hash2(ix, iz, seed):
    h = (ix * 374761393 + iz * 668265263 + seed * 1442695041) & 0xFFFFFFFF
    h = ((h ^ (h >> 13)) * 1274126177) & 0xFFFFFFFF
    h = h ^ (h >> 16)
    return (h & 0xFFFFFF) / 16777215.0

@njit(cache=False)
def vnoise(x, z, seed):
    ix = np.floor(x); iz = np.floor(z)
    fx = x - ix; fz = z - iz
    fx = fx*fx*(3-2*fx); fz = fz*fz*(3-2*fz)
    i = np.int64(ix); j = np.int64(iz)
    a = hash2(i, j, seed); b = hash2(i+1, j, seed)
    c = hash2(i, j+1, seed); d = hash2(i+1, j+1, seed)
    return (a*(1-fx)+b*fx)*(1-fz) + (c*(1-fx)+d*fx)*fz

@njit(cache=False)
def fbm(x, z, seed, oct):
    t = 0.0; amp = 1.0; norm = 0.0; f = 1.0
    for o in range(oct):
        t += amp * vnoise(x*f, z*f, seed + o*17)
        norm += amp; amp *= 0.5; f *= 2.03
    return t / norm

@njit(cache=False)
def billow(x, z, seed, oct):
    t = 0.0; amp = 1.0; norm = 0.0; f = 1.0
    for o in range(oct):
        n = vnoise(x*f, z*f, seed + o*17)
        t += amp * (1.0 - abs(2.0*n - 1.0))
        norm += amp; amp *= 0.55; f *= 2.07
    return t / norm

# Worley F1
@njit(cache=False)
def worley(x, z, seed):
    ix = np.int64(np.floor(x)); iz = np.int64(np.floor(z))
    fx = x - np.floor(x); fz = z - np.floor(z)
    f1 = 9.0
    for dx in range(-1, 2):
        for dz in range(-1, 2):
            cx = ix + dx; cz = iz + dz
            px = dx + hash2(cx, cz, seed)
            pz = dz + hash2(cx, cz, seed + 1)
            d = np.sqrt((px-fx)**2 + (pz-fz)**2)
            if d < f1: f1 = d
    return f1

@njit(cache=False)
def height(x, z):
    x = x*0.78
    z = z*0.78
    # domain warp
    wx = (fbm(x*0.35, z*0.35, 11, 3) - 0.5) * 1.6
    wz = (fbm(x*0.35, z*0.35, 29, 3) - 0.5) * 1.6
    X = x + wx; Z = z + wz
    # large masses
    mass = fbm(X*0.18, Z*0.18, 101, 4)
    # cauliflower: inverted worley at several scales, modulated
    w1 = 1.0 - min(worley(X*0.55, Z*0.55, 3) / 0.9, 1.0)
    w2 = 1.0 - min(worley(X*1.3, Z*1.3, 9) / 0.9, 1.0)
    w3 = 1.0 - min(worley(X*3.0, Z*3.0, 15) / 0.9, 1.0)
    w4 = 1.0 - min(worley(X*6.5, Z*6.5, 21) / 0.9, 1.0)
    w5 = 1.0 - min(worley(X*13.0, Z*13.0, 27) / 0.9, 1.0)
    def dome(w):
        return w*w*(3-2*w)
    puffs = 0.40*dome(w1) + 0.27*dome(w2)*dome(w1)**0.3 + 0.17*dome(w3)*dome(w2)**0.3 + 0.10*dome(w4) + 0.06*dome(w5)
    b = billow(X*2.2, Z*2.2, 57, 4)
    h = 1.1*puffs + 0.6*(mass-0.5) + 0.15*(b-0.5)
    return h

@njit(cache=False)
def normal(x, z, e):
    hx = height(x+e, z) - height(x-e, z)
    hz = height(x, z+e) - height(x, z-e)
    nx = -hx/(2*e); nz = -hz/(2*e)
    l = np.sqrt(nx*nx + 1 + nz*nz)
    return nx/l, 1.0/l, nz/l

@njit(parallel=True, cache=False)
def render(W, out, cam_h, Lx, Ly, Lz, ceil_h):
    H = W // 2
    for j in prange(H):
        lat = (0.5 - (j + 0.5) / H) * np.pi
        for i in range(W):
            lon = ((i + 0.5) / W * 2 - 1) * np.pi
            dx = np.cos(lat)*np.sin(lon); dz = np.cos(lat)*np.cos(lon); dy = np.sin(lat)
            # march
            hit = False
            if dy < -1e-4:
                t = 0.02
                prev_t = t
                # exponential steps
                for s in range(900):
                    px = dx*t; py = cam_h + dy*t; pz = dz*t
                    h = height(px, pz)
                    if py < h:
                        # bisect
                        a = prev_t; b = t
                        for k in range(8):
                            m = 0.5*(a+b)
                            if cam_h + dy*m < height(dx*m, dz*m): b = m
                            else: a = m
                        t = b
                        hit = True
                        break
                    prev_t = t
                    t += max(0.015, t*0.012)
                    if t > 600.0: break
            if hit:
                px = dx*t; pz = dz*t; py = cam_h + dy*t
                e = max(0.01, t*0.0015)
                nx, ny, nz = normal(px, pz, e)
                ndl = nx*Lx + ny*Ly + nz*Lz
                # shadow march toward light
                sh = 1.0
                st = 0.05
                for s in range(40):
                    qx = px + Lx*st; qy = py + Ly*st; qz = pz + Lz*st
                    hq = height(qx, qz)
                    if hq > qy + 0.01:
                        sh = 0.0; break
                    st += max(0.06, st*0.15)
                    if st > 30: break
                # ambient occlusion: height vs neighbours
                ao = 0.0
                for (ox, oz, rad) in ((1.0,0.0,0.6),( -1.0,0.0,0.6),(0.0,1.0,0.6),(0.0,-1.0,0.6),(0.7,0.7,1.6),(-0.7,-0.7,1.6),(0.7,-0.7,1.6),(-0.7,0.7,1.6)):
                    dh = height(px+ox*rad, pz+oz*rad) - py
                    if dh > 0: ao += min(dh/rad, 1.5)
                ao = np.exp(-ao*0.35)
                diff = max(ndl, 0.0)
                lit = 0.22*ao + 0.78*diff*sh*ao + 0.10*diff*(1.0-sh)
                # height tint: tops brighter
                out[j, i, 0] = lit
                out[j, i, 1] = py
                out[j, i, 2] = t
            elif dy > 1e-4:
                t = 0.02
                prev_t = t
                for s in range(900):
                    px = dx*t; py = cam_h + dy*t; pz = dz*t
                    # ceiling surface: underside, height variation
                    hc = ceil_h - 0.25*height(px*0.55 + 40.0, pz*1.6 - 25.0)
                    if py > hc:
                        a = prev_t; b = t
                        for k in range(8):
                            m = 0.5*(a+b)
                            hcm = ceil_h - 0.25*height(dx*m*0.55 + 40.0, dz*m*1.6 - 25.0)
                            if cam_h + dy*m > hcm: b = m
                            else: a = m
                        t = b
                        hit = True
                        break
                    prev_t = t
                    t += max(0.015, t*0.012)
                    if t > 600.0: break
                if hit:
                    px = dx*t; pz = dz*t
                    out[j, i, 0] = 2.0
                    out[j, i, 1] = height(px*0.55 + 40.0, pz*1.6 - 25.0)
                    out[j, i, 2] = t
                else:
                    out[j, i, 0] = -1.0
                    out[j, i, 1] = dy
                    out[j, i, 2] = 0.0
            else:
                out[j, i, 0] = -1.0
                out[j, i, 1] = dy
                out[j, i, 2] = 0.0


@njit(parallel=True)
def ceiling_field(W, out, cam_h, ceil_h, sc):
    H = W // 2
    for j in prange(H):
        lat = (0.5 - (j + 0.5) / H) * np.pi
        for i in range(W):
            lon = ((i + 0.5) / W * 2 - 1) * np.pi
            dx = np.cos(lat) * np.sin(lon); dz = np.cos(lat) * np.cos(lon); dy = np.sin(lat)
            if dy <= 1e-4:
                out[j, i] = 0.0
                continue
            t = (ceil_h - cam_h) / dy
            out[j, i] = height(dx * t * sc + 40.0, dz * t * sc - 25.0)


if __name__ == "__main__":
    W = int(sys.argv[1]) if len(sys.argv) > 1 else 2048
    buf = np.zeros((W//2, W, 3), np.float32)
    L = np.array([-0.6, 0.55, -0.35]); L /= np.linalg.norm(L)
    render(W, buf, 3.0, L[0], L[1], L[2], 7.0)

    b = buf
    hit = (b[...,0] >= 0)
    hgt = np.where(hit, b[...,1], 0)
    dist = b[...,2]
    H, W = hgt.shape
    def wb(a, s):
        pad = int(s*4)+1
        p = np.concatenate([a[:, -pad:], a, a[:, :pad]], 1)
        p = gaussian_filter(p, s, mode='nearest')
        return p[:, pad:-pad]
    # Lower deck coloured from the surface height itself: rounded cumulus tops
    # come out cream and gold, the hollows between them copper and dark amber.
    lower = (b[...,0] >= 0) & (b[...,0] < 1.5)
    hlo, hhi = np.percentile(hgt[lower], 1), np.percentile(hgt[lower], 99)
    hv = np.clip((wb(hgt, 1.0) - hlo) / (hhi - hlo), 0, 1)
    def ramp(v, cols, stops):
        out = np.zeros(v.shape+(3,), np.float32)
        for k in range(len(stops)-1):
            m = (v >= stops[k]) & ((v <= stops[k+1]) if k==len(stops)-2 else (v < stops[k+1]))
            u = ((v-stops[k])/(stops[k+1]-stops[k]))[m][:,None]
            out[m] = cols[k]*(1-u)+cols[k+1]*u
        return out
    shadow = np.array([0.33, 0.18, 0.08])
    copper = np.array([0.58, 0.34, 0.14])
    amber  = np.array([0.82, 0.58, 0.28])
    gold   = np.array([0.96, 0.82, 0.55])
    cream  = np.array([1.00, 0.96, 0.84])
    col = ramp(hv, [shadow, copper, amber, gold, cream], [0, .25, .5, .75, 1])
    lat = (0.5 - (np.arange(H)+0.5)/H) * np.pi
    dy = np.sin(lat)[:,None]*np.ones((1,W))
    haze_col = np.array([0.98, 0.87, 0.66])
    hz = 1 - np.exp(-np.clip(dist,0,None)/110.0)
    hz = np.clip(hz, 0, 1)*0.40
    col = col*(1-hz[...,None]) + haze_col*hz[...,None]
    upper = b[...,0] > 1.5
    # Upper hemisphere: isotropic cloud ceiling seen from below on a plane.
    # Perspective compresses it into layered golden bands toward the horizon.
    ch = np.zeros((H, W), np.float32)
    ceiling_field(W, ch, 3.0, 7.0, 0.22)
    def wb2(a, sx, sy):
        pad = int(sx*4)+1
        p = np.concatenate([a[:, -pad:], a, a[:, :pad]], 1)
        p = gaussian_filter(p, (sy, sx), mode='nearest')
        return p[:, pad:-pad]
    cs = wb2(ch, 2.0, 1.0)
    cgx = (np.roll(cs,-2,1)-np.roll(cs,2,1))*0.25
    cgy = (np.roll(cs,-1,0)-np.roll(cs,1,0))*0.5
    csh = -(cgx*-0.5 + cgy*-0.85)
    csh = csh/(np.percentile(np.abs(csh[upper]),96)+1e-6)
    clo, chi = np.percentile(ch[upper], 3), np.percentile(ch[upper], 97)
    chv = np.clip((cs-clo)/(chi-clo), 0, 1)
    cloc = cs - wb2(cs, 10, 5)
    cloc = cloc/(np.percentile(np.abs(cloc[upper]),95)+1e-6)
    cval = 0.42*chv + 0.30*(np.clip(csh,-1,1)*0.5+0.5) + 0.28*(np.clip(cloc,-1,1)*0.5+0.5)
    cval = np.clip(cval, 0, 1)
    ucol = ramp(cval, [np.array([0.55,0.34,0.15]), np.array([0.78,0.55,0.27]), np.array([0.93,0.76,0.46]), np.array([1.0,0.92,0.72]), np.array([1.0,0.98,0.90])], [0, .28, .55, .8, 1])
    uhaze = np.clip(1 - dy/0.25, 0, 1)**1.5*0.45
    ucol = ucol*(1-uhaze[...,None]) + np.array([1.0,0.90,0.70])*uhaze[...,None]
    col = np.where(upper[...,None], ucol, col)
    sky = np.array([0.99, 0.92, 0.78])
    col = np.where(hit[...,None], col, sky)
    band = np.exp(-(dy/0.045)**2)
    hzc = np.array([0.99, 0.90, 0.72])
    col = col*(1-0.82*band[...,None]) + hzc*0.82*band[...,None]
    Image.fromarray((np.clip(col,0,1)*255+0.5).astype(np.uint8)).save(OUT)
    pitch_for_bay(OUT)


# --- Revision after the second refusal (T-000824) -----------------------------
# The bay camera Cam_Baie_CommeRef07 looks slightly down (about -9 deg) with a
# 58 deg vertical field: through the opening it sees elevations from about
# -38 to +20 deg, so the upper part of the bay showed the banded ceiling above
# the horizon. The panorama is therefore pitched so that the cumulus deck rises
# into the whole bay: every direction is rotated by BAY_PITCH_DEG around the
# horizontal axis perpendicular to the bay view (right vector of
# Cam_Baie_CommeRef07). The pitch is baked into the texture, so the shader and
# the material stay unchanged (rotation 0).
BAY_PITCH_DEG = -34.0
BAY_PITCH_AXIS = (-0.85749293, 0.0, 0.51449576)

def pitch_for_bay(path, angle_deg=BAY_PITCH_DEG, axis=BAY_PITCH_AXIS):
    img = np.asarray(Image.open(path).convert("RGB")).astype(np.float32)
    Hs, Ws = img.shape[:2]
    j, i = np.meshgrid(np.arange(Hs) + 0.5, np.arange(Ws) + 0.5, indexing="ij")
    lat = (0.5 - j / Hs) * np.pi
    lon = (i / Ws * 2 - 1) * np.pi
    v = np.stack([np.cos(lat) * np.sin(lon), np.sin(lat), np.cos(lat) * np.cos(lon)], -1)
    k = np.array(axis, np.float64); k /= np.linalg.norm(k)
    t = np.radians(angle_deg); c = np.cos(t); s = np.sin(t)
    v = v * c + np.cross(k, v) * s + k * (v @ k)[..., None] * (1 - c)
    x = (np.arctan2(v[..., 0], v[..., 2]) / (2 * np.pi) + 0.5) * Ws - 0.5
    y = (0.5 - np.arcsin(np.clip(v[..., 1], -1, 1)) / np.pi) * Hs - 0.5
    x0 = np.floor(x).astype(int); y0 = np.floor(y).astype(int)
    fx = (x - x0)[..., None]; fy = (y - y0)[..., None]
    y0c = np.clip(y0, 0, Hs - 1); y1c = np.clip(y0 + 1, 0, Hs - 1)
    x0m = x0 % Ws; x1m = (x0 + 1) % Ws
    out = (img[y0c, x0m] * (1 - fx) + img[y0c, x1m] * fx) * (1 - fy) + (img[y1c, x0m] * (1 - fx) + img[y1c, x1m] * fx) * fy
    Image.fromarray((np.clip(out, 0, 255) + 0.5).astype(np.uint8)).save(path)
