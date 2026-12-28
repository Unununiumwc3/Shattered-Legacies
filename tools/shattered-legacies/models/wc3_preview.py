#!/usr/bin/env python3
"""wc3_preview - check a converted classic model and render a contact sheet (PNG) of it.

    python wc3_preview.py OUT/Model.mdx -o preview.png [--anim "Stand 1" "Attack 1" Death]

Textures are read from the folder of the model. Exits non-zero if the file is malformed or a custom texture is absent.
"""
import argparse, io, struct, sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
W={b'KGTR':3,b'KGRT':4,b'KGSC':3,b'KGAO':1,b'KMTA':1,b'KATV':1}
I=lambda b,o:struct.unpack_from('<I',b,o)[0]
class M:pass
def load(p):
    d=Path(p).read_bytes();assert d[:4]==b'MDLX';o=4;m=M();c={}
    while o<len(d):c[d[o:o+4]]=d[o+8:o+8+I(d,o+4)];o+=8+I(d,o+4)
    assert o==len(d);m.c=c;m.v=I(c[b'VERS'],0);m.nodes={}
    m.piv=np.frombuffer(c[b'PIVT'],'<f4').reshape(-1,3)
    for k in (b'BONE',b'LITE',b'HELP',b'ATCH',b'PREM',b'PRE2',b'CORN',b'RIBB',b'EVTS',b'CLID'):
        b=c.get(k,b'');o=0
        while o<len(b):
            s=o
            if k in(b'LITE',b'ATCH',b'PREM',b'PRE2',b'CORN',b'RIBB'):end=o+I(b,o);s=o+4
            ne=s+I(b,s)
            if k==b'BONE':end=ne+8
            if k==b'HELP':end=ne
            if k==b'EVTS':end=ne+12+4*I(b,ne+4)
            if k==b'CLID':end=ne+4+[24,28,16,28][I(b,ne)]
            n=M();n.k=k;n.name=b[s+4:s+84].split(b'\0')[0].decode('latin1');n.id,n.par,n.fl=struct.unpack_from('<III',b,s+84);n.tr={}
            q=s+96
            while q<ne:
                t=b[q:q+4];cnt,ip,gs=struct.unpack_from('<IIi',b,q+4);w=W[t];st=1+w*(3 if ip>1 else 1)
                a=np.frombuffer(b,'<f4',cnt*st,q+16).reshape(cnt,st);f=np.frombuffer(b,'<i4',cnt*st,q+16).reshape(cnt,st)[:,0]
                n.tr[t]=(f,a[:,1:1+w],ip,gs);q+=16+4*cnt*st
            assert q==ne and n.id not in m.nodes;m.nodes[n.id]=n;o=end
        assert o==len(b),k
    b=c[b'SEQS'];m.seq=[(b[i:i+80].split(b'\0')[0].decode('latin1'),I(b,i+80),I(b,i+84)) for i in range(0,len(b),132)]
    b=c[b'TEXS'];m.tex=[(I(b,i),b[i+4:i+264].split(b'\0')[0].decode('latin1')) for i in range(0,len(b),268)]
    m.mat=[];b=c[b'MTLS'];o=0
    while o<len(b):
        q=o+12+(80 if m.v>=900 else 0);assert b[q:q+4]==b'LAYS';n=I(b,q+4);q+=8;L=[]
        for _ in range(n):
            f,sh,t,ta,co,al=struct.unpack_from('<IIIiIf',b,q+4);vis=None;z=q+(28 if m.v==800 else 52)
            if z<q+I(b,q) and b[z:z+4]==b'KMTA':
                cn=I(b,z+4);assert I(b,z+8)<2;a=np.frombuffer(b,'<f4',cn*2,z+16).reshape(-1,2);vis=(np.frombuffer(b,'<i4',cn*2,z+16).reshape(-1,2)[:,0],a[:,1])
            L.append((f,sh,t,ta,co,vis));q+=I(b,q)
        assert q==o+I(b,o);m.mat.append(L);o=q
    m.ga={};b=c.get(b'GEOA',b'');o=0
    while o<len(b):
        a=struct.unpack_from('<f',b,o+4)[0];vis=None
        if I(b,o)>28 and b[o+28:o+32]==b'KGAO':
            cn=I(b,o+32);x=np.frombuffer(b,'<f4',cn*2,o+44).reshape(-1,2);vis=(np.frombuffer(b,'<i4',cn*2,o+44).reshape(-1,2)[:,0],x[:,1])
        m.ga[I(b,o+24)]=vis;o+=I(b,o)
    m.g=[];b=c[b'GEOS'];o=0
    while o<len(b):
        end=o+I(b,o);q=o+4;g=M();r={}
        for t,dt,w in((b'VRTX','<f4',12),(b'NRMS','<f4',12),(b'PTYP','<u4',4),(b'PCNT','<u4',4),(b'PVTX','<u2',2),(b'GNDX','u1',1),(b'MTGC','<u4',4),(b'MATS','<u4',4)):
            assert b[q:q+4]==t;n=I(b,q+4);r[t]=np.frombuffer(b[q+8:q+8+n*w],dt);q+=8+n*w
        g.p=r[b'VRTX'].reshape(-1,3);g.n=r[b'NRMS'].reshape(-1,3);g.t=r[b'PVTX'].reshape(-1,3).astype(int);g.mat=I(b,q);q+=12
        if m.v>=900:q+=84
        q+=28;ns=I(b,q);q+=4+28*ns
        g.skin=None
        if b[q:q+4]==b'TANG':q+=8+16*I(b,q+4)
        if b[q:q+4]==b'SKIN':n=I(b,q+4);g.skin=np.frombuffer(b[q+8:q+8+n],'u1').reshape(-1,8);q+=8+n
        assert b[q:q+4]==b'UVAS';nu=I(b,q+4);q+=8;g.uv=[]
        for _ in range(nu):assert b[q:q+4]==b'UVBS';n=I(b,q+4);assert n==len(g.p);g.uv.append(np.frombuffer(b[q+8:q+8+8*n],'<f4').reshape(-1,2));q+=8+8*n
        assert q==end;o=end;assert g.t.max()<len(g.p)
        g.gn=r[b'GNDX'];e=np.cumsum(r[b'MTGC']);g.gr=[r[b'MATS'][x-c_:x].astype(int) for x,c_ in zip(e,r[b'MTGC'])];assert g.skin is not None or g.gn.max()<len(g.gr)
        for x in g.gr:
            for y in x:assert y in m.nodes
        assert g.mat<len(m.mat);m.g.append(g)
    for L in m.mat:
        for l in L:assert l[2]<len(m.tex)
    assert len(m.piv)>max(m.nodes)
    for n in m.nodes.values():assert n.par==0xffffffff or n.par in m.nodes
    if m.v==800:
        ids=[i for i in m.nodes];assert ids==list(range(len(ids)))and len(m.piv)==len(ids)
        assert not {b'BPOS',b'FAFX',b'CORN'}&set(c)
        s=[x[1] for x in m.seq];assert s==sorted(s)
    return m
def samp(tr,t,seq,dflt):
    f,v,ip,gs=tr
    if gs!=-1:return v[0]
    k=np.where((f>=seq[1])&(f<=seq[2]))[0]
    if not len(k):return dflt
    f=f[k];v=v[k]
    if t<=f[0]:return v[0]
    if t>=f[-1]:return v[-1]
    i=np.searchsorted(f,t,'right')-1
    if ip==0:return v[i]
    u=(t-f[i])/(f[i+1]-f[i]);a,b=v[i].astype(float),v[i+1].astype(float)
    if len(a)==4:
        if a@b<0:b=-b
        r=a+(b-a)*u;l=np.linalg.norm(r);return r/l if l>1e-6 else np.array([0,0,0,1.])
    return a+(b-a)*u
def pose(m,t,seq):
    out={}
    def go(i):
        if i in out:return out[i]
        n=m.nodes[i];T=samp(n.tr[b'KGTR'],t,seq,np.zeros(3)) if b'KGTR' in n.tr else np.zeros(3)
        q=samp(n.tr[b'KGRT'],t,seq,np.array([0,0,0,1.])) if b'KGRT' in n.tr else np.array([0,0,0,1.])
        S=samp(n.tr[b'KGSC'],t,seq,np.ones(3)) if b'KGSC' in n.tr else np.ones(3)
        x,y,z,w=q;R=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
        A=np.eye(4);A[:3,:3]=R*S;p=m.piv[i];A[:3,3]=p+T-A[:3,:3]@p
        out[i]=(go(n.par)@A) if n.par!=0xffffffff else A;return out[i]
    for i in m.nodes:go(i)
    return out
def skin(m,g,P):
    if g.skin is not None:
        A=np.zeros((256,4,4))
        for i in m.nodes:A[i]=P[i] if i<256 else 0
        B=(A[g.skin[:,:4]]*(g.skin[:,4:,None,None]/255.)).sum(1)
    else:B=np.array([np.mean([P[i] for i in x],0) for x in g.gr])[g.gn]
    v=np.einsum('nij,nj->ni',B[:,:3,:3],g.p)+B[:,:3,3];n=np.einsum('nij,nj->ni',B[:,:3,:3],g.n);return v,n/np.maximum(np.linalg.norm(n,axis=1),1e-9)[:,None]
def visible(m,i,g,t,seq):
    for v in ([m.ga.get(i)]+([l[5] for l in m.mat[g.mat][:1]])):
        if v is not None:
            x=samp((v[0],v[1][:,None],1,-1),t,seq,np.ones(1))
            if x[0]<.5:return False
    return True
def blp(p):
    d=Path(p).read_bytes();assert d[:4]==b'BLP1';comp,ab,w,h,_,mm=struct.unpack_from('<6I',d,4);assert comp in (0,1)
    off=struct.unpack_from('<16I',d,28);sz=struct.unpack_from('<16I',d,92)
    if comp==0:
        hsz=struct.unpack_from('<I',d,156)[0];im=Image.open(io.BytesIO(d[160:160+hsz]+d[off[0]:off[0]+sz[0]]))
        a=np.asarray(im)
        if im.mode=='CMYK':a=255-a;rgba=a[...,[2,1,0,3]]
        elif a.ndim==3 and a.shape[2]==4:rgba=a[...,[2,1,0,3]]
        else:rgba=np.dstack([a[...,[2,1,0]],np.full(a.shape[:2],255,'u1')])
        if not ab:rgba=rgba.copy();rgba[...,3]=255
        return rgba.astype(np.float32)/255
    assert mm;end=1180
    for k in range(16):
        if sz[k]:assert off[k]==end and sz[k]==max(1,w>>k)*max(1,h>>k)*(2 if ab else 1);end+=sz[k]
    assert end==len(d);pal=np.frombuffer(d,'u1',1024,156).reshape(256,4)[:,2::-1];i=np.frombuffer(d,'u1',w*h,1180)
    a=np.frombuffer(d,'u1',w*h,1180+w*h) if ab else np.full(w*h,255);return np.column_stack([pal[i],a]).reshape(h,w,4).astype(np.float32)/255


def raster(im, zb, xyz, uv, light, tex, cut, tc, add):
    """z-buffered textured triangles, plain numpy"""
    H, W_ = zb.shape; th, tw = tex.shape[:2]
    a, b, c = xyz[:, 0], xyz[:, 1], xyz[:, 2]
    d = (b[:, 0] - a[:, 0]) * (c[:, 1] - a[:, 1]) - (c[:, 0] - a[:, 0]) * (b[:, 1] - a[:, 1])
    x0 = np.clip(np.floor(xyz[..., 0].min(1)), 0, W_).astype(int); x1 = np.clip(np.ceil(xyz[..., 0].max(1)) + 1, 0, W_).astype(int)
    y0 = np.clip(np.floor(xyz[..., 1].min(1)), 0, H).astype(int); y1 = np.clip(np.ceil(xyz[..., 1].max(1)) + 1, 0, H).astype(int)
    for t in np.flatnonzero((np.abs(d) > 1e-9) & (x1 > x0) & (y1 > y0)):
        yy, xx = np.mgrid[y0[t]:y1[t], x0[t]:x1[t]]; A, B, C = a[t], b[t], c[t]
        w1 = ((xx - A[0]) * (C[1] - A[1]) - (C[0] - A[0]) * (yy - A[1])) / d[t]
        w2 = ((B[0] - A[0]) * (yy - A[1]) - (xx - A[0]) * (B[1] - A[1])) / d[t]; w0 = 1 - w1 - w2
        k = (w0 >= 0) & (w1 >= 0) & (w2 >= 0)
        if not k.any(): continue
        w = np.stack([w0[k], w1[k], w2[k]], 1); yy, xx = yy[k], xx[k]; z = w @ xyz[t, :, 2]
        k = z <= zb[yy, xx] + 1e-3 if add else z < zb[yy, xx]
        q = np.floor((w @ uv[t]) * (tw, th)).astype(int) % (tw, th); px = tex[q[:, 1], q[:, 0]]
        if cut: k &= px[:, 3] >= .75
        yy, xx, px, w, z = yy[k], xx[k], px[k], w[k], z[k]
        col = px[:, :3] * px[:, 3:] + np.array(tc) * (1 - px[:, 3:]) if tc is not None else px[:, :3]
        if add: im[yy, xx] += col
        else: im[yy, xx] = col * (w @ light[t])[:, None]; zb[yy, xx] = z


def shot(m, seq, frac, tex, size, yaw=.6, pitch=.3, frame=None):
    t = seq[1] + frac * (seq[2] - seq[1]); P = pose(m, t, seq); im = np.full((size, size, 3), .2, np.float32); zb = np.full((size, size), 1e9)
    f = np.array([np.cos(yaw) * np.cos(pitch), np.sin(yaw) * np.cos(pitch), np.sin(pitch)]); r = np.array([-np.sin(yaw), np.cos(yaw), 0]); u = np.cross(f, r)
    L = f * .5 + u * .7 - r * .4; L /= np.linalg.norm(L)
    vis = [(g, *skin(m, g, P)) for i, g in enumerate(m.g) if visible(m, i, g, t, seq)]
    if not vis: return im, 0
    body = np.vstack([v for g, v, n in vis if len(g.t) > 2] or [vis[0][1]])
    if frame is None: lo, hi = np.percentile(body, .5, 0), np.percentile(body, 99.5, 0); frame = ((lo + hi) / 2, .92 * size / max(np.ptp(body @ r), np.ptp(body @ u)))
    for g, v, n in vis:
        w = (v - frame[0]) * frame[1]; xyz = np.column_stack([size / 2 + w @ r, size / 2 - w @ u, -w @ f])[g.t]; tc = None
        for l in m.mat[g.mat]:
            rep, path = m.tex[l[2]]
            if rep == 1: tc = (.85, .06, .06); continue
            lt = np.ones(len(v)) if l[1] & 1 else .4 + .75 * np.clip(n @ L, 0, 1)
            raster(im, zb, xyz, g.uv[0][g.t], lt[g.t], tex(path), l[0] == 1, tc if l[0] == 2 else None, l[0] >= 3)
    return im, sum(len(g.t) for g, *_ in vis)


def main():
    ap = argparse.ArgumentParser(description=__doc__.split('\n')[0]); ap.add_argument('model'); ap.add_argument('-o', '--out', default='preview.png')
    ap.add_argument('--anim', nargs='*'); ap.add_argument('--at', type=float, default=.3, help='moment within each animation, 0-1'); ap.add_argument('--size', type=int, default=480)
    o = ap.parse_args(); m = load(o.model); root = Path(o.model).parent; files = {str(f.relative_to(root)).replace('/', '\\').lower(): f for f in root.rglob('*.blp')}
    absent, cache, stock = set(), {}, set()
    def tex(p):
        if p not in cache:
            f = files.get(p.lower())
            if f is None: (absent if p.lower().startswith('war3mapimported') else stock).add(p)
            cache[p] = blp(f) if f else np.full((4, 4, 4), .5, np.float32)
        return cache[p]
    for r, p in m.tex:
        if r == 0: tex(p)
    names = [s[0] for s in m.seq]; print('valid MDX', m.v, '|', sum(len(g.t) for g in m.g), 'triangles |', len(m.nodes), 'nodes | animations:', ', '.join(names))
    if stock: print('expected in the game itself (not checked):', ', '.join(sorted(stock)))
    if absent: print('ERROR textures not found:', ', '.join(sorted(absent)))
    want = o.anim or [n for k in ('stand', 'walk', 'attack', 'spell', 'death', 'portrait') for n in [next((x for x in names if x.lower().startswith(k)), None)] if n]
    ims = []
    for n in want:
        for yaw in ((.5, 3.6) if n == want[0] else (.5,)):
            im, c = shot(m, next(s for s in m.seq if s[0] == n), o.at if not n.lower().startswith('death') else .05, tex, o.size, yaw)
            q = Image.fromarray((np.clip(im, 0, 1) * 255).astype(np.uint8)); ImageDraw.Draw(q).text((6, 4), f'{n}  ({c} tris)', fill='white'); ims.append(q)
    cols = min(3, len(ims)); sheet = Image.new('RGB', (cols * o.size, -(-len(ims) // cols) * o.size))
    for i, q in enumerate(ims): sheet.paste(q, (i % cols * o.size, i // cols * o.size))
    sheet.save(o.out); print('wrote', o.out); return 1 if absent else 0


if __name__ == '__main__': sys.exit(main())
