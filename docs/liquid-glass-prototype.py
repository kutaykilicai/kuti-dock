# Liquid Glass prototype (reference for C# KutiDock.Core.LiquidGlass)
import numpy as np
from PIL import Image, ImageFilter

def sd_round_box(px, py, w, h, r):
    # centre-origin rounded box SDF (negative inside)
    qx = np.abs(px - w/2) - (w/2 - r); qy = np.abs(py - h/2) - (h/2 - r)
    ox = np.maximum(qx, 0); oy = np.maximum(qy, 0)
    return np.hypot(ox, oy) + np.minimum(np.maximum(qx, qy), 0) - r

def lens_map(w, h, r, bezel, strength):
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float64) + 0.5
    d = sd_round_box(xx, yy, w, h, r)
    e = 0.5
    gx = (sd_round_box(xx+e, yy, w, h, r) - sd_round_box(xx-e, yy, w, h, r))
    gy = (sd_round_box(xx, yy+e, w, h, r) - sd_round_box(xx, yy-e, w, h, r))
    n = np.hypot(gx, gy) + 1e-9; nx, ny = gx/n, gy/n          # outward normal
    dist = np.clip(-d, 0, None)                                # depth from rim
    x = np.clip(dist / bezel, 0, 1)
    # convex squircle bezel profile; displacement ~ (1-h(x)) -> strongest at rim
    hgt = (1 - (1 - x)**4) ** 0.25
    disp = strength * bezel * (1 - hgt)
    # magnify like a water drop: sample *inward* (toward centre)
    dx, dy = -nx*disp, -ny*disp
    cover = np.clip(0.5 - d, 0, 1)
    return dict(dx=dx, dy=dy, nx=nx, ny=ny, dist=dist, x=x, cover=cover)

def box_blur(img, rad):
    if rad <= 0: return img
    k = 2*rad+1
    c = np.cumsum(np.pad(img, ((0,0),(rad+1,rad),(0,0)), mode='edge'), axis=1)
    img = (c[:, k:] - c[:, :-k]) / k
    c = np.cumsum(np.pad(img, ((rad+1,rad),(0,0),(0,0)), mode='edge'), axis=0)
    return (c[k:] - c[:-k]) / k

def bilinear(img, sx, sy):
    H, W = img.shape[:2]
    sx = np.clip(sx, 0, W-1.001); sy = np.clip(sy, 0, H-1.001)
    x0 = sx.astype(int); y0 = sy.astype(int); fx = (sx-x0)[...,None]; fy = (sy-y0)[...,None]
    a = img[y0, x0]; b = img[y0, x0+1]; c = img[y0+1, x0]; d = img[y0+1, x0+1]
    return (a*(1-fx)+b*fx)*(1-fy) + (c*(1-fx)+d*fx)*fy

P = dict(bezel_frac=0.42, strength=0.55, blur=2, chroma=0.10, sat=1.45,
         rim=0.55, rim_back=0.30, glow=0.10, haze_dark=0.07, dim_bright=0.22)

def render(bg, ox, oy, w, h, r, p=P):
    """bg: float RGB 0..1 (captured screen incl. margin), plate top-left at (ox,oy)."""
    m = lens_map(w, h, r, p['bezel_frac']*h, p['strength'])
    src = box_blur(box_blur(bg, p['blur']), p['blur'])
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float64)
    out = np.zeros((h, w, 3))
    for ch, k in ((0, 1+p['chroma']), (1, 1.0), (2, 1-p['chroma'])):
        s = bilinear(src, ox+xx+m['dx']*k, oy+yy+m['dy']*k)
        out[..., ch] = s[..., ch]
    # saturation
    L = (out @ np.array([0.2126, 0.7152, 0.0722]))[..., None]
    out = np.clip(L + (out - L)*p['sat'], 0, 1)
    # adaptive haze: lift dark backdrops a little, dim bright ones
    mean = float(L.mean())
    out = out*(1-p['haze_dark']*(1-mean)) + p['haze_dark']*(1-mean)
    dim = p['dim_bright']*max(0.0, (mean-0.45)/0.55)
    out = out*(1-dim)
    # specular: thin rim strongest top-left, weaker bottom-right, + soft inner glow
    lx, ly = -0.6, -0.8
    facing = np.clip(m['nx']*lx + m['ny']*ly, 0, 1)
    back = np.clip(-(m['nx']*lx + m['ny']*ly), 0, 1)
    crisp = np.exp(-m['dist']/0.9)
    soft = (1-m['x'])**3
    spec = crisp*(p['rim']*(0.25+0.75*facing**1.5) + p['rim_back']*back**1.5) + p['glow']*soft*(0.4+0.6*facing)
    spec = np.clip(spec, 0, 1)[..., None]
    out = out + (1-out)*spec
    return np.clip(out, 0, 1), m['cover']
