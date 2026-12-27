using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using Microsoft.Win32;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
partial class Patch {
 static string Hash(string path){
  using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,1048576,FileOptions.SequentialScan))using(var h=new SHA256Cng())
   return BitConverter.ToString(h.ComputeHash(f)).Replace("-","").ToLowerInvariant();
 }
 static void Require(bool ok,string message){if(!ok)throw new IOException(message);}
 static string PathAt(string dir,int i){return Path.Combine(dir,Path.GetFileName(names[i]));}
 static string Expected(int i){return patched[i];}
 static void Build(string data,string stage,string pack){
  Require(Hash(pack)==payload,"Chapter1.dat is damaged or from another release. Extract the complete ZIP again.");
  using(var r=new BinaryReader(new GZipStream(File.OpenRead(pack),CompressionMode.Decompress))){
   for(int i=0;i<4;i++){
    string original=Path.Combine(data,names[i]), dest=PathAt(stage,i);
    if(i>=2)File.Copy(original,dest);
    using(var input=File.OpenRead(original))
    using(var output=File.Open(dest,i>=2?FileMode.Open:FileMode.CreateNew,FileAccess.Write)){
     for(;;){
      int offset=r.ReadInt32(),count=r.ReadInt32();
      if(count==0)break;
      byte[] bytes=null;
      if(i>=2||offset<0)bytes=r.ReadBytes(count);
      if(i>=2)output.Position=offset;
      if(bytes==null){
       bytes=new byte[count];input.Position=offset;
       Require(input.Read(bytes,0,count)==count,"Incomplete source file.");
      }
      Require(bytes.Length==count,"Incomplete patch.");
      output.Write(bytes,0,count);
     }
    }
    Require(Hash(dest)==patched[i],"Verification failed for "+names[i]);
   }
  }
 }
 static void Apply(string root,bool undo,string pack,Action<string> status){
  string data=Path.Combine(root,"CorpseParty_Data"),backup=Path.Combine(root,"CP2021-backup-v1");
  Require(File.Exists(Path.Combine(root,"CorpseParty.exe")),"Select the game folder containing CorpseParty.exe.");
  Require(Process.GetProcessesByName("CorpseParty").Length==0,"Close Corpse Party first.");
  Require(undo==Directory.Exists(backup),undo?"No v1 backup found.":"A backup already exists. Uninstall before changing options.");
  string[] live=names.Select(n=>Path.Combine(data,n)).ToArray();
  string[] before=new string[4];
  for(int i=0;i<4;i++){
   status("Checking "+Path.GetFileName(names[i]));
   before[i]=Hash(live[i]);
   if(undo){
    Require(before[i]==Expected(i),"Changed file. Restore manually from CP2021-backup-v1. "+names[i]);
    Require(Hash(PathAt(backup,i))==stock[i],"Backup verification failed for "+names[i]);
   }else Require(before[i]==stock[i],"Unsupported or modified file. A clean Steam installation is required. "+names[i]);
  }
  if(!undo)Require(new DriveInfo(Path.GetPathRoot(root)).AvailableFreeSpace>1600000000L,"Free at least 1.6 GB on the game drive.");
  string stage=Path.Combine(root,"CP-stage-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(stage);
  string source=undo?backup:stage, saved=undo?stage:backup;
  int done=0;
  bool keep=false,created=false;
  try{
   if(!undo){
    status("Building and verifying patched files");
    Build(data,stage,pack);
    Require(!Directory.Exists(backup),"A backup appeared during setup.");
    Directory.CreateDirectory(backup);created=true;
   }
   Require(Process.GetProcessesByName("CorpseParty").Length==0,"Close Corpse Party first.");
   status("Replacing files and verifying the result");
   for(int i=0;i<4;i++){
    File.Replace(PathAt(source,i),live[i],PathAt(saved,i),true);
    done++;
    #if TEST
    if(done==failAt)throw new IOException("test rollback");
    #endif
    Require(Hash(live[i])==(undo?stock[i]:Expected(i)) && Hash(PathAt(saved,i))==before[i],"File changed during setup.");
   }
  }catch{
   try{
    while(done>0){
     int i=--done;
     File.Replace(PathAt(saved,i),live[i],PathAt(source,i),true);
    }
    if(created)Directory.Delete(backup);
   }catch{
    keep=true;
    throw new IOException("Rollback incomplete. Keep the backup and "+stage+" for manual recovery.");
   }
   throw;
  }finally{
   if(!keep){
    for(int i=0;i<4;i++)File.Delete(PathAt(stage,i));
    Directory.Delete(stage);
   }
  }
  if(undo && !Directory.EnumerateFileSystemEntries(backup).Any())Directory.Delete(backup);
 }

#if TEST
 static int failAt;
 static void Main(){
 string root=Path.GetFullPath("build/Test Game"), pack="package/Chapter1.dat";
 string data=Path.Combine(root,"CorpseParty_Data");
 Directory.CreateDirectory(Path.Combine(data,"Managed"));
 File.WriteAllText(Path.Combine(root,"CorpseParty.exe"),"dummy");
 string[] input={"../CorpseParty_Data/Managed/patches/Assembly-CSharp.dll.steam-restored.bak","../checkpoint-media/UnityEngine.AudioModule.dll.original","../window-creak-original/resources.assets","../window-creak-original/resources.resource"};
 for(int i=0;i<4;i++)if(!File.Exists(Path.Combine(data,names[i])))File.Copy(input[i],Path.Combine(data,names[i]));
 Action<string> log=Console.WriteLine;
 Action<bool,string> reject=(undo,reason)=>{
 try{Apply(root,undo,pack,log);}catch(IOException ex){if(ex.Message.Contains(reason)){log("Correctly rejected "+reason);return;}throw;}
 throw new Exception("Expected rejection");};
 File.AppendAllText(Path.Combine(data,names[0]),"bad");
 reject(false,"Unsupported");
 File.Copy(input[0],Path.Combine(data,names[0]),true);
 failAt=2;reject(false,"test rollback");failAt=0;
 Apply(root,false,pack,log);
 reject(false,"already exists");
 failAt=2;reject(true,"test rollback");failAt=0;
 Apply(root,true,pack,log);
 for(int i=0;i<4;i++)Require(Hash(Path.Combine(data,names[i]))==stock[i],"Mismatch");
 log("PASS");
 }
#endif
}
