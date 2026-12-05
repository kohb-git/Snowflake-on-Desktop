using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WinterDesktop
{
    internal sealed class LauncherSlider : TrackBar
    {
        internal Color Accent, Rail;
        [StructLayout(LayoutKind.Sequential)]
        private struct BoundsRect { internal int Left,Top,Right,Bottom; }
        [DllImport("user32.dll", EntryPoint="SendMessageW")]
        private static extern IntPtr ThumbBounds(IntPtr window,int message,IntPtr unused,out BoundsRect rect);
        [DllImport("user32.dll", EntryPoint="SendMessageW")]
        private static extern IntPtr Forward(IntPtr window,int message,IntPtr keys,IntPtr position);

        internal LauncherSlider(){
            AutoSize=false;
            SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        }
        protected override void WndProc(ref Message m){
            if(m.Msg==0x020A){
                for(Control p=Parent;p!=null;p=p.Parent){
                    var page=p as ScrollableControl;
                    if(page!=null && page.AutoScroll && page.VerticalScroll.Visible){
                        Forward(page.Handle,m.Msg,m.WParam,m.LParam);break;
                    }
                }
                m.Result=IntPtr.Zero;return;
            }
            base.WndProc(ref m);
        }
        protected override void OnValueChanged(EventArgs e){base.OnValueChanged(e);Invalidate();}
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
            BoundsRect thumb; ThumbBounds(Handle,0x419,IntPtr.Zero,out thumb);
            float u=g.DpiX/96f, radius=6*u;
            float x=(thumb.Left+thumb.Right)*0.5f,y=(thumb.Top+thumb.Bottom)*0.5f;
            float start=Math.Min(x,radius+3*u), end=Math.Max(x,Width-start);
            Color fill=Enabled?Accent:Rail;
            using(var track=new Pen(Rail,4*u))
            using(var progress=new Pen(fill,4*u))
            using(var knob=new SolidBrush(fill)){
                track.StartCap=track.EndCap=progress.StartCap=progress.EndCap=LineCap.Round;
                g.DrawLine(track,start,y,end,y);g.DrawLine(progress,start,y,x,y);
                g.FillEllipse(knob,x-radius,y-radius,2*radius,2*radius);
                if(Focused && ShowFocusCues){
                    using(var ring=new Pen(ForeColor,u))g.DrawEllipse(ring,x-radius-2*u,y-radius-2*u,2*radius+4*u,2*radius+4*u);
                }
            }
        }
    }
}
