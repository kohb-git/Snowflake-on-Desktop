using System;
using System.Drawing;
using System.Windows.Forms;

namespace WinterDesktop
{
    /// <summary>Живая статистика рендера: FPS, цена кадра, счётчики частиц. Обновляется раз в секунду.</summary>
    internal sealed class StatsForm : Form
    {
        private readonly SnowWindow owner;
        private readonly Timer timer = new Timer { Interval = 1000 };

        private int lastFrames;
        private double lastRenderMs;
        private bool primed;

        private readonly Label fpsValue, costValue, stateValue;
        private readonly Label flakesValue, ballsValue, looseValue, dustValue;

        internal StatsForm(SnowWindow owner)
        {
            this.owner = owner;
            Text = "Статистика — Snowlit 2.0";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(30, 41, 40);
            ForeColor = Color.FromArgb(226, 235, 232);
            Font = new Font("Segoe UI", 9f);
            ShowIcon = false;

            var layout = new TableLayoutPanel {
                Dock = DockStyle.Fill, Padding = new Padding(14),
                ColumnCount = 2, RowCount = 8, BackColor = Color.FromArgb(30, 41, 40)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));

            Control MakeRow(int row, string caption, out Label value)
            {
                var name = new Label { Text = caption, AutoSize = true, Margin = new Padding(3, 6, 10, 3), ForeColor = Color.FromArgb(158, 178, 173) };
                value = new Label { Text = "—", AutoSize = true, Margin = new Padding(3, 6, 3, 3), Font = new Font("Consolas", 9.5f) };
                layout.Controls.Add(name, 0, row);
                layout.Controls.Add(value, 1, row);
                return name;
            }

            MakeRow(0, "FPS", out fpsValue);
            MakeRow(1, "Рендер, мс/кадр", out costValue);
            MakeRow(2, "Состояние", out stateValue);
            var sep = new Label { Text = "", AutoSize = true };
            layout.Controls.Add(sep, 0, 3); layout.Controls.Add(sep, 1, 3);
            MakeRow(4, "Снежинки в воздухе", out flakesValue);
            MakeRow(5, "Снеговики / мячи", out ballsValue);
            MakeRow(6, "Свободный снег (Loose)", out looseValue);
            MakeRow(7, "Пудра / пыль", out dustValue);

            Controls.Add(layout);

            ClientSize = new Size(320, 250);
            timer.Tick += delegate { RefreshStats(); };
            FormClosed += delegate { timer.Stop(); Log.Info("окно статистики закрыто"); };
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            lastFrames = owner.PresentedFrames;
            lastRenderMs = owner.RenderMilliseconds;
            primed = true;
            timer.Start();
            RefreshStats();
        }

        private void RefreshStats()
        {
            int frames = owner.PresentedFrames;
            double renderMs = owner.RenderMilliseconds;
            if (primed)
            {
                int dFrames = frames - lastFrames;
                double dRender = renderMs - lastRenderMs;
                fpsValue.Text = dFrames.ToString();
                costValue.Text = dFrames > 0 ? (dRender / dFrames).ToString("0.00") : "—";
            }
            else
            {
                primed = true;
            }
            lastFrames = frames;
            lastRenderMs = renderMs;

            string state = owner.IsSuspended ? "приостановлено (окно скрыто)"
                : owner.IsPaused ? "пауза" : "работает";
            stateValue.Text = state + " · экранов: " + owner.world.Screens.Count;

            Log.Info($"статистика: fps={fpsValue.Text} cost={costValue.Text} state={state} " +
                $"flakes={owner.world.Flakes.Count} balls={owner.world.Balls.Count} loose={owner.world.Loose.Count} dust={owner.world.Dust.Count}");

            flakesValue.Text = owner.world.Flakes.Count.ToString();
            ballsValue.Text = owner.world.Balls.Count.ToString();
            looseValue.Text = owner.world.Loose.Count.ToString();
            dustValue.Text = owner.world.Dust.Count.ToString();
        }
    }
}