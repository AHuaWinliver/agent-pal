// SPDX-License-Identifier: Apache-2.0
using System;using System.IO;using System.Text;using System.Diagnostics;using System.Collections.Generic;
namespace AgentPal
{
    internal static class QuickTaskBackground
    {
        private static BackgroundTaskSupervisor supervisor;
        private static readonly HashSet<string> tracked=new HashSet<string>();
        private static DateTime next;
        internal static string Settings(QuickTaskRun run){return QuickTaskRunStore.Log(run)+".bg-profile.json";}
        private static string LaunchSettings(QuickTaskRun run){return QuickTaskRunStore.Log(run)+".bg-settings.json";}
        internal static void RequireSupport(QuickTaskRun run)
        {
            string help=BackgroundTaskSupervisor.Query(run.Executable,"--help",run.Directory,run.Settings);
            string agents=BackgroundTaskSupervisor.Query(run.Executable,"agents --help",run.Directory,run.Settings);
            if(!help.Contains("--bg")||!agents.Contains("--json")||!agents.Contains("--all"))throw new InvalidOperationException(UiLanguage.IsEnglish?"This CLI does not support native BG with agents --json --all.":"此 CLI 不支持原生 BG 及 agents --json --all，请使用交互模式或更新 CLI。");
        }
        internal static ProcessStartInfo StartInfo(QuickTaskRun run)
        {
            QuickTaskRunStore.PathFor(run.Id);
            if(!run.Background||run.BackgroundJobName!="agent-pal-quick-"+run.Id)throw new ArgumentException("Invalid native BG ownership");
            string log=QuickTaskRunStore.Log(run);Directory.CreateDirectory(Path.GetDirectoryName(log));
            var selected=ClaudeSettingsFile.Read(run.Settings);WorkshopFiles.Save(Settings(run),selected);object value;
            var env=selected.TryGetValue("env",out value)?value as Dictionary<string,object>:null;if(env==null)env=new Dictionary<string,object>();
            env["AGENT_PAL_PET_INTERNAL_TASK_ID"]=run.Id;env["AGENT_PAL_PET_MANAGED_SESSION"]="1";env["AGENT_PAL_PET_NATIVE_RUN_LOG"]="";env["AGENT_PAL_PET_NATIVE_RUN_TOKEN"]="";selected["env"]=env;WorkshopFiles.Save(LaunchSettings(run),selected);
            // Reuse the native argv path: Unicode, one line break and npm wrappers
            // receive exactly the same visible request as interactive quick tasks.
            var native=PetForm.BuildTerminalStartInfo(run.Directory,run.CompanionId,run.Prompt,LaunchSettings(run),null,false,run.Executable," --bg --name "+QuickTaskLaunch.QuoteArgument(run.BackgroundJobName));
            string script=Encoding.Unicode.GetString(Convert.FromBase64String(native.Arguments.Substring(native.Arguments.IndexOf("-EncodedCommand ")+16)));
            string path=log.Replace("'","''");
            script="$code=1;try { $ErrorActionPreference='Stop';Remove-Item Env:AGENT_PAL_PET_NATIVE_RUN_LOG,Env:AGENT_PAL_PET_NATIVE_RUN_TOKEN -ErrorAction SilentlyContinue;$env:AGENT_PAL_PET_INTERNAL_TASK_ID='"+run.Id+"';"+script+";$code=$LASTEXITCODE; if($null -eq $code){$code=1} } catch { [IO.File]::AppendAllText('"+path+"',([string]$_)+[Environment]::NewLine);$code=1 } finally { [IO.File]::WriteAllText('"+path+".dispatch-exit.tmp',[string][int]$code);[IO.File]::Move('"+path+".dispatch-exit.tmp','"+path+".dispatch-exit') }; if($code -ne 0 -and $env:AGENT_PAL_TEST_MODE -ne '1'){[void](Read-Host 'Native BG creation failed. Press Enter to close')}; exit $code";
            string file=log+".bg.ps1";File.WriteAllText(file,script,new UTF8Encoding(true));
            return PetForm.BuildTaskTerminalStartInfo(run.Directory,"AgentPal BG · "+run.Id,file,false);
        }
        internal static void Poll(bool test=false)
        {
            if(!test&&Environment.GetEnvironmentVariable("AGENT_PAL_TEST_MODE")=="1")return;
            if(DateTime.UtcNow<next)return;next=DateTime.UtcNow.AddSeconds(5);
            try
            {
                foreach(var run in QuickTaskRunStore.List(null))
                {
                    if(!run.Background||run.BackgroundFinished||run.Error.Length>0||tracked.Contains(run.Id))continue;
                    if(supervisor==null)supervisor=new BackgroundTaskSupervisor();tracked.Add(run.Id);
                    supervisor.Track(new BackgroundTaskWatch {JobName=run.BackgroundJobName,JobId=run.BackgroundJobId,Command=run.Executable,SettingsPath=File.Exists(Settings(run))?Settings(run):run.Settings,Directory=run.Directory,LogPath=QuickTaskRunStore.Log(run),Update=delegate(BackgroundSessionSnapshot state)
                    {
                        try{var current=WorkshopFiles.Load<QuickTaskRun>(QuickTaskRunStore.PathFor(run.Id));if(state.JobId.Length>0)current.BackgroundJobId=state.JobId;if(state.SessionId.Length>0)current.Session=state.SessionId;current.BackgroundStatus=state.Status;current.BackgroundFinished=state.Finished;QuickTaskRunStore.Save(current);}
                        catch(IOException){}catch(UnauthorizedAccessException){}
                    }});
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}
        }
        internal static ProcessStartInfo Attach(QuickTaskRun run)
        {
            if(!BackgroundTaskSupervisor.ValidJobId(run.BackgroundJobId))throw new InvalidOperationException(UiLanguage.IsEnglish?"Native BG is not registered yet. Try again shortly.":"原生 BG 任务尚未登记，请稍后重试。");
            string settings=File.Exists(Settings(run))?Settings(run):run.Settings;
            string script="Remove-Item Env:AGENT_PAL_PET_NATIVE_RUN_LOG,Env:AGENT_PAL_PET_NATIVE_RUN_TOKEN -ErrorAction SilentlyContinue;$env:AGENT_PAL_PET_INTERNAL_TASK_ID='"+run.Id+"'; Set-Location -LiteralPath '"+run.Directory.Replace("'","''")+"'; "+ClaudeSettingsFile.PowerShellSetup(settings,run.Executable)+"& '"+run.Executable.Replace("'","''")+"' attach '"+run.BackgroundJobId+"'"+(settings.Length>0?" --settings $agentPalSettings":"");
            return PetForm.BuildTaskTerminalCommand(run.Directory,"AgentPal BG · "+run.BackgroundJobId,"-NoLogo -NoProfile -NoExit -EncodedCommand "+Convert.ToBase64String(Encoding.Unicode.GetBytes(script)));
        }
        internal static void Stop(){if(supervisor!=null){supervisor.Dispose();supervisor=null;}tracked.Clear();next=DateTime.MinValue;}
    }
}
