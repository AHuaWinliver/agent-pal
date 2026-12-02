// SPDX-License-Identifier: Apache-2.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;
namespace AgentPal
{
    internal sealed class CliTranscriptTextBox:UnicodeRichTextBox
    {
        internal bool Following=true;
        internal event Action NavigationChanged;
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr SendMessage(IntPtr w,uint m,IntPtr a,IntPtr b);
        internal CliTranscriptTextBox()
        {
            ReadOnly=true;DetectUrls=false;WordWrap=true;BorderStyle=BorderStyle.None;BackColor=Color.FromArgb(252,251,248);Font=new Font("Consolas",10);
            MouseWheel+=delegate{Following=false;Changed();};
            KeyDown+=delegate(object sender,KeyEventArgs e){if(e.Control&&e.KeyCode==Keys.End){Follow();e.SuppressKeyPress=true;}else if(e.KeyCode==Keys.Home||e.KeyCode==Keys.Up||e.KeyCode==Keys.PageUp){Following=false;Changed();}};
        }
        private void Changed(){if(NavigationChanged!=null)NavigationChanged();}
        internal void Follow(){Following=true;Select(TextLength,0);ScrollToCaret();Changed();}
        internal void Jump(int offset){Following=false;Select(Math.Min(offset,TextLength),0);ScrollToCaret();Changed();}
        internal void SetTranscript(string value,bool reset=false)
        {
            string text=UiText.Normalize(value??"").Replace("\r\n","\n").Replace('\r','\n');text=Regex.Replace(text,@"(?m)^\[你\] ?","❯ ");text=Regex.Replace(text,@"(?m)^\[工具\] ?","● ");text=Regex.Replace(text,@"(?m)^\[工具结果\] ?","  ↳ ");if(reset){Following=true;Text="";}if(text==Text)return;
            bool redraw=Visible&&IsHandleCreated;
            if(redraw)SendMessage(Handle,0xB,IntPtr.Zero,IntPtr.Zero);
            try {
            int first=(int)SendMessage(Handle,0xCE,IntPtr.Zero,IntPtr.Zero),start=SelectionStart,length=SelectionLength;
            int added=text.StartsWith(Text,StringComparison.Ordinal)?TextLength:0;
            if(added>0)AppendText(text.Substring(added));else Text=text;
            int line=GetLineFromCharIndex(added);string[] lines=Lines;
            for(int i=line;i<lines.Length;i++)
            {
                int index=GetFirstCharIndexFromLine(i);if(index<0)continue;
                Select(index,lines[i].Length);
                SelectionColor=lines[i].StartsWith("● ")||lines[i].StartsWith("  ↳")||lines[i].StartsWith("[工具")||lines[i].StartsWith("[Tool")?Color.FromArgb(135,80,41):lines[i].StartsWith("❯")||lines[i].StartsWith("[你]")?Color.FromArgb(36,110,80):lines[i].Contains("失败")||lines[i].Contains("[Error")?Color.FromArgb(171,54,42):Color.FromArgb(43,48,45);
            }
            if(Following)Follow();else{Select(Math.Min(start,TextLength),Math.Min(length,Math.Max(0,TextLength-start)));int now=(int)SendMessage(Handle,0xCE,IntPtr.Zero,IntPtr.Zero);SendMessage(Handle,0xB6,IntPtr.Zero,new IntPtr(first-now));}
            }finally{if(redraw){SendMessage(Handle,0xB,new IntPtr(1),IntPtr.Zero);Invalidate();}}
        }
    }
    internal sealed class ConversationRail:Control
    {
        private readonly CliTranscriptTextBox text;
        private readonly List<int> stops=new List<int>();
        private readonly ToolTip tip=new ToolTip();
        private int active=-1;
        internal int StopCount {get{return stops.Count;}}
        internal ConversationRail(CliTranscriptTextBox body)
        {
            text=body;Name="ConversationQuickSwitch";Width=24;Cursor=Cursors.Hand;DoubleBuffered=true;BackColor=Color.FromArgb(248,249,246);AccessibleName=UiLanguage.Text("对话快捷切换条");
            text.TextChanged+=Rebuild;text.SelectionChanged+=SelectionChanged;
            MouseMove+=delegate(object sender,MouseEventArgs e){int index=Index(e.Y);string value=index<0?"":UiText.TailTextElements(text.Text.Substring(stops[index],Math.Min(160,text.TextLength-stops[index])).Split('\n')[0],60);if(tip.GetToolTip(this)!=value)tip.SetToolTip(this,value);};
            MouseDown+=delegate(object sender,MouseEventArgs e){int index=Index(e.Y);if(index>=0)text.Jump(stops[index]);};Rebuild(null,EventArgs.Empty);
        }
        private void SelectionChanged(object sender,EventArgs e){active=-1;for(int i=0;i<stops.Count;i++)if(stops[i]<=text.SelectionStart)active=i;Invalidate();}
        private void Rebuild(object sender,EventArgs e)
        {
            stops.Clear();string[] lines=text.Lines;int offset=0;
            foreach(string line in lines)
            {
                if(stops.Count<1500&&(offset==0||line.StartsWith("❯")||line.StartsWith("[你]")||line.StartsWith("●")||line.StartsWith("[本轮结束")||line.StartsWith("任务：")||line.StartsWith("Claude 回复：")||line.StartsWith("Task:")||line.StartsWith("Claude reply:")))stops.Add(offset);
                offset+=line.Length+1;
            }
            SelectionChanged(null,EventArgs.Empty);
        }
        private int Index(int y){return stops.Count==0?-1:Math.Max(0,Math.Min(stops.Count-1,(y-8)*stops.Count/Math.Max(1,Height-16)));}
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);for(int i=0;i<stops.Count;i++){float y=8+(i+.5f)*Math.Max(1,Height-16)/stops.Count;using(var pen=new Pen(i==active?Color.FromArgb(40,110,80):Color.FromArgb(174,183,174),i==active?3:1))e.Graphics.DrawLine(pen,i==active?4:9,y,18,y);}
        }
        protected override void Dispose(bool disposing){if(disposing){text.TextChanged-=Rebuild;text.SelectionChanged-=SelectionChanged;tip.Dispose();}base.Dispose(disposing);}
    }
}
