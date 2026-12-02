// SPDX-License-Identifier: Apache-2.0
using System;
using System.Collections;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
internal static class StartupDisplayTests
{
    [STAThread]static int Main(string[] args)
    {
        try
        {
            if(Environment.GetEnvironmentVariable("AGENT_PAL_TEST_MODE")!="1")throw new Exception("Isolated state required");
            Application.EnableVisualStyles();Form.CheckForIllegalCrossThreadCalls=true;
            var assembly=Assembly.LoadFrom(Path.GetFullPath(args[0]));
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
            var display=assembly.GetType("AgentPal.StartupDisplay");var progress=assembly.GetType("AgentPal.StartupProgress").GetMethod("Report",flags);
            var language=assembly.GetType("AgentPal.UiLanguage").GetMethod("Set",flags);
            assembly.GetType("AgentPal.UiLanguageBindings").GetMethod("Initialize",flags).Invoke(null,null);
            foreach(string locale in new[]{"en","zh-CN"})
            {
                language.Invoke(null,new object[]{locale});
                using(var session=(IDisposable)Activator.CreateInstance(display,true))
                {
                    progress.Invoke(null,new object[]{65,locale=="en"?"Restoring preferences":"正在恢复界面设置"});
                    int before=(int)display.GetProperty("AnimationTicks",flags).GetValue(session,null);
                    Thread.Sleep(350);
                    int after=(int)display.GetProperty("AnimationTicks",flags).GetValue(session,null);
                    if(after<=before)throw new Exception("Startup artwork freezes while main UI initializes");
                    display.GetMethod("Capture",flags).Invoke(session,new object[]{Path.Combine(args[1],"startup-"+locale+".png")});
                    if((string)display.GetProperty("VersionText",flags).GetValue(session,null)!="v"+assembly.GetName().Version.ToString(3))throw new Exception("Startup version does not match application");
                    progress.Invoke(null,new object[]{10,"Earlier stage"});
                    for(int feature=0;feature<4;feature++){display.GetMethod("ShowFeature",flags).Invoke(session,new object[]{feature});display.GetMethod("Capture",flags).Invoke(session,new object[]{Path.Combine(args[1],"startup-"+locale+"-feature-"+feature+".png")});}
                    if((int)display.GetProperty("ProgressValue",flags).GetValue(session,null)!=65)throw new Exception("Feature slides changed real startup progress");
                    session.Dispose(); // repeated disposal is safe, including startup failure cleanup
                }
            }
            language.Invoke(null,new object[]{"en"});
            var clock=Stopwatch.StartNew();
            using(var pet=(Form)Activator.CreateInstance(assembly.GetType("AgentPal.PetForm"),true))
            {
                long constructed=clock.ElapsedMilliseconds;
                var cache=(IDictionary)pet.GetType().GetField("layeredFrameCache",flags).GetValue(pet);
                int total=0,ready=0;foreach(DictionaryEntry pair in cache)foreach(IntPtr item in (IEnumerable)pair.Value){total++;if(item!=IntPtr.Zero)ready++;}
                if(total!=240||ready>=total)throw new Exception("Startup eagerly renders all animation handles");
                pet.Show();Application.DoEvents();
                Console.WriteLine("PASS constructor_ms="+constructed+" first_visible_ms="+clock.ElapsedMilliseconds+" cached_handles="+ready+"/"+total);
                if(!(bool)pet.GetType().GetMethod("ValidateAllCharacterAnimations",flags).Invoke(pet,null))throw new Exception("Lazy animation validation failed");
                pet.Close();
            }
            Console.WriteLine("PASS responsive bilingual startup artwork, disposal and all lazy animation frames; no model calls");return 0;
        }
        catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
