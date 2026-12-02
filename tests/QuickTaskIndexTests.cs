// SPDX-License-Identifier: Apache-2.0
using System;using System.IO;using System.Text;using System.Diagnostics;using System.Threading;using System.Reflection;using System.Windows.Forms;using System.Web.Script.Serialization;using AgentPal;
internal static class QuickTaskIndexTests
{
 static void Check(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("PASS "+name);}
 [STAThread]static int Main(string[] args)
 {
  if(args.Length>0&&args[0]=="-p"){
   File.WriteAllText(Path.Combine(Program.StateDirectory,"summary-worker.json"),new JavaScriptSerializer().Serialize(new{args=args,cwd=Environment.CurrentDirectory,prompt=Console.In.ReadToEnd()}));
   string result=new JavaScriptSerializer().Serialize(new{title="Repair native task launch",summary="Verify Unicode folder handling and retain the native session. Completed in the recorded test.",id="forged"});
   Console.WriteLine(new JavaScriptSerializer().Serialize(new{type="result",result=result,is_error=false}));return 0;
  }
  try{
   Check(Environment.GetEnvironmentVariable("AGENT_PAL_TEST_MODE")=="1","isolated test mode");Application.EnableVisualStyles();Directory.CreateDirectory(Program.StateDirectory);
   string global=Path.Combine(Program.StateDirectory,"global.json"),role=Path.Combine(Program.StateDirectory,"role.json");File.WriteAllText(global,"{\"model\":\"default-fixture\"}");File.WriteAllText(role,"{\"model\":\"role-fixture\"}");
   var prefs=new IntegrationPreferences {ClaudeExecutablePath=Assembly.GetExecutingAssembly().Location,ClaudeSettingsPath=global};prefs.SetSettingsPath("orbit",role);prefs.Save();
   var run=new QuickTaskRun {Id=Guid.NewGuid().ToString("N"),CommandId=Guid.NewGuid().ToString("N"),Command="Inspect workspace",Companion="Qingheng",CompanionId="orbit",Prompt="Check Unicode folder handling",Directory=Program.StateDirectory,Session=Guid.NewGuid().ToString("D"),Started="2026-12-02 10:00:00.000"};QuickTaskRunStore.Save(run);Directory.CreateDirectory(Path.GetDirectoryName(QuickTaskRunStore.Log(run)));File.WriteAllText(QuickTaskRunStore.Log(run),"Task completed; verified native argv.");File.WriteAllText(QuickTaskRunStore.Log(run)+".exit","0");
   QuickTaskIndex.Poll(true);var watch=Stopwatch.StartNew();while(QuickTaskIndex.Read(run).Title.Length==0&&watch.ElapsedMilliseconds<15000){Application.DoEvents();Thread.Sleep(30);}
   var item=QuickTaskIndex.Read(run);Check(item.Title=="Repair native task launch"&&item.Id==run.Id&&item.Session==run.Session,"AI summary maps to trusted local task/session IDs");
   string proof=File.ReadAllText(Path.Combine(Program.StateDirectory,"summary-worker.json"));Check(proof.Contains("global.json")&&!proof.Contains("role.json"),"index uses global default profile, not the executing companion profile");
   Check(proof.Contains("--tools")&&proof.Contains("--disallowedTools")&&proof.Contains("--no-session-persistence")&&proof.Contains("--max-turns"),"summary worker has no tools and bounded turns");
   Check(File.ReadAllText(global)=="{\"model\":\"default-fixture\"}","global settings remain unchanged");
   watch.Restart();while((!File.Exists(Path.Combine(QuickTaskIndex.Root,"index.json"))||!File.Exists(Path.Combine(QuickTaskIndex.Root,"index.md")))&&watch.ElapsedMilliseconds<5000){Application.DoEvents();Thread.Sleep(20);}
   Check(File.Exists(Path.Combine(QuickTaskIndex.Root,"index.json"))&&File.Exists(Path.Combine(QuickTaskIndex.Root,"index.md"))&&File.ReadAllText(Path.Combine(QuickTaskIndex.Root,"index.json")).Contains(run.Id)&&File.ReadAllText(Path.Combine(QuickTaskIndex.Root,"index.md")).Contains(item.Title),"JSON and readable Markdown indexes persist");
   bool bad=false;try{QuickTaskIndex.Parse(run,"{\"title\":\"bad\"}");}catch{bad=true;}Check(bad,"malformed model output is rejected");
   var workerTime=File.GetLastWriteTimeUtc(Path.Combine(Program.StateDirectory,"summary-worker.json"));QuickTaskIndex.Poll(true);Thread.Sleep(150);Check(workerTime==File.GetLastWriteTimeUtc(Path.Combine(Program.StateDirectory,"summary-worker.json")),"unchanged history does not invoke another model request");
   using(var window=new QuickTaskHistoryForm(null)){
    window.Show();Application.DoEvents();var flags=BindingFlags.Instance|BindingFlags.NonPublic;var list=(ListBox)window.Controls.Find("QuickRunList",true)[0];var original=list.Items[0];int selections=0;list.SelectedIndexChanged+=delegate{selections++;};for(int i=0;i<5;i++)typeof(QuickTaskHistoryForm).GetMethod("Reload",flags).Invoke(window,null);
    Check(Object.ReferenceEquals(original,list.Items[0])&&selections==0,"unchanged refresh preserves list objects and selection without rebuilds");
    var search=(TextBox)window.Controls.Find("QuickRunSearch",true)[0];search.Text="Repair native";Check(list.Items.Count==1,"search finds AI task title");search.Text=run.Session;Check(list.Items.Count==1,"search finds native session ID");search.Text="no-such-task";Check(list.Items.Count==0,"search filters unrelated tasks");window.Close();
   }
   QuickTaskIndex.Enabled=false;Check(!QuickTaskIndex.Enabled,"automatic index can be paused");QuickTaskIndex.Enabled=true;
   Console.WriteLine("Evidence: "+Program.StateDirectory);return 0;
  }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
 }
}
