using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WinterDesktop
{
	// Modern pill-shaped switch (Windows 11 / Fluent style) used instead of
	// classic checkboxes in the launcher. Self-sizing, animated knob, theme-aware.
	internal sealed class SwitchToggle : CheckBox
	{
		private readonly Timer anim = new Timer { Interval = 8 };
		private bool hovered;
		private double pos;
		private double animFrom;
		private int animStartMs;

		// Defaults are overwritten by OptionsWindow.ApplyColors via Theme; kept in sync for safety.
		internal Color Accent = Color.FromArgb(37, 99, 158);
		internal Color RailColor = Color.FromArgb(166, 186, 205);

		internal SwitchToggle()
		{
			SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
				ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
			Cursor = Cursors.Hand;
			pos = Checked ? 1.0 : 0.0;
			anim.Tick += delegate { Step(); };
			Recalc();
		}

		private static double Ease(double p)
		{
			if (p < 0) p = 0; if (p > 1) p = 1;
			return 1 - Math.Pow(1 - p, 3);
		}

		private static Color Blend(Color a, Color b, double t)
		{
			t = Ease(t);
			return Color.FromArgb(
				(int)(a.R + (b.R - a.R) * t),
				(int)(a.G + (b.G - a.G) * t),
				(int)(a.B + (b.B - a.B) * t));
		}

		protected override void OnCheckedChanged(EventArgs e)
		{
			base.OnCheckedChanged(e);
			if (!IsHandleCreated || !Visible) { pos = Checked ? 1.0 : 0.0; return; }
			animFrom = pos;
			animStartMs = Environment.TickCount;
			anim.Start();
		}

		private void Step()
		{
			double t = (Environment.TickCount - animStartMs) / 160.0;
			pos = animFrom + ((Checked ? 1.0 : 0.0) - animFrom) * Ease(t);
			Invalidate();
			if (t >= 1) { pos = Checked ? 1.0 : 0.0; anim.Stop(); Invalidate(); }
		}

		private Size CalcSize()
		{
			float u = Font == null || Font.Height <= 0 ? 1f : Font.Height / 19f;
			int trackW = (int)(38 * u);
			// +6u px slack: GDI rounding between MeasureText and DrawText must never
			// eat into the label (EndEllipsis would truncate otherwise).
			int textWidth = string.IsNullOrEmpty(Text) ? 0 : TextRenderer.MeasureText(Text, Font).Width;
			return new Size(trackW + (int)(8 * u) + textWidth + Math.Max(4, (int)(6 * u)),
				Math.Max(Font.Height + (int)(6 * u), (int)(26 * u)));
		}

		private void Recalc()
		{
			// NOTE: never enable AutoSize on this control — the stock CheckBox
			// auto-sizing sizes for the classic glyph, not our 38px track+text,
			// and clips long labels. Recalc() owns the size here.
			Size = CalcSize();
		}

		protected override void OnSizeChanged(EventArgs e)
		{
			base.OnSizeChanged(e);
			// Self-heal: if a layout engine (e.g. AutoSize) shrinks us below the
			// size our label needs, restore it. Converges after one extra pass.
			Size want = CalcSize();
			if (Size != want) Size = want;
		}

		protected override void OnMouseEnter(EventArgs e)
		{
			hovered = true;
			Invalidate();
			base.OnMouseEnter(e);
		}

		protected override void OnMouseLeave(EventArgs e)
		{
			hovered = false;
			Invalidate();
			base.OnMouseLeave(e);
		}

		protected override void OnTextChanged(EventArgs e)
		{
			base.OnTextChanged(e);
			Recalc();
		}

		protected override void OnFontChanged(EventArgs e)
		{
			base.OnFontChanged(e);
			Recalc();
		}

		protected override void OnParentChanged(EventArgs e)
		{
			base.OnParentChanged(e);
			if (Parent != null) Recalc();
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics g = e.Graphics;
			// UserPaint skips the framework background pass; without an explicit
			// clear the animation timer accumulates stale ClearType pixels in the
			// double buffer (ghosted, doubled label text). Paint our own backdrop.
			// На hover подсвечиваем подложку, чтобы переключатель ощущался живым как в Fluent.
			Color backdrop = hovered ? Blend(BackColor, Color.White, 0.05) : BackColor;
			using (var bg = new SolidBrush(backdrop))
				g.FillRectangle(bg, ClientRectangle);
			g.SmoothingMode = SmoothingMode.AntiAlias;
			float u = Font == null || Font.Height <= 0 ? 1f : Font.Height / 19f;
			int trackW = (int)(38 * u);
			int trackH = (int)(20 * u);
			int y = Math.Max(0, (ClientSize.Height - trackH) / 2);
			double p = pos < 0 ? 0 : (pos > 1 ? 1 : pos);

			using (var path = new GraphicsPath())
			{
				path.AddArc(0, y, trackH, trackH, 90, 180);
				path.AddLine(trackH / 2f, y, trackW - trackH / 2f, y);
				path.AddArc(trackW - trackH, y, trackH, trackH, -90, 180);
				path.AddLine(trackW, y + trackH, trackW - trackH / 2f, y + trackH);
				path.AddLine(trackH / 2f, y + trackH, trackH / 2f, y);
				path.CloseFigure();
				using (var brush = new SolidBrush(Blend(RailColor, Accent, p)))
					g.FillPath(brush, path);
			}

			int knob = (int)(14 * u);
			int pad = Math.Max(2, (trackH - knob) / 2);
			int x = pad + (int)((trackW - knob - 2 * pad) * p);
			int ky = y + (trackH - knob) / 2;
			using (var shadow = new SolidBrush(Color.FromArgb(40, 0, 0, 0)))
				g.FillEllipse(shadow, x, ky + (int)(1.5 * u), knob, knob);
			using (var brush = new SolidBrush(Color.FromArgb(252, 253, 252)))
				g.FillEllipse(brush, x, ky, knob, knob);
			using (var pen = new Pen(Blend(RailColor, Accent, p * 0.6), 1f))
				g.DrawEllipse(pen, x, ky, knob - 1, knob - 1);

			if (!string.IsNullOrEmpty(Text))
				TextRenderer.DrawText(g, Text, Font,
					new Rectangle(trackW + (int)(8 * u), 0, Math.Max(1, ClientSize.Width - trackW - (int)(8 * u)), ClientSize.Height),
					ForeColor,
					TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

			if (Focused && ShowFocusCues)
				ControlPaint.DrawFocusRectangle(e.Graphics, new Rectangle(0, 0, ClientSize.Width - 1, ClientSize.Height - 1));
		}
	}
}