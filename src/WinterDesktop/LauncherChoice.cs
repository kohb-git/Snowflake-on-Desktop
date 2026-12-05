using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WinterDesktop
{
    internal sealed class LauncherChoice : ComboBox
    {
        internal Color Accent, AccentText, Edge;
        internal LauncherChoice(){
            DrawMode=DrawMode.OwnerDrawFixed;
            FlatStyle=FlatStyle.Flat;
            DropDownStyle=ComboBoxStyle.DropDownList;
            ItemHeight=Font.Height+10;
            SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);
        }
        protected override void OnFontChanged(EventArgs e){
            base.OnFontChanged(e); ItemHeight=Font.Height+10;
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            g.Clear(Parent==null?BackColor:Parent.BackColor);
            if(Width<10 || Height<8)return;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            float unit=g.DpiX/96f;
            using(var shape=RoundedButton.Shape(new RectangleF(1,1,Width-3,Height-3),Math.Min(Height-4,15*unit)))
            using(var fill=new SolidBrush(BackColor))
            using(var edge=new Pen(Focused || DroppedDown ? Accent : Edge,Focused?2:1)){
                g.FillPath(fill,shape);g.DrawPath(edge,shape);
            }
            int pad=(int)(11*unit);
            TextRenderer.DrawText(g,Text,Font,new Rectangle(pad,0,Math.Max(1,Width-4*pad),Height),
                ForeColor,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
            float x=Width-17*unit,y=Height/2f;
            float dy=(DroppedDown?-2:2)*unit;
            using(var pen=new Pen(ForeColor,1.6f*unit))
                g.DrawLines(pen,new[]{new PointF(x-4*unit,y-dy),new PointF(x,y+dy),new PointF(x+4*unit,y-dy)});
        }
        protected override void OnDrawItem(DrawItemEventArgs e){
            if(e.Index<0)return;
            bool selected=(e.State&DrawItemState.Selected)!=0;
            using(var brush=new SolidBrush(selected?Accent:BackColor))e.Graphics.FillRectangle(brush,e.Bounds);
            var text=e.Bounds;text.Inflate(-9,0);
            TextRenderer.DrawText(e.Graphics,GetItemText(Items[e.Index]),Font,text,selected?AccentText:ForeColor,
                TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
        }
        protected override void OnDropDown(EventArgs e){base.OnDropDown(e);Invalidate();}
        protected override void OnDropDownClosed(EventArgs e){base.OnDropDownClosed(e);Invalidate();}
        protected override void OnSelectedIndexChanged(EventArgs e){base.OnSelectedIndexChanged(e);Invalidate();}
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
    }
}
