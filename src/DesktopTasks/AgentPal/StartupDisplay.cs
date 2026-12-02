// SPDX-License-Identifier: Apache-2.0
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace AgentPal
{
    internal static class StartupProgress
    {
        internal static event Action<int,string> Changed;
        internal static void Report(int percent,string stage){var handler=Changed;if(handler!=null)handler(percent,stage);}
    }
    // A separate UI loop stays responsive while the desktop UI initializes.
    // Percentages describe completed stages, not a fabricated time estimate.
    internal sealed class StartupDisplay:IDisposable
    {
        private readonly ManualResetEvent ready=new ManualResetEvent(false);
        private readonly Thread thread;
        private StartupDisplayForm window;
        private Exception error;
        private int disposed;
        internal StartupDisplay()
        {
            thread=new Thread(delegate(){try{window=new StartupDisplayForm();window.Shown+=delegate{ready.Set();};Application.Run(window);}catch(Exception ex){error=ex;ready.Set();}}){IsBackground=true,Name="AgentPal startup display"};
            thread.SetApartmentState(ApartmentState.STA);thread.Start();
            ready.WaitOne(3000);
            if(error==null&&window!=null)StartupProgress.Changed+=Update;
        }
        private void Update(int value,string text){try{if(window!=null&&!window.IsDisposed)window.BeginInvoke((Action)delegate{window.SetProgress(value,text);});}catch(InvalidOperationException){}}
        internal void Capture(string path){if(window!=null&&!window.IsDisposed)window.Invoke((Action)delegate{using(var image=new Bitmap(window.Width,window.Height)){window.DrawToBitmap(image,new Rectangle(Point.Empty,image.Size));image.Save(path);}});}
        internal int AnimationTicks {get{return window==null?0:window.AnimationTicks;}}
        internal string VersionText {get{return window.VersionText;}}
        internal int ProgressValue {get{return window.ProgressValue;}}
        internal void ShowFeature(int index){window.Invoke((Action)delegate{window.ShowFeature(index);});}
        public void Dispose(){if(Interlocked.Exchange(ref disposed,1)!=0)return;StartupProgress.Changed-=Update;try{if(window!=null&&!window.IsDisposed)window.BeginInvoke((Action)delegate{window.Close();});}catch(InvalidOperationException){}if(thread.IsAlive)thread.Join(2000);ready.Dispose();}
    }
    internal sealed class StartupDisplayForm:Form
    {
        private readonly Image[] faces=new Image[6];
        private Image mark,wordmark;
        private readonly string[] ids={"orbit","spark","moss","sun-wukong","bailong","pippin"};
        private readonly string[] names={"青衡","绯笺","苍芷","行者悟空","小白龙","小墨"};
        private readonly string[] english={"Qingheng","Feijian","Cangzhi","Wukong","Bailong","Xiaomo"};
        private readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer {Interval=80};
        private int ticks,progress,feature;
        private readonly string version="v"+Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
        private readonly string[] featureTitles={"多位伙伴，随时同行","对话与执行过程，清晰呈现","在当前文件夹，快速指派任务","定时任务与提醒，按计划进行"};
        private readonly string[] featureTitlesEn={"Your companions, always nearby","Conversations with clear progress","Assign tasks right where you work","Tasks and reminders, on your schedule"};
        private readonly string[] featureNotes={"自由切换伙伴形象，为每位伙伴绑定独立的 Claude 程序与配置。","气泡对话、实时工具过程与主动结束，让交流自然、执行可见。","通过文件夹右键快捷任务，直接以当前路径启动指定伙伴。","按指定星期和时间执行任务，用角色演绎提醒重要时刻。"};
        private readonly string[] featureNotesEn={"Switch companions and give each its own Claude executable and settings.","Chat in bubbles, follow tool activity, and stop a reply when you need to.","Use folder shortcuts to launch the right companion in the current directory.","Schedule recurring tasks and let companion performances mark important moments."};
        internal string VersionText {get{return version;}}
        internal string FeatureTitle {get{return UiLanguage.IsEnglish?featureTitlesEn[feature]:featureTitles[feature];}}
        internal int ProgressValue {get{return progress;}}
        internal void ShowFeature(int index){feature=Math.Max(0,Math.Min(3,index));Invalidate();}
        private string stage=UiLanguage.Text("正在启动 AgentPal");
        internal int AnimationTicks {get{return Volatile.Read(ref ticks);}}
        internal StartupDisplayForm()
        {
            Text=Program.ProductName;ClientSize=new Size(600,390);StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.None;
            ShowInTaskbar=false;TopMost=true;DoubleBuffered=true;BackColor=Color.FromArgb(245,246,240);Font=UiText.Font(10);
            for(int i=0;i<faces.Length;i++)using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("AgentPal.Avatar."+ids[i]+".png"))if(stream!=null)using(var image=Image.FromStream(stream))faces[i]=new Bitmap(image);
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("AgentPal.Brand.IntroMark.png"))if(stream!=null)using(var image=Image.FromStream(stream))mark=new Bitmap(image);
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("AgentPal.Brand.Wordmark.png"))if(stream!=null)using(var image=Image.FromStream(stream))wordmark=new Bitmap(image);
            timer.Tick+=delegate{int count=Interlocked.Increment(ref ticks);if(count%40==0)feature=(feature+1)%4;Invalidate();};timer.Start();
        }
        internal void SetProgress(int value,string text){if(value<progress)return;progress=Math.Max(progress,Math.Min(100,value));stage=text;Invalidate();Update();}
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            if(mark!=null)g.DrawImage(mark,new Rectangle(26,18,48,48));
            if(wordmark!=null){float h=250f*wordmark.Height/wordmark.Width;g.DrawImage(wordmark,new RectangleF(84,18+(48-h)/2,250,h));}
            else using(var title=UiText.Font(26,FontStyle.Bold))g.DrawString("AgentPal",title,Brushes.Black,mark==null?26:84,18);
            using(var pen=new Pen(Color.FromArgb(220,226,217)))g.DrawRectangle(pen,0,0,Width-1,Height-1);
            TextRenderer.DrawText(g,version,Font,new Rectangle(450,29,124,25),Color.FromArgb(88,105,94),TextFormatFlags.Right|TextFormatFlags.VerticalCenter);
            int highlight=(ticks/22)%faces.Length;
            for(int i=0;i<faces.Length;i++)
            {
                var tile=new Rectangle(24+i*92,82,86,100);
                using(var brush=new SolidBrush(i==highlight?Color.FromArgb(226,236,225):Color.FromArgb(237,240,232)))g.FillRectangle(brush,tile);
                if(faces[i]!=null)g.DrawImage(faces[i],new Rectangle(tile.Left+13,tile.Top+5,60,64));
                using(var font=UiText.Font(8))TextRenderer.DrawText(g,UiLanguage.IsEnglish?english[i]:names[i],font,new Rectangle(tile.Left,tile.Bottom-25,tile.Width,22),Color.FromArgb(54,73,62),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
            }
            var card=new Rectangle(24,198,552,112);
            using(var path=Round(card,14))using(var brush=new SolidBrush(Color.FromArgb(232,238,229)))g.FillPath(brush,path);
            DrawFeatureIcon(g,new Rectangle(40,222,48,48));
            using(var title=UiText.Font(12,FontStyle.Bold))TextRenderer.DrawText(g,FeatureTitle,title,new Rectangle(104,214,452,32),Color.FromArgb(27,57,44),TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
            using(var copy=UiText.Font(9))TextRenderer.DrawText(g,UiLanguage.IsEnglish?featureNotesEn[feature]:featureNotes[feature],copy,new Rectangle(104,251,450,48),Color.FromArgb(68,88,73),TextFormatFlags.WordBreak);
            for(int i=0;i<4;i++)using(var brush=new SolidBrush(i==feature?Color.FromArgb(35,91,72):Color.FromArgb(191,204,187)))g.FillEllipse(brush,270+i*17,319,6,6);
            using(var small=UiText.Font(9))
            {
                TextRenderer.DrawText(g,stage,small,new Rectangle(26,339,490,24),Color.FromArgb(58,77,64),TextFormatFlags.EndEllipsis);
                TextRenderer.DrawText(g,progress+"%",small,new Rectangle(520,339,54,24),Color.FromArgb(58,77,64),TextFormatFlags.Right);
            }
            using(var brush=new SolidBrush(Color.FromArgb(222,229,219)))g.FillRectangle(brush,26,372,548,5);
            using(var brush=new SolidBrush(Color.FromArgb(35,91,72)))g.FillRectangle(brush,26,372,548*progress/100,5);
        }
        private static GraphicsPath Round(Rectangle r,int radius)
        {var path=new GraphicsPath();int d=radius*2;path.AddArc(r.Left,r.Top,d,d,180,90);path.AddArc(r.Right-d,r.Top,d,d,270,90);path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);path.AddArc(r.Left,r.Bottom-d,d,d,90,90);path.CloseFigure();return path;}
        private void DrawFeatureIcon(Graphics g,Rectangle r)
        {
            using(var pen=new Pen(Color.FromArgb(47,104,80),2.4f))
            {
                pen.StartCap=pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;
                if(feature==0){g.DrawEllipse(pen,r.Left+3,r.Top+3,17,17);g.DrawEllipse(pen,r.Left+27,r.Top+9,14,14);g.DrawArc(pen,r.Left-1,r.Top+25,28,29,180,180);g.DrawArc(pen,r.Left+23,r.Top+28,24,23,180,180);}
                else if(feature==1){using(var p=Round(new Rectangle(r.Left,r.Top+2,39,27),7))g.DrawPath(pen,p);g.DrawLines(pen,new[]{new Point(r.Left+8,r.Top+30),new Point(r.Left+8,r.Top+37),new Point(r.Left+17,r.Top+30)});g.DrawLine(pen,r.Left+10,r.Top+12,r.Left+29,r.Top+12);g.DrawLine(pen,r.Left+10,r.Top+20,r.Left+23,r.Top+20);}
                else if(feature==2){g.DrawLines(pen,new[]{new Point(r.Left+2,r.Top+39),new Point(r.Left+2,r.Top+9),new Point(r.Left+18,r.Top+9),new Point(r.Left+23,r.Top+15),new Point(r.Left+45,r.Top+15),new Point(r.Left+45,r.Top+39),new Point(r.Left+2,r.Top+39)});g.DrawLines(pen,new[]{new Point(r.Left+14,r.Top+22),new Point(r.Left+21,r.Top+28),new Point(r.Left+14,r.Top+34)});g.DrawLine(pen,r.Left+26,r.Top+34,r.Left+34,r.Top+34);}
                else{g.DrawEllipse(pen,r.Left+3,r.Top+2,39,39);g.DrawLine(pen,r.Left+23,r.Top+11,r.Left+23,r.Top+23);g.DrawLine(pen,r.Left+23,r.Top+23,r.Left+33,r.Top+27);}
            }

        }
        protected override void OnMouseDown(MouseEventArgs e)
        {base.OnMouseDown(e);if(e.Y>=311&&e.Y<=334){int index=(e.X-263)/17;if(e.X>=263&&index<4)ShowFeature(index);}}
        protected override void Dispose(bool disposing){if(disposing){timer.Dispose();if(mark!=null)mark.Dispose();if(wordmark!=null)wordmark.Dispose();foreach(var face in faces)if(face!=null)face.Dispose();}base.Dispose(disposing);}
    }
}
