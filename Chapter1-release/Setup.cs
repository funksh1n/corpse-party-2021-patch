using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using Microsoft.Win32;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
partial class Patch {
 static string Locate(){
  string app=AppDomain.CurrentDomain.BaseDirectory;
  string steam=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath","") as string;
  var paths=new System.Collections.Generic.List<string>{app,Path.GetDirectoryName(app.TrimEnd('\\'))};
  if(!String.IsNullOrEmpty(steam)){
   paths.Add(Path.Combine(steam,@"steamapps\common\Corpse Party RF"));
   string vdf=Path.Combine(steam,@"steamapps\libraryfolders.vdf");
   if(File.Exists(vdf))foreach(Match m in Regex.Matches(File.ReadAllText(vdf),@"""path""\s+""([^""]+)"""))
    paths.Add(Path.Combine(m.Groups[1].Value.Replace(@"\\",@"\"),@"steamapps\common\Corpse Party RF"));
  }
  return paths.FirstOrDefault(p=>!String.IsNullOrEmpty(p)&&File.Exists(Path.Combine(p,"CorpseParty.exe")))??"";
 }
 [STAThread] static void Main(){
  Application.EnableVisualStyles();
  Application.SetCompatibleTextRenderingDefault(false);
  #if UNINSTALL
  bool undo=true;
  #else
  bool undo=false;
  #endif
  string title="Corpse Party (2021)   /   Chapter 1   /   v1.0.0";
  var form=new Form{Text=title,ClientSize=new Size(590,296),StartPosition=FormStartPosition.CenterScreen,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog,Font=new Font("Segoe UI",10),AutoScaleMode=AutoScaleMode.Dpi};
  var heading=new Label{Text=undo?"Restore original game files":"Install the Chapter 1 patch",Font=new Font("Segoe UI",16,FontStyle.Bold),Left=20,Top=16,Width=550,Height=42};
  var details=new Label{Text=undo?"Restores the four files saved at installation. Saves and checkpoints stay in place.":"F2 toggles the frame and HUD. F9 enables savepoints and Shift sprinting. Both tools start disabled.",Left=22,Top=63,Width=545,Height=52};
  var folder=new TextBox{Left=24,Top=124,Width=432};
  try{folder.Text=Locate();}catch(IOException){}catch(UnauthorizedAccessException){}
  var browse=new Button{Text="Browse...",Left=464,Top=121,Width=100,Height=31};
  var status=new Label{Text="Close the game and select the folder containing CorpseParty.exe.",Left=22,Top=168,Width=545,Height=42};
  var bar=new ProgressBar{Left=24,Top=213,Width=540,Height=6};
  var action=new Button{Text=undo?"Uninstall":"Install",Left=432,Top=237,Width=132,Height=38};
  form.Controls.AddRange(new Control[]{heading,details,folder,browse,status,bar,action});
  browse.Click+=delegate{
   using(var dialog=new OpenFileDialog{Title="Choose CorpseParty.exe",Filter="Corpse Party|CorpseParty.exe"})
   if(dialog.ShowDialog(form)==DialogResult.OK)folder.Text=Path.GetDirectoryName(dialog.FileName);
  };
  bool busy=false,complete=false;
  form.FormClosing+=delegate(object sender,FormClosingEventArgs e){e.Cancel=busy;};
  action.Click+=async delegate{
   if(complete){form.Close();return;}
   busy=true;folder.Enabled=browse.Enabled=action.Enabled=false;
   bar.Style=ProgressBarStyle.Marquee;
   try{
    Require(!String.IsNullOrWhiteSpace(folder.Text),"Choose the folder containing CorpseParty.exe.");
    string root=Path.GetFullPath(folder.Text.Trim().Trim('"'));
    string pack=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Chapter1.dat");
    using(var guard=new System.Threading.Mutex(false,@"Local\CP2021Chapter1Setup")){
     bool locked=false;
     try{
      try{locked=guard.WaitOne(0);}catch(System.Threading.AbandonedMutexException){locked=true;}
      Require(locked,"Another installation is running.");
      await Task.Run(()=>Apply(root,undo,pack,msg=>form.BeginInvoke(new Action(()=>status.Text=msg))));
     }finally{if(locked)guard.ReleaseMutex();}
    }
    complete=true;
    action.Text="Close";
    status.Text=undo?"Original files restored and verified.":"Installed and verified. Launch the game from Steam.";
   }catch(Exception ex){
    status.Text="Setup could not finish. Check the message and try again.";
    MessageBox.Show(form,ex.Message,title,MessageBoxButtons.OK,MessageBoxIcon.Warning);
   }finally{
    bar.Style=ProgressBarStyle.Blocks;bar.Value=complete?100:0;
    busy=false;action.Enabled=true;folder.Enabled=browse.Enabled=!complete;
   }
  };
  Application.Run(form);
 }
}
