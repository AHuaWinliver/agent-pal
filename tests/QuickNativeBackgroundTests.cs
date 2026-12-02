// SPDX-License-Identifier: Apache-2.0
using System;using System.IO;using System.Text;using System.Diagnostics;using System.Threading;using System.Reflection;using System.Collections.Generic;using System.Windows.Forms;using System.Web.Script.Serialization;using AgentPal;
internal static class QuickNativeBackgroundTests
{
 static readonly JavaScriptSerializer json=new JavaScriptSerializer();
 static string Arg(string[] args,string key){int n=Array.IndexOf(args,key);return n<0?"":args[n+1];}
 static void Check(bool ok,string text){if(!ok)throw new Exception(text);Console.WriteLine("PASS "+text);}
 static bool Until(Func<bool> ready,int ms=15000){var clock=Stopwatch.StartNew();while(!ready()&&clock.ElapsedMilliseconds<ms){Application.DoEvents();Thread.Sleep(30);}return ready();}
 [STAThread]static int Main(string[] args)
 {
  if(args.Length>0){
   string root=Program.StateDirectory;
   if(Array.IndexOf(args,"--help")>=0){Console.WriteLine(Environment.GetEnvironmentVariable("AGENT_PAL_BG_UNSUPPORTED")=="1"?"not supported":Array.IndexOf(args,"agents")>=0?"--json --all":"--bg");return 0;}
   if(Array.IndexOf(args,"--bg")>=0){string name=Arg(args,"--name");var row=new {id="job-"+Guid.NewGuid().ToString("N"),name=name,kind="background",sessionId=Guid.NewGuid().ToString("D"),state="working"};File.WriteAllText(Path.Combine(root,name+".job.json"),json.Serialize(row));File.WriteAllText(Path.Combine(root,name+".proof.json"),json.Serialize(new {args=args,cwd=Environment.CurrentDirectory,tty=Environment.GetEnvironmentVariable("WT_SESSION"),redirected=Console.IsInputRedirected||Console.IsOutputRedirected}));return 0;}
   if(Array.IndexOf(args,"agents")>=0){var rows=new List<object>();foreach(string f in Directory.GetFiles(root,"*.job.json"))rows.Add(json.DeserializeObject(File.ReadAllText(f)));Console.WriteLine(json.Serialize(rows));return 0;}
   return 9;
  }
  try{
   Check(Environment.GetEnvironmentVariable("AGENT_PAL_TEST_MODE")=="1","isolated mock CLI only");Application.EnableVisualStyles();Directory.CreateDirectory(Program.StateDirectory);
   string folder=Path.Combine(Program.StateDirectory,"中文 ; O'Brien project");Directory.CreateDirectory(folder);string config=Path.Combine(folder,"chosen.json");File.WriteAllText(config,"{\"model\":\"role-only\"}");var prefs=new IntegrationPreferences();prefs.SetExecutablePath("orbit",Assembly.GetExecutingAssembly().Location);prefs.SetSettingsPath("orbit",config);prefs.Save();
   var command=new QuickTaskCommand {Name="Inspect"};var binding=new QuickTaskBinding {Id="orbit",Name="Qingheng"};string prompt="预设词\r\n执行当前任务";
   var run=QuickTaskRunStore.Create(command,binding,folder,prompt,true);QuickTaskBackground.RequireSupport(run);var info=QuickTaskBackground.StartInfo(run);using(var p=Process.Start(info)){}
   Check(Until(()=>File.Exists(QuickTaskRunStore.Log(run)+".dispatch-exit")),"native BG dispatch completes through Windows Terminal");
   var proof=json.Deserialize<Dictionary<string,object>>(File.ReadAllText(Path.Combine(Program.StateDirectory,run.BackgroundJobName+".proof.json")));var argv=(System.Collections.IList)proof["args"];
   Check(argv[0].ToString()=="预设词\n执行当前任务"&&!((bool)proof["redirected"])&&!String.IsNullOrEmpty(proof["tty"].ToString()),"BG receives the literal multiline request with native TTY");
   Check(proof["cwd"].ToString().EndsWith("中文 ; O'Brien project",StringComparison.Ordinal),"BG retains the requested Unicode and literal working folder");
   var rows=json.DeserializeObject(BackgroundTaskSupervisor.Query(run.Executable,"agents --json --all",folder,config)) as object[];Check(BackgroundTaskSupervisor.FindSession(rows,run.BackgroundJobName,"")!=null,"independent CLI agents list discovers the real native BG job");
   QuickTaskBackground.Poll(true);Check(Until(()=>WorkshopFiles.Load<QuickTaskRun>(QuickTaskRunStore.PathFor(run.Id)).BackgroundJobId.Length>0),"AgentPal resolves CLI job and session identities");run=WorkshopFiles.Load<QuickTaskRun>(QuickTaskRunStore.PathFor(run.Id));Check(!run.BackgroundFinished&&run.Session.Length>0,"launcher exit does not mark a running BG job complete");
   var attach=QuickTaskBackground.Attach(run);string script=Encoding.Unicode.GetString(Convert.FromBase64String(attach.Arguments.Substring(attach.Arguments.IndexOf("-EncodedCommand ")+16)));Check(script.Contains("attach '"+run.BackgroundJobId+"'")&&script.Contains(QuickTaskBackground.Settings(run)),"Open conversation targets the recorded native job and settings snapshot");
   QuickTaskBackground.Stop();string jobFile=Path.Combine(Program.StateDirectory,run.BackgroundJobName+".job.json");Check(File.Exists(jobFile),"closing AgentPal monitor leaves the native job intact");var job=json.Deserialize<Dictionary<string,object>>(File.ReadAllText(jobFile));job["state"]="done";File.WriteAllText(jobFile,json.Serialize(job));QuickTaskBackground.Poll(true);Check(Until(()=>WorkshopFiles.Load<QuickTaskRun>(QuickTaskRunStore.PathFor(run.Id)).BackgroundFinished),"restarted monitoring restores native completion from CLI state");
   Check(File.ReadAllText(config)=="{\"model\":\"role-only\"}","selected settings remain byte-identical");
   var synopsis=QuickTaskIndex.Parse(run,"{\"title\":\"Native background task\",\"summary\":\"Completed test job\"}");WorkshopFiles.Save(Path.Combine(QuickTaskIndex.Root,run.Id+".json"),synopsis);QuickTaskIndex.Export();Check(File.ReadAllText(Path.Combine(QuickTaskIndex.Root,"index.json")).Contains(run.BackgroundJobId),"task synopsis index retains the native CLI job ID");
   using(var history=new QuickTaskHistoryForm(null)){history.Show();var search=(TextBox)history.Controls.Find("QuickRunSearch",true)[0];search.Text=run.BackgroundJobId;Check(((ListBox)history.Controls.Find("QuickRunList",true)[0]).Items.Count==1,"history can be searched by native CLI job ID");history.Close();}
   int count=Directory.GetFiles(Program.StateDirectory,"*.job.json").Length;Environment.SetEnvironmentVariable("AGENT_PAL_BG_UNSUPPORTED","1");bool rejected=false;try{QuickTaskRunStore.Launch(command,binding,folder,prompt,true);}catch(InvalidOperationException){rejected=true;}finally{Environment.SetEnvironmentVariable("AGENT_PAL_BG_UNSUPPORTED",null);}Check(rejected&&Directory.GetFiles(Program.StateDirectory,"*.job.json").Length==count,"unsupported BG is reported without launching a substitute task");
   bool bg=false;using(var dialog=new QuickTaskRequestForm(command,binding,folder,value=>{throw new Exception("wrong mode");},value=>{bg=value.EndsWith("\r\nTask");})){dialog.Show();Check(!dialog.NativeBackground.Checked&&dialog.NativeBackground.Visible,"interactive mode remains the default with an explicit native BG option");foreach(int width in new[]{460,576}){dialog.Size=new System.Drawing.Size(width,560);Application.DoEvents();Check(!dialog.NativeBackground.Bounds.IntersectsWith(dialog.Confirm.Bounds)&&!dialog.NativeBackground.Bounds.IntersectsWith(((Control)dialog.CancelButton).Bounds)&&!dialog.NativeBackground.Bounds.IntersectsWith(dialog.TaskInput.Parent.Bounds),"native BG option stays separate from task input and actions at width "+width);}dialog.TaskInput.Text="Task";dialog.NativeBackground.Checked=true;dialog.Confirm.PerformClick();Check(Until(()=>dialog.IsDisposed)&&bg,"BG selection submits asynchronously through its own callback");}
   QuickTaskBackground.Stop();Console.WriteLine("PASS quick native BG CLI-list, lifecycle, snapshot and UI checks. Evidence: "+Program.StateDirectory);return 0;
  }catch(Exception error){Console.Error.WriteLine(error);QuickTaskBackground.Stop();return 1;}
 }
}
