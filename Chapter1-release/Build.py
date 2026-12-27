from pathlib import Path
import struct,hashlib,gzip
import numpy as np
D=Path('../CorpseParty_Data')
M=D/'Managed'
W=Path('../window-creak-original')
files=['Managed/Assembly-CSharp.dll','Managed/UnityEngine.AudioModule.dll','resources.assets','resources.resource']
originals=[M/'patches/Assembly-CSharp.dll.steam-restored.bak',Path('../checkpoint-media/UnityEngine.AudioModule.dll.original'),W/files[2],W/files[3]]
def digest(p):
 with p.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def delta(x,y):
 index={x[j:j+12]:j for j in range(0,len(x)-11,4)}
 j=k=0
 while j+12<=len(y):
  i=index.get(y[j:j+12])
  if i is None:j+=1;continue
  n=12
  while j+n<len(y) and i+n<len(x) and x[i+n]==y[j+n]:n+=1
  if j>k:yield -1,y[k:j]
  yield i,n
  j+=n;k=j
 if k<len(y):yield -1,y[k:]
def encode(chunks):
 for i,data in chunks:
  if i<0: yield struct.pack('<ii',-1,len(data))+data
  else:yield struct.pack('<ii',i,data)
 yield bytes(8)
def sparse(p,q):
 pos=0
 with p.open('rb') as a,q.open('rb') as b:
  while x:=a.read(8<<20):
   y=b.read(len(x));assert len(y)==len(x)
   z=np.flatnonzero(np.frombuffer(x,'u1')!=np.frombuffer(y,'u1'))
   if len(z):
    for group in np.split(z,np.flatnonzero(np.diff(z)>20)+1):
     lo,hi=int(group[0]),int(group[-1])+1
     yield -1-(pos+lo),y[lo:hi]
   pos+=len(x)
  yield -1-pos,b.read()
def main():
 old=list(map(digest,originals))
 assert old[0].startswith('f7ab4038') and digest(Path('build/baseline.dll')).startswith('92b1844e')
 variants=[Path('build/Controls.dll')]
 targets=variants+[D/f for f in files[1:]]
 hashes=list(map(digest,targets))
 with gzip.GzipFile('package/Chapter1.dat','wb',mtime=0) as g:
  for i,q in enumerate(targets):
   p=originals[i]
   if i<2:
    chunks=delta(p.read_bytes(),q.read_bytes())
    for part in encode(chunks):g.write(part)
   else:
    for offset,data in sparse(p,q):
     if data:g.write(struct.pack('<ii',-offset-1,len(data))+data)
    g.write(bytes(8))
 def arr(xs):return ','.join('"'+x+'"' for x in xs)
 Path('build/Manifest.cs').write_text('partial class Patch { static string[] names={'+arr(files)+'}, stock={'+arr(old)+'}, patched={'+arr(hashes)+'}; const string payload="'+digest(Path('package/Chapter1.dat'))+'"; }')
 print(old,hashes[-3:])
if __name__=='__main__':main()
