// SPDX-License-Identifier: Apache-2.0
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;
namespace AgentPal
{
    internal sealed class QuickTaskRun
    {
        public string Id="",CommandId="",Command="",CompanionId="",Companion="",Directory="",Prompt="",Executable="",Settings="",Session="",Started="",TeamRun="",Error="";
        public bool Team;
        public bool Background,BackgroundFinished;
        public string BackgroundJobName="",BackgroundJobId="",BackgroundStatus="";
        public override string ToString(){return Companion+" · "+Started+"\n"+Directory;}
    }
    internal static class QuickTaskRunStore
    {
        internal static string Root {get{return Path.Combine(Program.StateDirectory,"quick-task-history");}}
        internal static string PathFor(string id){Guid value;if(!Guid.TryParseExact(id,"N",out value))throw new ArgumentException("Invalid run ID");return Path.Combine(Root,id+".json");}
        internal static string Log(QuickTaskRun run){PathFor(run.Id);return Path.Combine(Program.StateDirectory,"scheduled-task-runs",run.Id+".quick.log");}
        internal static void Save(QuickTaskRun run){WorkshopFiles.Save(PathFor(run.Id),run);}
        internal static List<QuickTaskRun> List(string command)
        {
            var result=new List<QuickTaskRun>();if(!System.IO.Directory.Exists(Root))return result;
            foreach(string file in System.IO.Directory.GetFiles(Root,"*.json"))
            {
                try{if(new FileInfo(file).Length>65536)continue;var run=WorkshopFiles.Load<QuickTaskRun>(file);if(run==null||run.Error==null||run.CompanionId==null||run.Session==null||run.Prompt==null||!QuickTaskCommands.ValidId(run.CommandId)||String.IsNullOrWhiteSpace(run.Directory)||PathFor(run.Id)!=file)continue;if(command==null||run.CommandId==command)result.Add(run);}catch{}
            }
            result.Sort((a,b)=>String.CompareOrdinal(b.Started,a.Started));return result;
        }
        internal static QuickTaskRun Create(QuickTaskCommand command,QuickTaskBinding binding,string directory,string task,bool background=false)
        {
            if(String.IsNullOrWhiteSpace(task)||task.Length>(binding.IsTeam?4000:8000))throw new ArgumentException("Invalid quick-task prompt length");
            var run=new QuickTaskRun {Id=Guid.NewGuid().ToString("N"),CommandId=command.Id,Command=command.Name,CompanionId=binding.Id,Companion=binding.Name,Directory=QuickTaskCommands.ResolveDirectory(directory,false),Prompt=task,Started=DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"),Team=binding.IsTeam};
            run.Session=Guid.NewGuid().ToString("D");
            if(background){if(binding.IsTeam)throw new ArgumentException("Native BG requires a single companion");run.Background=true;run.Session="";run.BackgroundJobName="agent-pal-quick-"+run.Id;}
            if(!binding.IsTeam){run.Executable=ClaudeCliRunner.RequireClaudeCommand(binding.Id);run.Settings=ClaudeSettingsFile.CurrentPath(binding.Id);}
            Save(run);return run;
        }
        internal static void Launch(QuickTaskCommand command,QuickTaskBinding binding,string directory,string task,bool background=false)
        {
            var run=Create(command,binding,directory,task,background);
            try
            {
                if(binding.IsTeam){run.TeamRun=QuickTeamTasks.Submit(command,binding,directory,task);Save(run);return;}
                if(background){QuickTaskBackground.RequireSupport(run);Process.Start(QuickTaskBackground.StartInfo(run));return;}
                Process.Start(StartInfo(run,false));
            }
            catch(Exception ex){run.Error=ex.Message;Save(run);throw;}
        }
        internal static ProcessStartInfo StartInfo(QuickTaskRun run,bool resume)
        {
            Guid session;if(!Guid.TryParse(run.Session,out session))throw new ArgumentException("Invalid session ID");
            QuickTaskCommands.ResolveDirectory(run.Directory,false);
            PetForm.FindWindowsTerminal(); // Fail explicitly rather than opening a classic console.
            string log=Log(run);System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(log));
            string token=run.Id,overlay=log+".native-settings.json";
            if(!File.Exists(overlay))overlay=NativeTaskHooks.CreateSessionSettings(run.Settings,log);
            WorkshopFiles.Save(log+".interactive",new {Token=token,TaskId=run.Id,SessionId=run.Session});
            var info=PetForm.BuildTerminalStartInfo(run.Directory,run.CompanionId,resume?null:run.Prompt,overlay,run.Session,resume,IntegrationPreferences.ValidateExecutable(run.Executable));
            // Use the snapshotted executable, not a subsequently edited profile.
            string script=Encoding.Unicode.GetString(Convert.FromBase64String(info.Arguments.Substring(info.Arguments.IndexOf("-EncodedCommand ")+16)));
            script="$Host.UI.RawUI.WindowTitle='AgentPalQuick-"+run.Id+"'; $env:AGENT_PAL_PET_INTERNAL_TASK_ID='"+run.Id+"'; $env:AGENT_PAL_PET_NATIVE_RUN_LOG='"+log.Replace("'","''")+"'; $env:AGENT_PAL_PET_NATIVE_RUN_TOKEN='"+run.Id+"'; "+
                "Add-Type -TypeDefinition 'using System;using System.Runtime.InteropServices;public class QuickConsole{[DllImport(\"kernel32.dll\")]public static extern IntPtr GetConsoleWindow();}'; "+
                "[IO.File]::WriteAllText('"+log.Replace("'","''")+".window',([QuickConsole]::GetConsoleWindow().ToInt64().ToString()+'|'+$PID+'|'+[Diagnostics.Process]::GetCurrentProcess().StartTime.ToUniversalTime().Ticks)); "+
                "try { "+script+" } catch { [IO.File]::AppendAllText('"+log.Replace("'","''")+"',([string]$_)+[Environment]::NewLine); throw } finally { [IO.File]::WriteAllText('"+log.Replace("'","''")+".exit',[string]$LASTEXITCODE) }";
            string file=log+".ps1";File.WriteAllText(file,script,new UTF8Encoding(true));
            if(File.Exists(log+".exit"))File.Delete(log+".exit");
            return PetForm.BuildTaskTerminalStartInfo(run.Directory,"AgentPalQuick-"+run.Id,file,false);
        }
        internal static string Tail(string file)
        {
            if(!File.Exists(file))return "";
            try{using(var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){if(stream.Length>180000)stream.Seek(-180000,SeekOrigin.End);using(var reader=new StreamReader(stream,Encoding.UTF8))return reader.ReadToEnd();}}catch(IOException){return "";}
        }
        internal static string Status(QuickTaskRun run)
        {
            if(run.Error.Length>0)return UiLanguage.Text("失败");
            if(run.Background)return run.BackgroundStatus.Length>0?UiLanguage.Text(run.BackgroundStatus):(UiLanguage.IsEnglish?"Native BG starting":"正在创建原生 BG 任务");
            if(run.Team){var match=Team(run);return match==null?UiLanguage.Text("等待记录"):match.Status;}
            if(File.Exists(Log(run)+".exit"))return Tail(Log(run)+".exit").Trim()=="0"?UiLanguage.Text("已结束"):UiLanguage.Text("失败");
            if(File.Exists(Log(run)+".window")&&!LauncherAlive(run))return UiLanguage.Text("会话窗口已关闭");
            var state=Tail(Log(run)+".state").Split('\n');return state.Length>0&&state[0].Length>0?state[0].Trim():(LauncherAlive(run)?UiLanguage.Text("原生 CLI 运行中，等待会话事件"):UiLanguage.Text("正在启动"));
        }
        private static SectRun Team(QuickTaskRun run){return WorkshopFiles.Load<WorkshopData>(QuickTeamTasks.WorkshopPath).History.Find(item=>item.Id==run.TeamRun);}
        internal static string Transcript(QuickTaskRun run)
        {
            if(run.Background)return "❯ "+run.Prompt+"\r\n\r\n"+Status(run)+"\r\nCLI job: "+run.BackgroundJobId+"\r\nCLI session: "+run.Session+"\r\nclaude agents --all\r\n"+(run.BackgroundJobId.Length>0?"claude attach "+run.BackgroundJobId+"\r\n":"")+UiLanguage.Text("完整对话由 Claude Code 保存；AgentPal 仅记录调度和运行状态。请使用相同的 Claude 程序及配置在 CLI 中查看或接续。")+"\r\n"+Tail(Log(run))+(run.Error.Length>0?"\r\n[Error] "+run.Error:"");
            string text="❯ "+run.Prompt+"\r\n\r\n";
            if(!run.Team&&Tail(Log(run)).Contains("[你]"))text="";
            if(run.Team){var match=Team(run);if(match!=null)foreach(var step in match.Steps)text+="\r\n● "+step.Member+" · "+step.Status+"\r\n"+step.Output;}
            else text+=Tail(Log(run));
            return text+(run.Error.Length>0?"\r\n[执行失败] "+run.Error:"");
        }
        internal static bool LauncherAlive(QuickTaskRun run)
        {
            try{var parts=Tail(Log(run)+".window").Split('|');using(var p=Process.GetProcessById(Int32.Parse(parts[1])))return !p.HasExited&&p.StartTime.ToUniversalTime().Ticks==Int64.Parse(parts[2]);}catch{return false;}
        }
        [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr window);
        [DllImport("user32.dll")]static extern bool ShowWindow(IntPtr window,int command);
        [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")]static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")]static extern bool FlashWindow(IntPtr window,bool invert);
        internal static void Open(QuickTaskRun run)
        {
            if(run.Background){Process.Start(QuickTaskBackground.Attach(run));return;}
            if(run.Team)throw new InvalidOperationException(UiLanguage.Text("团队对话请在 Agent 执行记录中查看。"));
            string log=Log(run);
            if(File.Exists(log+".window")&&!File.Exists(log+".exit")&&LauncherAlive(run))
            {
                var parts=Tail(log+".window").Split('|');
                try{using(var process=Process.GetProcessById(Int32.Parse(parts[1]))){if(process.StartTime.ToUniversalTime().Ticks!=Int64.Parse(parts[2]))throw new Exception();var window=VirtualDesktopService.FindTaskTerminalWindow("AgentPalQuick-"+run.Id);if(window==IntPtr.Zero)window=new IntPtr(Int64.Parse(parts[0]));if(IsWindowVisible(window)){if(IsIconic(window))ShowWindow(window,9);if(!SetForegroundWindow(window))FlashWindow(window,true);return;}}}catch{}
                throw new InvalidOperationException(UiLanguage.Text("原对话窗口暂不可用，请先在任务栏确认其状态，避免重复接续。"));
            }
            if(!File.Exists(log+".exit")&&!File.Exists(log+".state"))throw new InvalidOperationException(UiLanguage.Text("会话尚未启动完成，请稍后重试。"));
            Process.Start(StartInfo(run,true));
        }
    }
}
