using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WinterDesktop
{
    internal sealed class RoundedButton : Button
    {
        private bool hover, pressed;
        internal Color Edge, NavAccent, NavInk;
        internal bool CurrentPage;
        internal static Color Tint(Color baseColor,Color accent,int percent){
            return Color.FromArgb((baseColor.R*(100-percent)+accent.R*percent)/100,
                (baseColor.G*(100-percent)+accent.G*percent)/100,(baseColor.B*(100-percent)+accent.B*percent)/100);
        }
        private static readonly PointF[] GitHubMark={new PointF(16f,0f),new PointF(7.16f,0f),new PointF(0f,7.16f),new PointF(0f,16f),new PointF(0f,23.08f),new PointF(4.58f,29.06f),new PointF(10.94f,31.18f),new PointF(11.74f,31.32f),new PointF(12.04f,30.84f),new PointF(12.04f,30.42f),new PointF(12.04f,30.04f),new PointF(12.02f,28.78f),new PointF(12.02f,27.44f),new PointF(8f,28.18f),new PointF(6.96f,26.46f),new PointF(6.64f,25.56f),new PointF(6.46f,25.1f),new PointF(5.68f,23.68f),new PointF(5f,23.3f),new PointF(4.44f,23f),new PointF(3.64f,22.26f),new PointF(4.98f,22.24f),new PointF(6.24f,22.22f),new PointF(7.14f,23.4f),new PointF(7.44f,23.88f),new PointF(8.88f,26.3f),new PointF(11.18f,25.62f),new PointF(12.1f,25.2f),new PointF(12.24f,24.16f),new PointF(12.66f,23.46f),new PointF(13.12f,23.06f),new PointF(9.56f,22.66f),new PointF(5.84f,21.28f),new PointF(5.84f,15.16f),new PointF(5.84f,13.42f),new PointF(6.46f,11.98f),new PointF(7.48f,10.86f),new PointF(7.32f,10.46f),new PointF(6.76f,8.82f),new PointF(7.64f,6.62f),new PointF(7.64f,6.62f),new PointF(8.98f,6.2f),new PointF(12.04f,8.26f),new PointF(13.32f,7.9f),new PointF(14.68f,7.72f),new PointF(16.04f,7.72f),new PointF(17.4f,7.72f),new PointF(18.76f,7.9f),new PointF(20.04f,8.26f),new PointF(23.1f,6.18f),new PointF(24.44f,6.62f),new PointF(24.44f,6.62f),new PointF(25.32f,8.82f),new PointF(24.76f,10.46f),new PointF(24.6f,10.86f),new PointF(25.62f,11.98f),new PointF(26.24f,13.4f),new PointF(26.24f,15.16f),new PointF(26.24f,21.3f),new PointF(22.5f,22.66f),new PointF(18.94f,23.06f),new PointF(19.52f,23.56f),new PointF(20.02f,24.52f),new PointF(20.02f,26.02f),new PointF(20.02f,28.16f),new PointF(20f,29.88f),new PointF(20f,30.42f),new PointF(20f,30.84f),new PointF(20.3f,31.34f),new PointF(21.1f,31.18f),new PointF(27.42f,29.06f),new PointF(32f,23.06f),new PointF(32f,16f),new PointF(32f,7.16f),new PointF(24.84f,0f),new PointF(16f,0f)};
        internal string Glyph;
        internal bool IconOnly, Toolbar;
        private static readonly Font ToolbarFont=new Font("Segoe MDL2 Assets",10f);
        private static readonly Font IconFont=new Font("Segoe MDL2 Assets",12f);
        internal RoundedButton(){
            FlatStyle=FlatStyle.Flat;
            FlatAppearance.BorderSize=0;
            UseVisualStyleBackColor=false;
            DoubleBuffered=true;
            MinimumSize=new Size(0,32);
        }

        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
        protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);pressed=e.Button==MouseButtons.Left;Invalidate();}
        protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);pressed=false;Invalidate();}
        protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);pressed=false;Invalidate();}
        protected override void OnKeyDown(KeyEventArgs e){base.OnKeyDown(e);if(e.KeyCode==Keys.Space){pressed=true;Invalidate();}}
        protected override void OnKeyUp(KeyEventArgs e){base.OnKeyUp(e);if(e.KeyCode==Keys.Space){pressed=false;Invalidate();}}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);pressed=false;Invalidate();}

        internal static GraphicsPath Shape(RectangleF r,float d){
            var p=new GraphicsPath();
            p.AddArc(r.Left,r.Top,d,d,180,90);p.AddArc(r.Right-d,r.Top,d,d,270,90);
            p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.Left,r.Bottom-d,d,d,90,90);
            p.CloseFigure();return p;
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            g.Clear(Parent==null?SystemColors.Control:Parent.BackColor);
            if(Width<8 || Height<8)return;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            float d=Math.Min(Math.Min(Width,Height)-6,17*g.DpiX/96f);
            Color fill=BackColor;
            Color ink=ForeColor;
            if(!NavAccent.IsEmpty){
                bool highlighted=hover || pressed || (Focused && ShowFocusCues);
                fill=Tint(fill,NavAccent,CurrentPage || pressed ? 20 : highlighted ? 10 : 0);
                if(CurrentPage || highlighted)ink=NavInk;
            } else if(Enabled && (hover || pressed)){
                Color toward=ForeColor.GetBrightness()>0.5f?Color.White:Color.Black;
                int weight=pressed?12:7;
                fill=Color.FromArgb((fill.R*(100-weight)+toward.R*weight)/100,
                    (fill.G*(100-weight)+toward.G*weight)/100,(fill.B*(100-weight)+toward.B*weight)/100);
            }
            using(var path=Shape(new RectangleF(1,1,Width-3,Height-3),d))
            using(var brush=new SolidBrush(fill))
            using(var pen=new Pen(NavAccent.IsEmpty?Edge:fill)){
                g.FillPath(brush,path);if(!Toolbar)g.DrawPath(pen,path);
            }
            var bounds=new Rectangle(Padding.Left+3,0,Math.Max(1,Width-Padding.Horizontal-6),Height);
            var align=TextAlign==ContentAlignment.MiddleLeft?TextFormatFlags.Left:TextFormatFlags.HorizontalCenter;
            if(!string.IsNullOrEmpty(Glyph)){
                int iconWidth=IconOnly?Width:(int)Math.Round(40*g.DpiX/96f);
                if(Glyph=="Snowflake"){
                    var state=g.Save();
                    g.TranslateTransform(iconWidth/2f,Height/2f);
                    g.ScaleTransform(g.DpiX/96f,g.DpiY/96f);
                    using(var pen=new Pen(ink,1.4f)){
                        for(int arm=0;arm<6;arm++){
                            g.DrawLine(pen,0,0,0,-8);
                            g.DrawLine(pen,0,-4,-2.6f,-6);
                            g.DrawLine(pen,0,-4,2.6f,-6);
                            g.RotateTransform(60);
                        }
                    }
                    g.Restore(state);
                } else if(Glyph=="GitHub"){
                    float size=(Toolbar?15:18)*g.DpiX/96f;
                    var saved=g.Save();
                    g.TranslateTransform((iconWidth-size)/2,(Height-size)/2);
                    g.ScaleTransform(size/32,size/32);
                    using(var path=new GraphicsPath())using(var brush=new SolidBrush(ForeColor)){
                        path.AddBeziers(GitHubMark);path.CloseFigure();g.FillPath(brush,path);
                    }
                    g.Restore(saved);
                } else TextRenderer.DrawText(g,Glyph,Toolbar?ToolbarFont:IconFont,new Rectangle(0,0,iconWidth,Height),ink,
                    TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter|TextFormatFlags.NoPadding);
                bounds.X=iconWidth; bounds.Width=Math.Max(1,Width-iconWidth-4);
                align=TextFormatFlags.Left;
            }
            if(!IconOnly)TextRenderer.DrawText(g,Text,Font,bounds,Enabled?ink:SystemColors.GrayText,
                align|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
            if(Focused && ShowFocusCues){
                using(var outline=Shape(new RectangleF(3,3,Width-7,Height-7),Math.Max(1,d-4)))
                using(var pen=new Pen(ForeColor){DashStyle=DashStyle.Dot})g.DrawPath(pen,outline);
            }
        }
    }
}
