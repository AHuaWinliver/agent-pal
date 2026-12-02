// SPDX-License-Identifier: Apache-2.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace AgentPal
{
    internal sealed class QuickTaskHistoryForm:AppWindow
    {
        private readonly ListBox runs=new ListBox {Name="QuickRunList",Dock=DockStyle.Fill,IntegralHeight=false,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=74,BorderStyle=BorderStyle.None};
        private readonly CliTranscriptTextBox process=new CliTranscriptTextBox {Name="QuickRunProcess",Dock=DockStyle.Fill,ReadOnly=true,BorderStyle=BorderStyle.None,BackColor=Color.FromArgb(252,251,248),WordWrap=true,DetectUrls=false};
        private readonly Label heading=new Label {Dock=DockStyle.Fill,AutoEllipsis=true};
        private readonly Button latest=new Button {Name="QuickRunLatest",Text=UiLanguage.Text("跳到最新内容"),AutoSize=true};
        private readonly Button open=new Button {Name="QuickRunOpen",Text=UiLanguage.Text("打开对应对话"),AutoSize=true};
        private readonly CheckBox all=new CheckBox {Text=UiLanguage.Text("全部任务"),AutoSize=true};
        private readonly Timer timer=new Timer {Interval=1000};
        private readonly string command;
        private readonly TextBox search=new TextBox {Dock=DockStyle.Fill,Name="QuickRunSearch"};
        private readonly Dictionary<string,string> rowText=new Dictionary<string,string>();
        private readonly Dictionary<string,string> statuses=new Dictionary<string,string>();
        private bool following=true,refreshingList;
        private string shown="",selected="";
        private readonly Dictionary<string,Image> portraits=new Dictionary<string,Image>();
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr SendMessage(IntPtr w,uint msg,IntPtr a,IntPtr b);
        internal QuickTaskHistoryForm(string commandId)
        {
            command=commandId;Font=UiText.Font(9.5f);Text=UiLanguage.Text("快捷任务执行记录");Name="QuickTaskHistoryWindow";Icon=AppIcon.WindowIcon;ClientSize=new Size(1000,680);MinimumSize=new Size(760,520);StartPosition=FormStartPosition.CenterScreen;
            var layout=new TableLayoutPanel {Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Padding=new Padding(16)};layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,270));layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            var sidebar=new TableLayoutPanel {Dock=DockStyle.Fill,RowCount=3};sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute,32));sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute,32));sidebar.RowStyles.Add(new RowStyle(SizeType.Percent,100));sidebar.Controls.Add(all,0,0);sidebar.Controls.Add(search,0,1);sidebar.Controls.Add(runs,0,2);
            search.AccessibleName="Search task summary / task ID";search.TextChanged+=delegate{Reload();};
            var detail=new TableLayoutPanel {Dock=DockStyle.Fill,RowCount=3,Padding=new Padding(14,0,0,0)};detail.RowStyles.Add(new RowStyle(SizeType.Absolute,88));detail.RowStyles.Add(new RowStyle(SizeType.Percent,100));detail.RowStyles.Add(new RowStyle(SizeType.Absolute,42));
            var actions=new FlowLayoutPanel {Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft};actions.Controls.Add(latest);actions.Controls.Add(open);
            var retry=new Button {Text=UiLanguage.IsEnglish?"Regenerate summary":"重新生成简介",AutoSize=true};actions.Controls.Add(retry);retry.Click+=delegate{var run=runs.SelectedItem as QuickTaskRun;if(run!=null){QuickTaskIndex.Retry(run);QuickTaskIndex.Poll();RefreshDetail();}};
            var indexing=new CheckBox {Text=UiLanguage.IsEnglish?"AI index":"AI 自动索引",AutoSize=true,Checked=QuickTaskIndex.Enabled};actions.Controls.Add(indexing);indexing.CheckedChanged+=delegate{QuickTaskIndex.Enabled=indexing.Checked;};
            var stream=new Panel {Dock=DockStyle.Fill};var rail=new ConversationRail(process){Dock=DockStyle.Right};stream.Controls.Add(process);stream.Controls.Add(rail);process.BringToFront();
            detail.Controls.Add(heading,0,0);detail.Controls.Add(stream,0,1);detail.Controls.Add(actions,0,2);layout.Controls.Add(sidebar,0,0);layout.Controls.Add(detail,1,0);Controls.Add(layout);
            runs.SelectedIndexChanged+=delegate{if(refreshingList)return;selected="";following=true;RefreshDetail();};runs.DoubleClick+=delegate{Open();};runs.DrawItem+=DrawRun;
            all.Checked=command==null;all.CheckedChanged+=delegate{Reload();};
            process.NavigationChanged+=delegate{following=process.Following;latest.Enabled=!following;};
            latest.Click+=delegate{following=true;Jump();};open.Click+=delegate{Open();};timer.Tick+=delegate{Reload();};
            KeyPreview=true;KeyDown+=delegate(object sender,KeyEventArgs e){if(e.Control&&(e.KeyCode==Keys.PageDown||e.KeyCode==Keys.PageUp)&&runs.Items.Count>0){e.SuppressKeyPress=true;runs.SelectedIndex=(Math.Max(0,runs.SelectedIndex)+(e.KeyCode==Keys.PageDown?1:runs.Items.Count-1))%runs.Items.Count;}};
            Reload();timer.Start();UiLanguageBindings.Apply(this);
        }
        private void Reload()
        {
            QuickTaskBackground.Poll();
            var previous=runs.SelectedItem as QuickTaskRun;var items=QuickTaskRunStore.List(all.Checked?null:command);
            string query=search.Text.Trim();if(query.Length>0)items.RemoveAll(run=>{var index=QuickTaskIndex.Read(run);return (index.Title+" "+index.Summary+" "+run.Id+" "+run.Session+" "+run.BackgroundJobId+" "+run.Directory+" "+run.Companion+" "+run.Prompt).IndexOf(query,StringComparison.OrdinalIgnoreCase)<0;});
            bool changed=items.Count!=runs.Items.Count;
            if(!changed)for(int i=0;i<items.Count;i++)if(items[i].Id!=((QuickTaskRun)runs.Items[i]).Id){changed=true;break;}
            refreshingList=true;
            if(changed){runs.BeginUpdate();runs.Items.Clear();foreach(var item in items)runs.Items.Add(item);int index=previous==null?-1:items.FindIndex(x=>x.Id==previous.Id);runs.SelectedIndex=items.Count==0?-1:Math.Max(0,index);runs.EndUpdate();}
            else{for(int i=0;i<items.Count;i++){var old=(QuickTaskRun)runs.Items[i];old.Error=items[i].Error;old.TeamRun=items[i].TeamRun;old.BackgroundJobId=items[i].BackgroundJobId;old.BackgroundStatus=items[i].BackgroundStatus;old.BackgroundFinished=items[i].BackgroundFinished;old.Session=items[i].Session;}}
            refreshingList=false;
            for(int i=0;i<items.Count;i++){var item=items[i];var synopsis=QuickTaskIndex.Read(item);string status=QuickTaskRunStore.Status(item),display=status+synopsis.Title+item.Directory+item.Started;string old;statuses[item.Id]=status;if(!rowText.TryGetValue(item.Id,out old)||old!=display){rowText[item.Id]=display;runs.Invalidate(runs.GetItemRectangle(i));}}RefreshDetail();
        }
        private void RefreshDetail()
        {
            var run=runs.SelectedItem as QuickTaskRun;open.Enabled=run!=null&&!run.Team;latest.Enabled=run!=null&&!following;
            if(run==null){heading.Text=UiLanguage.Text("暂无执行记录；从文件夹右键提交任务后会显示在这里。");process.Clear();shown="";return;}
            var synopsis=QuickTaskIndex.Read(run);
            heading.Text=(synopsis.Title.Length>0?synopsis.Title:run.Command)+" · "+UiLanguage.Text(run.Companion)+" · "+QuickTaskRunStore.Status(run)+"\r\n"+run.Directory+"\r\nID: "+run.Id+"\r\n"+(synopsis.Summary.Length>0?synopsis.Summary:synopsis.Error.Length>0?(UiLanguage.IsEnglish?"Summary unavailable; retry available":"简介暂不可用，可重新生成"): (UiLanguage.IsEnglish?"AI summary pending task completion":"任务结束后自动生成 AI 简介"));
            string text=QuickTaskRunStore.Transcript(run);
            bool reset=selected!=run.Id;if(reset){selected=run.Id;shown="";}
            if(text==shown)return;
            process.SetTranscript(text,reset);shown=text;
        }
        private void Jump(){process.Follow();latest.Enabled=false;}
        private void Open(){var run=runs.SelectedItem as QuickTaskRun;if(run==null)return;try{QuickTaskRunStore.Open(run);}catch(Exception ex){MessageBox.Show(this,UiLanguage.Text(ex.Message),Program.ProductName,MessageBoxButtons.OK,MessageBoxIcon.Information);}}
        private void DrawRun(object sender,DrawItemEventArgs e)
        {
            if(e.Index<0)return;var run=(QuickTaskRun)runs.Items[e.Index];using(var fill=new SolidBrush((e.State&DrawItemState.Selected)!=0?Color.FromArgb(229,240,232):Color.White))e.Graphics.FillRectangle(fill,e.Bounds);Image face;
            if(!portraits.TryGetValue(run.CompanionId,out face)){try{face=CompanionAvatar.Load(run.CompanionId,40);}catch{face=null;}portraits[run.CompanionId]=face;}
            if(face!=null)e.Graphics.DrawImage(face,new Rectangle(e.Bounds.Left+6,e.Bounds.Top+10,36,36));
            var area=new Rectangle(e.Bounds.Left+48,e.Bounds.Top+5,e.Bounds.Width-52,22);TextRenderer.DrawText(e.Graphics,UiLanguage.Text(run.Companion)+" · "+(statuses.ContainsKey(run.Id)?statuses[run.Id]:""),Font,area,Color.FromArgb(38,53,44),TextFormatFlags.EndEllipsis);
            var synopsis=QuickTaskIndex.Read(run);area.Y+=23;TextRenderer.DrawText(e.Graphics,synopsis.Title.Length>0?synopsis.Title:run.Directory,Font,area,Color.FromArgb(38,53,44),TextFormatFlags.EndEllipsis);area.Y+=20;using(var small=UiText.Font(8))TextRenderer.DrawText(e.Graphics,run.Id.Substring(0,8)+" · "+run.Started,small,area,Color.Gray,TextFormatFlags.EndEllipsis);
        }
        protected override void Dispose(bool disposing){if(disposing){timer.Dispose();foreach(var image in portraits.Values)if(image!=null)image.Dispose();}base.Dispose(disposing);}
    }
}
