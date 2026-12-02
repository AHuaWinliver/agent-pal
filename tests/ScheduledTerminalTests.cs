using System;using System.IO;using System.Text;using System.Diagnostics;using System.Threading;using System.Windows.Forms;using System.Web.Script.Serialization;using System.Collections.Generic;using System.Text.RegularExpressions;using System.Runtime.InteropServices;using AgentPal;
internal static class ScheduledTerminalTests
{
 [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,uint msg,IntPtr w,IntPtr l);
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);Console.WriteLine("PASS "+message);}
 [STAThread]static int Main(string[] args)
 {
  if(args.Length>0&&args[0]=="--session-id"){
   string log=Environment.GetEnvironmentVariable("AGENT_PAL_PET_NATIVE_RUN_LOG");
   File.WriteAllText(log+".proof",new JavaScriptSerializer().Serialize(new {Terminal=Environment.GetEnvironmentVariable("WT_SESSION"),Input=Console.IsInputRedirected,Output=Console.IsOutputRedirected,Cwd=Environment.CurrentDirectory,Args=args,Columns=Console.WindowWidth}),new UTF8Encoding(false));
   Console.WriteLine("\u001b[32mAgentPal · 原生终端中文 English ✅\u001b[0m");Thread.Sleep(800);Console.Write("\u001b[1A\u001b[2K实时更新完成\n");return 0;
  }
  string root=Path.Combine(Path.GetTempPath(),"agentpal-terminal-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
  Environment.SetEnvironmentVariable("AGENT_PAL_TEST_MODE","1");Environment.SetEnvironmentVariable("AGENT_PAL_STATE_DIR",root);
  try{
   Application.EnableVisualStyles();string folder=Path.Combine(root,"中文 ; literal ' folder");Directory.CreateDirectory(folder);
   foreach(string mode in new[]{"interactive-powershell","interactive-terminal","powershell","terminal"}){
    string logs=Path.Combine(root,"scheduled-task-runs");Directory.CreateDirectory(logs);string log=Path.Combine(logs,Guid.NewGuid().ToString("N")+".log");var task=new ScheduledClaudeTask{Prompt="中文 English ; $literal",WorkingDirectory=folder,RunMode=mode};
    var info=PetForm.BuildVisibleTaskStartInfo(task,log,typeof(ScheduledTerminalTests).Assembly.Location);
    Check(Path.GetFileName(info.FileName).Equals("wt.exe",StringComparison.OrdinalIgnoreCase)&&info.Arguments.StartsWith("-w new new-tab "),mode+" uses a separate Windows Terminal window");
    Check(!info.Arguments.Contains(folder)&&!info.Arguments.Contains("conhost")&&info.Arguments.Contains("-EncodedCommand"),"literal paths stay outside Terminal command grammar");
    if(!ClaudeTaskService.IsInteractiveMode(mode))continue;
    string source=File.ReadAllText(log+".ps1");string title=Regex.Match(source,"taskWindowToken='([^']+)'").Groups[1].Value;
    try{
     using(var launch=Process.Start(info)){}
     var timer=Stopwatch.StartNew();while(!File.Exists(log+".completed")&&timer.ElapsedMilliseconds<20000){Application.DoEvents();Thread.Sleep(40);}
     Check(File.Exists(log+".completed")&&File.ReadAllText(log+".completed").Trim()=="0",mode+" completes from the real CLI, not the short-lived wt launcher");
     var proof=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(File.ReadAllText(log+".proof"));
     Check(!String.IsNullOrEmpty(Convert.ToString(proof["Terminal"]))&&!(bool)proof["Input"]&&!(bool)proof["Output"],"native CLI sees WT_SESSION and live input/output console handles");
     Check((string)proof["Cwd"]==folder&&(int)proof["Columns"]>0,"Unicode/semicolon folder and console size preserved");
    }finally{IntPtr own=VirtualDesktopService.FindTaskTerminalWindow(title);if(own!=IntPtr.Zero)PostMessage(own,0x10,IntPtr.Zero,IntPtr.Zero);}
   }
   var form=new ClaudeTaskForm(new ClaudeTaskService());var modeField=typeof(ClaudeTaskForm).GetField("runMode",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);Check(((ComboBox)modeField.GetValue(form)).SelectedIndex==4,"new scheduled tasks default to Windows Terminal native CLI");form.Dispose();
   File.WriteAllText(Path.Combine(root,"PASS.txt"),"Windows Terminal native console acceptance passed.");Console.WriteLine(root);return 0;
  }catch(Exception error){Console.WriteLine(error);Console.WriteLine(root);return 1;}
 }
}
