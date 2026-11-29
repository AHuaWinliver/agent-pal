// SPDX-License-Identifier: Apache-2.0
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace AgentPal
{
    // Index names only. Opening the editor never executes a skill or changes configuration.
    internal static class QuickTaskCompletion
    {
        internal static string[] Load(string directory,string characterId)
        {
            var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string home=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string config=Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR");
            var preferences=IntegrationPreferences.Load();
            try
            {
                var settings=ClaudeSettingsFile.Read(preferences.EffectiveSettingsPathFor(characterId));
                object env,value;
                if(settings.TryGetValue("env",out env)&&env is Dictionary<string,object> &&
                    ((Dictionary<string,object>)env).TryGetValue("CLAUDE_CONFIG_DIR",out value)&&value!=null)config=Convert.ToString(value);
            }
            catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
            if(String.IsNullOrWhiteSpace(config))config=Path.Combine(home,".claude");
            else
            {
                if(config=="~")config=home;
                else if(config.StartsWith("~/")||config.StartsWith("~\\"))config=Path.Combine(home,config.Substring(2));
                if(!Path.IsPathRooted(config))config=Path.Combine(directory,config);
            }
            ReadRoot(config,names);
            // Claude also discovers project definitions in ancestor directories.
            try{for(var current=new DirectoryInfo(directory);current!=null;current=current.Parent)ReadRoot(Path.Combine(current.FullName,".claude"),names);}
            catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
            var result=new List<string>(names);result.Sort(StringComparer.OrdinalIgnoreCase);return result.ToArray();
        }
        private static void ReadRoot(string root,HashSet<string> names)
        {
            int budget=512;
            Scan(Path.Combine(root,"commands"),"",0,false,names,ref budget);
            Scan(Path.Combine(root,"skills"),"",0,true,names,ref budget);
        }
        private static void Scan(string path,string prefix,int depth,bool skills,HashSet<string> names,ref int budget)
        {
            if(depth>5||budget--<=0)return;
            try
            {
                if(!Directory.Exists(path)||(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)return;
                foreach(string file in Directory.GetFiles(path,"*.md"))
                {
                    if(budget--<=0)return;
                    if((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)continue;
                    string name;
                    if(skills)
                    {
                        if(!String.Equals(Path.GetFileName(file),"SKILL.md",StringComparison.OrdinalIgnoreCase))continue;
                        name=new DirectoryInfo(path).Name;
                        if(new FileInfo(file).Length<=65536)
                        {
                            string text=File.ReadAllText(file);
                            if(text.StartsWith("---"))
                            {
                                int end=text.IndexOf("\n---",3,StringComparison.Ordinal);
                                if(end>0)
                                {
                                    var match=Regex.Match(text.Substring(3,end-3),@"(?m)^name:\s*['""]?([^\r\n'"" ]+)['""]?\s*$");
                                    if(match.Success)name=match.Groups[1].Value;
                                }
                            }
                        }
                    }
                    else name=prefix+Path.GetFileNameWithoutExtension(file);
                    if(name.Length<=120&&Regex.IsMatch(name,@"\A[\p{L}\p{N}_:-]+\z"))names.Add("/"+name);
                }
                foreach(string child in Directory.GetDirectories(path))
                {
                    if(budget<=0)return;
                    Scan(child,skills?"":prefix+Path.GetFileName(child)+":",depth+1,skills,names,ref budget);
                }
            }
            catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
        }
        internal static bool Token(string text,int caret,out int start,out string token)
        {
            start=Math.Max(0,Math.Min(caret,text.Length));token="";
            while(start>0&&!Char.IsWhiteSpace(text[start-1]))start--;
            token=text.Substring(start,Math.Max(0,Math.Min(caret,text.Length)-start));
            return token.StartsWith("/")&&token.IndexOf('\\')<0&&token.IndexOf('/',1)<0;
        }
    }
    internal sealed class QuickTaskCompletionView:IDisposable
    {
        private readonly ChineseInputTextBox input;
        private readonly ListBox choices=new ListBox {Name="QuickTaskCompletions",Visible=false,IntegralHeight=false,TabStop=false};
        private readonly Timer timer=new Timer {Interval=120};
        private readonly string[] names;
        private bool editing;
        internal QuickTaskCompletionView(ChineseInputTextBox input,Control card,string directory,string characterId)
        {
            this.input=input;names=QuickTaskCompletion.Load(directory,characterId);
            choices.Dock=DockStyle.Bottom;choices.Height=90;choices.Font=input.Font;card.Controls.Add(choices);
            input.CompletionKey=Key;
            input.TextChanged+=Changed;input.KeyUp+=KeyUp;input.CompositionChanged+=Composition;
            input.LostFocus+=LostFocus;
            choices.MouseClick+=delegate{Accept();input.Focus();};
            timer.Tick+=delegate{timer.Stop();Refresh();};
        }
        private void LostFocus(object sender,EventArgs e){if(!choices.Focused)choices.Hide();}
        private void Composition(){choices.Hide();timer.Stop();timer.Start();}
        private void Changed(object sender,EventArgs e){if(editing)return;timer.Stop();timer.Start();}
        private void KeyUp(object sender,KeyEventArgs e){if(e.KeyCode!=Keys.Up&&e.KeyCode!=Keys.Down&&e.KeyCode!=Keys.Escape)Changed(sender,e);}
        private void Refresh()
        {
            if(editing||input.IsComposing||!input.Focused||input.SelectionLength>0){choices.Hide();return;}
            int start;string token;choices.Items.Clear();
            if(QuickTaskCompletion.Token(input.Text,input.SelectionStart,out start,out token))
                foreach(string name in names)if(name.StartsWith(token,StringComparison.OrdinalIgnoreCase))choices.Items.Add(name);
            choices.Visible=choices.Items.Count>0;if(choices.Visible){choices.SelectedIndex=0;input.BringToFront();}
        }
        private bool Key(Keys key)
        {
            if(key==Keys.Tab){if(!choices.Visible)Refresh();if(choices.Visible){Accept();return true;}return false;}
            if(!choices.Visible)return false;
            if(key==Keys.Escape){choices.Hide();timer.Stop();return true;}
            if(key==Keys.Enter){Accept();return true;}
            if(key==Keys.Up||key==Keys.Down){choices.SelectedIndex=(choices.SelectedIndex+(key==Keys.Up?-1:1)+choices.Items.Count)%choices.Items.Count;return true;}
            return false;
        }
        private void Accept()
        {
            if(choices.SelectedItem==null||input.IsComposing)return;
            int start;string token;if(!QuickTaskCompletion.Token(input.Text,input.SelectionStart,out start,out token))return;
            string value=(string)choices.SelectedItem;
            if(input.TextLength-token.Length+value.Length+1>input.MaxLength)return;
            editing=true;
            try{input.Select(start,token.Length);input.SelectedText=value+" ";choices.Hide();timer.Stop();}
            finally{editing=false;}
        }
        public void Dispose(){timer.Dispose();input.CompletionKey=null;input.TextChanged-=Changed;input.KeyUp-=KeyUp;input.CompositionChanged-=Composition;input.LostFocus-=LostFocus;choices.Dispose();}
    }
}
