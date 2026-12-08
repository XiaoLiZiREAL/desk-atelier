"""Clear reviewed background islands from the sprite alpha, never key the whole uniform."""
from hashlib import sha256
from pathlib import Path
from PIL import Image, ImageDraw
from scipy import ndimage as nd
import numpy as np,json
root=Path('src/assets')
# Each numbered item refers to a visually marked independent gap in the school-form atlas.
targets={
13:[2],15:[0],16:[2,3],17:[3,4],18:[4,5],19:[2,3],20:[1],
24:[5,6],25:[4,5],26:[5,6],27:[2,3],28:[2],29:[3],30:[3],32:[5],
39:[0,1],46:[2],47:[0],48:[1],49:[1],54:[0],55:[0],56:[0],57:[0],
59:[1],61:[1],63:[],64:[5],65:[7],67:[0],68:[1],69:[0],70:[1],
71:[0,1],72:[0],73:[0],74:[0],75:[1],76:[0],94:[1],95:[1],
97:[0],98:[1],99:[0],101:[2],102:[0]
}
by_file=json.loads(Path('tools/umaru/candidates.json').read_text())
manual={}
for k,parts in targets.items():
 f,i,coords=by_file[str(k)]; manual[f,i]=[tuple(coords[n]) for n in parts]
# Main/clip sprites can be exact repeated cels or translated copies sharing a silhouette.
def cels(f):
 im=np.array(Image.open(f).convert('RGBA'))
 w,h=(384,256) if f.name.startswith('bedtime') else (192,208)
 return im,w,h,[im[j:j+h,i:i+w] for j in range(0,im.shape[0],h) for i in range(0,im.shape[1],w)]
def classify(a):
 ys,xs=np.where(a[:,:,3]>0)
 if not ys.size:return None,None
 bx,by=xs.min(),ys.min()
 tile=a[by:ys.max()+1,bx:xs.max()+1].copy()
 tile[tile[:,:,3]==0]=0
 return sha256(str(tile.shape).encode()+tile.tobytes()).hexdigest(),(bx,by)
mask_points={}
for (f,i),points in manual.items():
 a=cels(root/f)[3][i];key,(left,top)=classify(a)
 mask_points.setdefault(key,set()).update((x-left,y-top) for x,y in points)
files=[f for f in sorted(root.glob('*umaru*.png')) if 'umaru-home' not in f.name]
results=[]; samples=[]
for f in files:
 im,w,h,parts=cels(f)
 count=0
 for i,a in enumerate(parts):
  key,origin=classify(a)
  if origin is None:continue
  points={(x+origin[0],y+origin[1]) for x,y in mask_points.get(key,set())}
  # Remove narrow near-white fringe joining a reviewed island with the transparent exterior,
  # as well as the outer anti-aliased white matte. All opaque white cloth is preserved.
  lo=a[:,:,:3].min(2);hi=a[:,:,:3].max(2)
  before=a.copy()
  alpha=a[:,:,3]
  if points:
   tight=(lo>=221)&(hi-lo<=29)&(alpha>72)
   lab,n=nd.label(tight)
   islands={lab[y,x] for x,y in points} - {0}
   clear=np.isin(lab,list(islands)) if islands else np.zeros(lab.shape,bool)
   # Limit transition removal to the reviewed island. Move a single pixel into the drop-off.
   rim=nd.binary_dilation(clear)&~clear&(lo>=181)&(hi-lo<=39)&(alpha>0)
   alpha[clear]=0
   alpha[rim]=np.minimum(alpha[rim],np.clip((223-lo[rim].astype(int))*4,0,170))
   assert all(alpha[y,x]==0 for x,y in points)
  # Below these motion-specific baselines only charcoal socks, shoes and gaps exist.
  # Recover discontinuous off-white matte pixels that Lanczos split from the reviewed island.
  stool=f.name in ('window-edge-umaru.png','window-lounge-umaru.png')
  low=(f.name=='umaru.png' and (i<48 or 65<=i<=68 or i>=72)) or stool and (f.name=='window-edge-umaru.png' or i in (0,1,2,3,9,10,11)) or f.name in ('umaru-still.png','motion-umaru-review.png','motion-umaru-bow.png') or f.name=='motion-umaru-goinghome.png' and i==1 or f.name=='motion-umaru-goingout.png' and i==10
  if low:
   y0=146 if stool else 130 if f.name=='umaru.png' and 8<=i<=23 else 137
   below=np.indices(alpha.shape)[0]>=y0
   defect=below&(lo>=167)&(hi-lo<=32)&(alpha>0)
   alpha[defect]=0
  partial=(alpha>0)&(alpha<224)&(lo>222)&(hi-lo<=23)
  outer=nd.binary_dilation(alpha==0)
  alpha[partial&outer]=0
  delta=int(np.count_nonzero(before[:,:,3]!=alpha))
  if delta:
   assert not np.any((before[:,:,3]==255)&(lo<167)&(alpha!=255))
   assert np.count_nonzero(alpha>127)>=.80*np.count_nonzero(before[:,:,3]>127)
   # A true white blouse remains intact: only nominated matte plus the narrow outer fringe changes.
   assert np.array_equal(a[:,:,:3],before[:,:,:3])
   count+=1
   if points and key not in {s[0] for s in samples}:samples.append((key,f.name,i,before,a.copy()))
 if count:
  Image.fromarray(im).save(f,optimize=True)
  results.append((f.name,count))
# Verify some of the most obvious defects again in the encoded PNG, not just intermediate masks.
for fn,frame,pt in [('window-edge-umaru.png',1,(112,162)),('umaru.png',9,(104,135)),
                    ('motion-umaru-focus.png',0,(122,150)),('motion-umaru-goinghome.png',2,(99,172))]:
 im=cels(root/fn)[3][frame]
 print(fn,frame,pt,'alpha',im[pt[1],pt[0],3])
ref=Path('/tmp/umaru-alpha-fixed.png')
out=Image.new('RGB',(960,120*((min(48,len(samples))+7)//8)),(22,31,48));d=ImageDraw.Draw(out)
for ix,(_,f,i,b,a) in enumerate(samples[:48]):
 x=ix%8*120;y=ix//8*120; d.text((x+2,y),f.replace('motion-','')[:15],fill='white')
 for j,z in enumerate((b,a)):
  z=Image.fromarray(z);z=z.crop(z.getbbox());z.thumbnail((58,100),Image.Resampling.LANCZOS);out.paste(z,(x+60*j,y+17),z)
out.save(ref)
print('SHEETS',len(results),'CELS',sum(c for n,c in results),'GAP SHAPES',len(samples))
print(results)
