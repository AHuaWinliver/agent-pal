// SPDX-License-Identifier: Apache-2.0
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using AgentPal;

internal static class ConversationStopTests
{
    private const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
    private static object Field(object value,string name){return value.GetType().GetField(name,Flags).GetValue(value);}
    private static object Call(object value,string name,params object[] args){return value.GetType().GetMethod(name,Flags).Invoke(value,args);}
    private static void Check(bool value,string message){if(!value)throw new Exception(message);Console.WriteLine("PASS "+message);}
    private static bool Wait(Func<bool> ready){var clock=Stopwatch.StartNew();while(!ready()&&clock.ElapsedMilliseconds<10000){Application.DoEvents();Thread.Sleep(20);}return ready();}
    private static bool Exited(int pid){try{using(var process=Process.GetProcessById(pid))return process.HasExited;}catch(ArgumentException){return true;}}
    [STAThread]private static int Main(string[] args)
    {
        if(args.Length>0&&args[0]=="--owned-child"){File.WriteAllText(args[1],Process.GetCurrentProcess().Id.ToString());Thread.Sleep(60000);return 0;}
        if(args.Length>0&&args[0]=="-p")return FakeCli();
        try
        {
            if(Environment.GetEnvironmentVariable("AGENT_PAL_TEST_MODE")!="1")throw new Exception("Isolated test mode required");
            Application.EnableVisualStyles();UiLanguage.Set("zh-CN");
            string root=Program.StateDirectory;Directory.CreateDirectory(root);
            string wrapper=Path.Combine(root,"claude.cmd");
            File.WriteAllText(wrapper,"@echo off\r\n\""+Assembly.GetExecutingAssembly().Location+"\" %*\r\nexit /b %errorlevel%\r\n");
            Environment.SetEnvironmentVariable("AGENT_PAL_TEST_CLAUDE_COMMAND",wrapper);
            string marker=Path.Combine(root,"owned-child.pid");
            using(var unrelated=Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,"--owned-child \""+Path.Combine(root,"unrelated.pid")+"\""){UseShellExecute=false,CreateNoWindow=true}))
            try
            {
                using(var pet=new PetForm())
                {
                    pet.Show();((System.Windows.Forms.Timer)Field(pet,"timer")).Stop();((System.Windows.Forms.Timer)Field(pet,"visibilityTimer")).Stop();
                    var runner=(ClaudeCliRunner)Field(pet,"claudeRunner");var form=(ActivityTrayForm)Field(pet,"activityTray");var bubble=(ReplyBubbleForm)Field(pet,"replyBubble");
                    try
                    {
                    Call(pet,"RunClaudePrompt","slow request",root);
                    Check(Wait(()=>File.Exists(marker)&&Field(pet,"currentActivity")!=null&&((ActivityRecord)Field(pet,"currentActivity")).Output.Contains("Partial response")),"real mock CLI streams a partial reply and starts an owned tool process");
                    int child=Int32.Parse(File.ReadAllText(marker));var record=(ActivityRecord)Field(pet,"currentActivity");
                    Call(pet,"ShowActivities");Application.DoEvents();
                    var send=(Button)form.Controls.Find("ConversationSendOrStop",true)[0];var input=(TextBox)Field(form,"reply");
                    Check(send.Enabled&&send.Text=="■","active owned conversation offers Stop even with an empty input");
                    form.DismissForTest();Application.DoEvents();Check(runner.IsRunning&&!unrelated.HasExited,"closing chat hides it without terminating a request or another session");
                    Call(pet,"ShowActivities");
                    var external=new ActivityRecord {Title="External",SessionId="unrelated",State="正在运行",Updated=DateTime.Now};
                    var activities=(List<ActivityRecord>)Field(pet,"activities");activities.Add(external);form.SetActivities(activities);form.SelectActivity(external);
                    Check(send.Text=="↑"&&!send.Enabled,"an unowned external conversation cannot terminate any process");
                    form.SelectActivity(record);input.Text="保留的草稿";send.PerformClick();
                    Check(record.State=="正在停止"||record.State=="已停止","stop action enters an explicit stopping state");
                    Check(!(bool)Call(pet,"StopConversation",record),"duplicate stop requests are ignored");
                    Check(Wait(()=>Field(pet,"currentActivity")==null&&!runner.IsRunning&&Exited(child)),"stopping terminates this CLI and its owned descendant, then drains completion");
                    form.FlushConversationForTest();
                    Check(record.State=="已停止"&&record.Output.Contains("Partial response")&&record.Messages.Exists(m=>m.Role=="notice"&&m.Speaker=="AgentPal"),"partial output remains and user cancellation is recorded as an AgentPal notice rather than failure");
                    Check(record.StatusDetail==null&&!unrelated.HasExited&&!(bool)Field(pet,"claudeBusy"),"cancellation clears busy/retry state and leaves unrelated processes running");
                    Check(input.Text=="保留的草稿"&&send.Enabled&&send.Text=="↑","draft survives stop and the send control becomes available again");
                    using(var image=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(image,new Rectangle(Point.Empty,image.Size));image.Save(Path.Combine(root,"conversation-stopped.png"));}
                    Check((bool)Call(pet,"RunClaudeReply",record,"finish"),"the same conversation can resume after cancellation");
                    Check(Wait(()=>Field(pet,"currentActivity")==null),"resumed conversation completes normally");
                    Check(record.State=="就绪"&&record.Output.Contains("Finished response")&&record.Messages.Exists(m=>m.Role=="notice"),"resuming retains the stopped turn and does not inherit the cancellation flag");
                    File.Delete(marker);Environment.SetEnvironmentVariable("AGENT_PAL_STOP_EMPTY","1");
                    Call(pet,"StartPetBrainInteraction","history-today",0);
                    Check(Wait(()=>File.Exists(marker)&&runner.IsRunning),"proactive request can be stopped while waiting for its first response");
                    record=(ActivityRecord)Field(pet,"currentActivity");Call(pet,"ShowActivities");form.SelectActivity(record);send.PerformClick();
                    Check(Wait(()=>Field(pet,"currentActivity")==null),"proactive cancellation completes");
                    Check(record.State=="已停止"&&!record.Output.Contains("本地备用")&&!record.Output.Contains("历史日历暂时"),"cancelling a proactive request never fabricates a fallback answer");
                    Environment.SetEnvironmentVariable("AGENT_PAL_STOP_EMPTY",null);File.Delete(marker);
                    form.DismissForTest();
                    Call(pet,"RunClaudePrompt","preview stop",root);
                    Check(Wait(()=>File.Exists(marker)&&bubble.HasReply&&bubble.Visible),"compact response preview is available during a new run");
                    ((Button)bubble.Controls.Find("ReplyStop",true)[0]).PerformClick();
                    Check(Wait(()=>Field(pet,"currentActivity")==null),"the compact preview stops the same owned request");
                    }
                    finally {runner.Stop();pet.Close();}
                }
            }
            finally{if(!unrelated.HasExited)unrelated.Kill();}
            Console.WriteLine("PASS isolated conversation cancellation; no Claude or model calls. Evidence: "+root);return 0;
        }
        catch(Exception error){Console.Error.WriteLine(error);return 1;}
    }
    private static int FakeCli()
    {
        string prompt=Console.In.ReadToEnd();
        Console.WriteLine("{\"type\":\"system\",\"subtype\":\"init\",\"session_id\":\"a9db981c-7b2e-4dc5-b210-619221c3320d\"}");Console.Out.Flush();
        if(prompt.Contains("finish")){Console.WriteLine("{\"type\":\"assistant\",\"message\":{\"content\":[{\"type\":\"text\",\"text\":\"Finished response\"}]}}");return 0;}
        string marker=Path.Combine(Program.StateDirectory,"owned-child.pid");
        Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,"--owned-child \""+marker+"\""){UseShellExecute=false,CreateNoWindow=true});
        if(Environment.GetEnvironmentVariable("AGENT_PAL_STOP_EMPTY")!="1")
        {Console.WriteLine("{\"type\":\"assistant\",\"message\":{\"content\":[{\"type\":\"text\",\"text\":\"Partial response\"}]}}");Console.Out.Flush();}
        Thread.Sleep(60000);return 0;
    }
}
