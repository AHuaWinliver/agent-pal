// SPDX-License-Identifier: Apache-2.0
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using AgentPal;
internal static class QuickHistoryTests
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Check(bool value,string text){if(!value)throw new Exception(text);Console.WriteLine("PASS "+text);}
    static bool Until(Func<bool> condition,int ms){var c=Stopwatch.StartNew();while(c.ElapsedMilliseconds<ms){Application.DoEvents();if(condition())return true;Thread.Sleep(30);}return false;}
    static object Field(object obj,string name){return obj.GetType().GetField(name,Flags).GetValue(obj);}
    static string Arg(string[] args,string key){int i=Array.IndexOf(args,key);return i<0?"":args[i+1];}
    [STAThread]static int Main(string[] args)
    {
        if(args.Length>0&&args[0]=="--hook"){NativeTaskHooks.Publish(args[1],Console.In.ReadToEnd());return 0;}
        if(args.Length>0)return Fake(args);
        try
        {
            if(Environment.GetEnvironmentVariable("AGENT_PAL_TEST_MODE")!="1")throw new Exception("Isolated mode required");
            Application.EnableVisualStyles();Directory.CreateDirectory(Program.StateDirectory);
            string folder=Path.Combine(Program.StateDirectory,"项目 中文 folder");Directory.CreateDirectory(folder);
            string directoryToken=Guid.NewGuid().ToString("N");File.WriteAllText(Path.Combine(folder,"cwd-proof.txt"),directoryToken);
            string settings=Path.Combine(folder,"selected.json");File.WriteAllText(settings,"{\"model\":\"fixture-only\"}");string original=File.ReadAllText(settings);
            var profile=new IntegrationPreferences();profile.SetExecutablePath("orbit",Assembly.GetExecutingAssembly().Location);profile.SetSettingsPath("orbit",settings);profile.Save();
            QuickTaskPresetStore.Save("Custom preset`r`nSecond paragraph".Replace("`r`n","\r\n"));Check(QuickTaskLaunch.DefaultPreset.Contains("Custom preset"),"custom preset persists outside CLI settings");QuickTaskPresetStore.Save("");Check(QuickTaskLaunch.DefaultPreset=="","empty custom preset stays empty");
            var command=new QuickTaskCommand{Name="Inspect workspace",Task="Read only"};var binding=new QuickTaskBinding{Id="orbit",Name="青衡"};command.Companions.Add(binding);
            QuickTaskCommands.Save(new QuickTaskOptions {Commands=new List<QuickTaskCommand>{command}});
            using(var editor=new QuickCommandsForm())
            {
                editor.Show();Application.DoEvents();var input=(TextBox)Field(editor,"name");
                Check(input.ReadOnly&&!((CheckedListBox)Field(editor,"pets")).Enabled,"command selection is read-only");
                foreach(string locale in new[]{"en","zh-CN"})
                {
                    UiLanguage.Set(locale);
                    foreach(int width in new[]{710,790})
                    {
                        editor.Size=new Size(width,650);Application.DoEvents();
                        var add=(Button)editor.Controls.Find("AddQuickCommand",true)[0];var remove=(Button)editor.Controls.Find("RemoveQuickCommand",true)[0];var edit=(Button)editor.Controls.Find("EditQuickCommand",true)[0];
                        Check(add.Top==remove.Top&&remove.Top==edit.Top&&add.Right<=remove.Left&&remove.Right<=edit.Left,"Add/Delete/Edit stay on one row at "+width+" / "+locale);
                        var save=(Button)editor.Controls.Find("ApplyQuickCommands",true)[0];var history=(Button)editor.Controls.Find("QuickCommandsHistory",true)[0];
                        Check(save.Left==0&&history.Right>=history.Parent.ClientSize.Width-2&&save.Right<history.Left,"Save aligns left and history aligns right");
                        var pin=(CheckBox)editor.Controls.Find("TitlePinButton",true)[0];pin.Checked=true;Check(editor.TopMost,"pin enables always-on-top");pin.Checked=false;Check(!editor.TopMost,"unpin restores normal window behavior");
                        using(var image=new Bitmap(editor.Width,editor.Height)){editor.DrawToBitmap(image,new Rectangle(Point.Empty,image.Size));image.Save(Path.Combine(Program.StateDirectory,"quick-layout-"+locale+"-"+width+".png"));}
                    }
                }
                editor.GetType().GetMethod("Edit",Flags).Invoke(editor,null);Check(!input.ReadOnly,"explicit Edit unlocks fields");
                input.Text="Draft name";editor.GetType().GetMethod("Store",Flags).Invoke(editor,null);
                editor.GetType().GetMethod("LoadSelected",Flags).Invoke(editor,null);Check(input.ReadOnly,"loading a command returns to view mode");editor.Close();
            }
            var run=QuickTaskRunStore.Create(command,binding,folder,"预设词\r\n检查当前项目");
            var info=QuickTaskRunStore.StartInfo(run,false);Check(Path.GetFileName(info.FileName).Equals("wt.exe",StringComparison.OrdinalIgnoreCase)&&info.Arguments.StartsWith("-w new new-tab"),"folder task launches a separate Windows Terminal window");using(var launcher=Process.Start(info)){}
            string proof=QuickTaskRunStore.Log(run)+".tty-proof";
            Check(Until(()=>File.Exists(proof),15000),"native shortcut CLI starts in Windows Terminal");
            var tty=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(File.ReadAllText(proof));
            Check(!String.IsNullOrEmpty(Convert.ToString(tty["Terminal"]))&&!(bool)tty["Input"]&&!(bool)tty["Output"]&&(int)tty["Columns"]>0,"WT_SESSION, native input/output and console dimensions are available");
            Check(((System.Collections.IList)tty["Args"])[0].ToString()=="预设词\n检查当前项目","preset and task retain a single line break in native argv");
            Check((string)tty["DirectoryToken"]==directoryToken,"folder shortcut retains its Unicode working directory: expected "+folder+", actual "+tty["Cwd"]);
            Check(VirtualDesktopService.FindTaskTerminalWindow("AgentPalQuick-"+run.Id)!=IntPtr.Zero,"live task has its own identifiable Terminal window");
            QuickTaskRunStore.Open(run);
            Check(!File.Exists(QuickTaskRunStore.Log(run)+".exit"),"open live history activates existing Terminal without starting another session");
            File.WriteAllText(QuickTaskRunStore.Log(run)+".continue", "continue");
            Check(Until(()=>File.Exists(QuickTaskRunStore.Log(run)+".exit"),15000),"native mock session exits and is recorded");
            string text=QuickTaskRunStore.Transcript(run);
            Check(text.Contains("[工具]")&&text.Contains("Read")&&text.Contains("执行完成")&&QuickTaskRunStore.Status(run)==UiLanguage.Text("已结束"),"owned hooks retain tool process, response and final state");
            Check(File.ReadAllText(settings)==original,"selected settings stay byte-identical; hooks use a private overlay");
            Check(QuickTaskRunStore.List(command.Id).Count==1&&QuickTaskRunStore.List("other").Count==0,"history groups by command and survives reload");
            var changed=IntegrationPreferences.Load();changed.ClaudeExecutablePath="";changed.SetExecutablePath("orbit","");changed.Save();
            var resume=QuickTaskRunStore.StartInfo(run,true);Check(Path.GetFileName(resume.FileName).Equals("wt.exe",StringComparison.OrdinalIgnoreCase),"resume also uses Windows Terminal");string script=File.ReadAllText(QuickTaskRunStore.Log(run)+".ps1");
            Check(script.Contains(run.Session)&&script.Contains("--resume")&&script.Contains(run.Executable.Replace("'","''")),"resume uses the exact recorded session and executable after profile changes");
            using(var launcher=Process.Start(resume)){}Check(Until(()=>File.Exists(QuickTaskRunStore.Log(run)+".exit"),15000),"the same session can be resumed without creating another history row");
            using(var window=new QuickTaskHistoryForm(command.Id))
            {
                window.Show();Application.DoEvents();
                Check(((ListBox)Field(window,"runs")).Items.Count==1&&window.Controls.Find("ConversationQuickSwitch",true).Length==1,"history has a record sidebar and conversation switching rail");
                using(var image=new Bitmap(window.Width,window.Height)){window.DrawToBitmap(image,new Rectangle(Point.Empty,image.Size));image.Save(Path.Combine(Program.StateDirectory,"quick-history.png"));}window.Close();
            }
            using(var window=new Form())
            using(var body=new CliTranscriptTextBox {Dock=DockStyle.Fill})
            using(var rail=new ConversationRail(body){Dock=DockStyle.Right})
            {
                window.Controls.Add(body);window.Controls.Add(rail);body.BringToFront();window.Show();
                body.SetTranscript("❯ First\n[工具] Read\n● Answer\n❯ Second\nSecond response");
                Check(rail.StopCount>=3,"vertical ticks index conversation turns");
                body.Jump(0);body.SetTranscript(body.Text+"\nMore output");Check(!body.Following&&body.SelectionStart==0,"new output preserves manual reading position");
                typeof(Control).GetMethod("OnMouseDown",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(rail,new object[]{new MouseEventArgs(MouseButtons.Left,1,12,rail.Height-9,0)});Check(!body.Following&&body.SelectionStart==body.Text.IndexOf("❯ Second"),"clicking the last rail tick jumps to the matching conversation turn");
                body.Follow();Check(body.Following&&body.SelectionStart==body.TextLength,"jump-to-latest resumes following");window.Close();
            }
            var task=new ScheduledClaudeTask {Prompt="Review task",WorkingDirectory=folder};var record=new ClaudeTaskRunRecord {Transcript=text,WorkingDirectory=folder,Status="running"};
            using(var window=new ClaudeTaskRunTranscriptForm(task,record))
            {
                window.Show();Application.DoEvents();Check(window.Controls.Find("ConversationQuickSwitch",true).Length==1&&window.Controls.Find("ScheduledRunLatest",true).Length==1,"scheduled task records share CLI view, navigation rail and latest button");
                using(var image=new Bitmap(window.Width,window.Height)){window.DrawToBitmap(image,new Rectangle(Point.Empty,image.Size));image.Save(Path.Combine(Program.StateDirectory,"scheduled-history.png"));}window.Close();
            }
            Console.WriteLine("PASS quick-task history and shared scheduled transcript; no model calls. Evidence: "+Program.StateDirectory);return 0;
        }
        catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
    [System.Runtime.InteropServices.DllImport("kernel32.dll")]static extern IntPtr GetConsoleWindow();
    [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr window);
    [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]static extern int GetClassName(IntPtr window,StringBuilder value,int length);
    static bool NativeVisibleConsole(){var name=new StringBuilder(128);GetClassName(GetConsoleWindow(),name,name.Capacity);Console.WriteLine("Console class: "+name);return name.ToString()=="ConsoleWindowClass"&&IsWindowVisible(GetConsoleWindow());}
    static int Fake(string[] args)
    {
        if(Environment.GetEnvironmentVariable("AGENT_PAL_TEST_MODE")!="1")return 99;
        if(Console.IsInputRedirected||Console.IsOutputRedirected)return 98;
        string session=Arg(args,"--session-id");if(session.Length==0)session=Arg(args,"--resume");
        var serializer=new JavaScriptSerializer();
        Action<string,object> hook=(name,more)=>{
            var value=serializer.Deserialize<Dictionary<string,object>>(serializer.Serialize(more));value["session_id"]=session;
            NativeTaskHooks.Publish(name,serializer.Serialize(value));
        };
        string log=Environment.GetEnvironmentVariable("AGENT_PAL_PET_NATIVE_RUN_LOG");
        File.WriteAllText(log+".tty-proof",serializer.Serialize(new{Terminal=Environment.GetEnvironmentVariable("WT_SESSION"),Input=Console.IsInputRedirected,Output=Console.IsOutputRedirected,Columns=Console.WindowWidth,Cwd=Environment.CurrentDirectory,DirectoryToken=File.ReadAllText(Path.Combine(Environment.CurrentDirectory,"cwd-proof.txt")),Args=args,ClassicConsole=NativeVisibleConsole()}));
        Console.OutputEncoding=new UTF8Encoding(false);Console.WriteLine("\u001b[32mAgentPal · 原生 CLI 中文 English ✅\u001b[0m");Console.Write("\u001b[1A\u001b[2K原生光标更新 · Ready\n");
        var hold=Stopwatch.StartNew();while(!File.Exists(log+".continue")&&hold.ElapsedMilliseconds<10000)Thread.Sleep(30);
        hook("SessionStart",new{});hook("UserPromptSubmit",new {prompt="Inspect workspace"});hook("PreToolUse",new {tool_name="Read",tool_input=new {file_path="README.md"}});
        hook("PostToolUse",new {tool_response="Read the project overview"});hook("Stop",new {last_assistant_message="执行完成，已核对文件。"});hook("SessionEnd",new{});return 0;
    }
}
