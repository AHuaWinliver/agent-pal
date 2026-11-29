// SPDX-License-Identifier: Apache-2.0
using System;using System.Drawing;using System.Windows.Forms;using System.Runtime.InteropServices;
namespace AgentPal
{
 internal class PinnedCaptionWindow:Form
 {
  private bool enabled;
  internal bool TitlePinEnabled {get{return enabled;}set{enabled=value;if(value)FormBorderStyle=FormBorderStyle.None;}}
  protected override CreateParams CreateParams {get{var value=base.CreateParams;if(enabled)value.Style|=0x40000|0x20000|0x10000|0x80000;return value;}}
  private Panel caption;private CheckBox pin;private Label title;
  [DllImport("user32.dll")]static extern bool ReleaseCapture();
  [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr window,int message,IntPtr w,IntPtr l);
  protected override void OnLoad(EventArgs e)
  {
   if(TitlePinEnabled&&caption==null)
   {
    int height=(int)Math.Round(34*DeviceScale());caption=new Panel{Name="PinnedWindowCaption",Dock=DockStyle.Top,Height=height,BackColor=Color.FromArgb(245,247,242)};
    var close=Button("×","CaptionClose",()=>Close());var max=Button("□","CaptionMaximize",()=>WindowState=WindowState==FormWindowState.Maximized?FormWindowState.Normal:FormWindowState.Maximized);var min=Button("—","CaptionMinimize",()=>WindowState=FormWindowState.Minimized);
    pin=new CheckBox{Name="TitlePinButton",Appearance=Appearance.Button,Dock=DockStyle.Right,Width=(int)(42*DeviceScale()),Text="",FlatStyle=FlatStyle.Flat,AccessibleName=UiLanguage.Text("置顶"),Checked=TopMost};pin.FlatAppearance.BorderSize=0;
    pin.Paint+=delegate(object sender,PaintEventArgs paint){var g=paint.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;float x=pin.Width/2f,y=pin.Height/2f;using(var pen=new Pen(pin.Checked?Color.FromArgb(35,108,79):Color.FromArgb(72,79,73),1.5f)){g.DrawLine(pen,x-5,y-6,x+5,y-6);g.DrawLines(pen,new[]{new PointF(x-3,y-6),new PointF(x-3,y),new PointF(x-6,y+3),new PointF(x+6,y+3),new PointF(x+3,y),new PointF(x+3,y-6)});g.DrawLine(pen,x,y+3,x,y+9);if(pin.Checked)g.DrawLine(pen,x-2,y-3,x+2,y-3);}};
    pin.CheckedChanged+=delegate{TopMost=pin.Checked;pin.Invalidate();};
    title=new Label{Text=Text,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(10,0,0,0),AutoEllipsis=true};
    title.MouseDown+=delegate(object sender,MouseEventArgs mouse){if(mouse.Button==MouseButtons.Left){ReleaseCapture();SendMessage(Handle,0xA1,new IntPtr(2),IntPtr.Zero);}};
    title.DoubleClick+=delegate{max.PerformClick();};
    caption.Controls.Add(title);caption.Controls.Add(pin);caption.Controls.Add(min);caption.Controls.Add(max);caption.Controls.Add(close);
    Controls.Add(caption);caption.SendToBack();TextChanged+=delegate{title.Text=Text;};
    MaximizedBounds=Screen.FromControl(this).WorkingArea;
    Size=new Size(Width,Height+height); // Keep the existing content area.
   }
   base.OnLoad(e);
  }
  double DeviceScale(){using(var graphics=CreateGraphics())return graphics.DpiX/96.0;}
  Button Button(string text,string name,Action click){var button=new Button{Name=name,Text=text,Dock=DockStyle.Right,Width=(int)(42*DeviceScale()),FlatStyle=FlatStyle.Flat,TabStop=false};button.FlatAppearance.BorderSize=0;button.Click+=delegate{click();};return button;}
  protected override void WndProc(ref Message m)
  {
   if(TitlePinEnabled&&m.Msg==0x83&&m.WParam!=IntPtr.Zero){m.Result=IntPtr.Zero;return;}
   base.WndProc(ref m);
   if(TitlePinEnabled&&m.Msg==0x84&&WindowState==FormWindowState.Normal&&m.Result.ToInt32()==1)
   {long raw=m.LParam.ToInt64();var point=PointToClient(new Point((short)raw,(short)(raw>>16)));int edge=(int)(6*DeviceScale());bool left=point.X<edge,right=point.X>=ClientSize.Width-edge,top=point.Y<edge,bottom=point.Y>=ClientSize.Height-edge;int hit=top?(left?13:right?14:12):bottom?(left?16:right?17:15):left?10:right?11:1;m.Result=new IntPtr(hit);}
  }
 }
}
