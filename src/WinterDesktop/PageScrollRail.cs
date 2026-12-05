using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WinterDesktop
{
    internal sealed class SettingsPage : FlowLayoutPanel
    {
        internal event EventHandler WheelScrolled;
        protected override void OnMouseWheel(MouseEventArgs e){
            base.OnMouseWheel(e);
            if(WheelScrolled!=null)WheelScrolled(this,EventArgs.Empty);
        }
    }

    internal sealed class PageScrollRail : Control
    {
        private readonly ScrollableControl page;
        private int grab;
        private bool hover;
        internal Color Accent;
        internal PageScrollRail(SettingsPage target){
            page=target; Dock=DockStyle.Right; Width=SystemInformation.VerticalScrollBarWidth;
            DoubleBuffered=true; TabStop=false; AccessibleRole=AccessibleRole.ScrollBar;
            AccessibleName="Прокрутка страницы";
            target.WheelScrolled+=delegate {Sync();};
            page.Scroll+=delegate {Invalidate();};
            page.Invalidated+=delegate {Sync();};
            page.Layout+=delegate {Sync();};
            page.VisibleChanged+=delegate {Sync();};
        }
        internal void Sync(){ Visible=page.VerticalScroll.Visible; Invalidate(); }
        private int Range {get{return Math.Max(0,page.VerticalScroll.Maximum-page.VerticalScroll.LargeChange+1);}}
        private int Length {get{return Math.Min(Height-4,Math.Max(28,(int)((long)(Height-4)*page.ClientSize.Height/Math.Max(1,page.DisplayRectangle.Height))));}}
        private int Travel {get{return Math.Max(1,Height-4-Length);}}
        private int ThumbTop {get{return 2+(int)((long)(-page.AutoScrollPosition.Y)*Travel/Math.Max(1,Range));}}
        private void ScrollTo(int value){
            page.AutoScrollPosition=new Point(0,Math.Max(0,Math.Min(Range,value)));Invalidate();
        }
        protected override void OnMouseDown(MouseEventArgs e){
            base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;
            if(e.Y>=ThumbTop && e.Y<ThumbTop+Length){grab=e.Y-ThumbTop;Capture=true;}
            else ScrollTo(-page.AutoScrollPosition.Y+(e.Y<ThumbTop?-1:1)*page.ClientSize.Height);
            Invalidate();
        }
        protected override void OnMouseMove(MouseEventArgs e){
            base.OnMouseMove(e);if(Capture)ScrollTo((int)((long)(e.Y-grab-2)*Range/Travel));
        }
        protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);Capture=false;Invalidate();}
        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
        protected override void OnMouseWheel(MouseEventArgs e){
            int lines=SystemInformation.MouseWheelScrollLines;
            ScrollTo(-page.AutoScrollPosition.Y-e.Delta*(lines<0?page.ClientSize.Height:lines*Font.Height)/120);
            var handled=e as HandledMouseEventArgs;if(handled!=null)handled.Handled=true;
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.Clear(BackColor);if(Height<10)return;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            float x=Width/2f, w=(hover || Capture)?6:4;
            using(var track=new Pen(RoundedButton.Tint(BackColor,Accent,18),2))
            using(var thumb=new Pen(RoundedButton.Tint(BackColor,Accent,(hover||Capture)?100:68),w)){
                track.StartCap=track.EndCap=thumb.StartCap=thumb.EndCap=LineCap.Round;
                g.DrawLine(track,x,3,x,Height-3);
                g.DrawLine(thumb,x,ThumbTop+w/2,x,ThumbTop+Length-w/2);
            }
        }
    }
}
