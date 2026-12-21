using System;
using System.Drawing;
using System.Windows.Forms;

namespace WinterDesktop
{
	internal sealed class OptionsWindow : Form
	{
		private sealed class PreviewPanel : Panel
		{
			internal PreviewPanel() { DoubleBuffered = true; }
		}

		private readonly Panel pages = new Panel { Dock=DockStyle.Fill };
        private readonly FlowLayoutPanel sidebar = new FlowLayoutPanel {
            Dock=DockStyle.Left, Width=156, FlowDirection=FlowDirection.TopDown,
            WrapContents=false, AutoScroll=false, Padding=new Padding(8,14,8,8)
        };
        private readonly Panel railPanel=new Panel {Dock=DockStyle.Left,Width=164,Padding=new Padding(6)};
        private readonly ToolTip hints=new ToolTip();
        private readonly RoundedButton themeButton=new RoundedButton {Dock=DockStyle.Bottom,Height=40,AccessibleName="Сменить тему"};
        private Button selected;
        private readonly Preferences draft;
        // Анимация смены страниц: контент новой страницы мягко «всплывает» на место (150 мс, ease-out).
        private readonly Timer pageAnim = new Timer { Interval = 8 };
        private Panel animHost;
        private int animFromTop, animToTop, animStartMs;

		private readonly Func<Preferences, bool, bool> commit;

		private readonly SwitchToggle startup = new SwitchToggle();

		internal OptionsWindow(Preferences current, Func<Preferences, bool, bool> save, Action report=null, Func<bool> calibrate=null)
		{
			DoubleBuffered = true;
			draft = current.Copy();
			commit = save;
			Text = "Snowlit · Лаунчер 2.0";
            ShowIcon=false;
			Font = new Font("Segoe UI", 10f);
			base.AutoScaleMode = AutoScaleMode.Dpi;
			base.ClientSize = new Size(730, 600);
			MinimumSize = new Size(730, 600);
			base.StartPosition = FormStartPosition.CenterScreen;
			var workspace=new Panel {Dock=DockStyle.Fill};
            Controls.Add(workspace);
            var pageHost=new Panel {Dock=DockStyle.Fill};
            workspace.Controls.Add(pageHost); pageHost.Controls.Add(pages);
            workspace.Controls.Add(railPanel);
            railPanel.Dock=DockStyle.None;
            railPanel.Location=Point.Empty;
            railPanel.Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left;
            railPanel.Height=workspace.ClientSize.Height;
            railPanel.BringToFront();
            sidebar.Dock=DockStyle.Fill;
            railPanel.Controls.Add(sidebar);
            themeButton.Dock=DockStyle.None;
            themeButton.IconOnly=true;
            Disposed+=delegate { hints.Dispose(); pageAnim.Stop(); pageAnim.Dispose(); if(backdrop!=null)backdrop.Dispose(); };
            pageAnim.Tick += delegate {
                var host=animHost;
                if(host==null || host.IsDisposed){ pageAnim.Stop(); return; }
                double t=(Environment.TickCount-animStartMs)/150.0;
                if(t>1)t=1;
                int pad=(int)Math.Round(animFromTop+(animToTop-animFromTop)*(1-Math.Pow(1-t,3)));
                var cur=host.Padding;
                host.Padding=new Padding(cur.Left,pad,cur.Right,cur.Bottom);
                if(t>=1){ pageAnim.Stop(); animHost=null; }
            };
            var brand=new Panel {Dock=DockStyle.Top, Height=76};
            var wordmark=new Label {Text="Snowlit",AutoSize=true,Font=new Font("Segoe UI",14,FontStyle.Bold),Location=new Point(10,46)};
            brand.Controls.Add(wordmark);
            brand.Paint+=delegate(object sender,PaintEventArgs e){
                using(var line=new Pen(Theme.Current(draft.DarkLauncher,draft.Autumn).Separator))
                    e.Graphics.DrawLine(line,6,brand.Height-1,brand.Width-6,brand.Height-1);
            };
            var fold=new RoundedButton { IconOnly=true,TabIndex=0 };
            brand.Controls.Add(fold);
            var github=new RoundedButton {IconOnly=true,Glyph="GitHub",AccessibleName="Проект на GitHub"};
            const string projectUrl="https://github.com/kohb-git/Snowflake-on-Desktop";
            github.Click+=delegate {
                try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(projectUrl){UseShellExecute=true}); }
                catch(System.ComponentModel.Win32Exception){ MessageBox.Show(this,projectUrl,"GitHub"); }
            };
            hints.SetToolTip(github,github.AccessibleName);
            brand.Controls.Add(github);
            brand.Controls.Add(themeButton);
            var appIcon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            var badge=new Button { FlatStyle=FlatStyle.Flat, AccessibleName="Раскрыть меню Snowlit",
                Size=new Size(40,40), Location=new Point(3,4), Image=appIcon.ToBitmap() };
            badge.FlatAppearance.BorderSize=0;
            railPanel.Controls.Add(badge);badge.BringToFront();
            Disposed+=delegate {badge.Image.Dispose();appIcon.Dispose();};
            bool hovered=false;
            Action<bool> showMenu=delegate(bool open){
                brand.Visible=open;badge.Visible=!open;
                sidebar.Padding=new Padding(8,open?14:badge.Bottom+8,8,8);
                int width=open?railPanel.Width:(int)Math.Round(68*Font.Height/19f);
                foreach(RoundedButton item in sidebar.Controls){
                    item.Width=Math.Max(32,width-railPanel.Padding.Horizontal-sidebar.Padding.Horizontal);
                    item.IconOnly=!open; hints.SetToolTip(item,open?null:item.Text);
                    item.Invalidate();
                }
            };
            var slide=new Timer {Interval=16};
            var slideClock=new System.Diagnostics.Stopwatch();
            int startWidth=0,targetWidth=0;
            slide.Tick+=delegate {
                double t=Math.Min(1,slideClock.Elapsed.TotalMilliseconds/200);
                double eased=t*t*(3-2*t);
                railPanel.Width=(int)Math.Round(startWidth+(targetWidth-startWidth)*eased);
                if(t>=1){slide.Stop();showMenu(!draft.CompactRail || hovered);}
            };
            Action layoutRail=delegate {
                bool compact=draft.CompactRail && !hovered;
                float unit=Font.Height/19f;
                pageHost.Padding=new Padding((int)Math.Round((draft.CompactRail?68:184)*unit),0,0,0);
                targetWidth=(int)Math.Round((compact?68:184)*unit);
                startWidth=railPanel.Width;
                if(Visible && startWidth!=targetWidth){
                    slideClock.Restart();slide.Start();
                } else {slide.Stop();railPanel.Width=targetWidth;}
                showMenu(!compact && !slide.Enabled);
                badge.Left=Math.Max(0,((int)(68*unit)-badge.Width)/2);
                int side=(int)Math.Round(25*unit),gap=(int)Math.Round(2*unit);
                int left=targetWidth-railPanel.Padding.Horizontal-3*(side+gap);
                int index=0;
                foreach(var action in new[]{fold,github,themeButton}){
                    action.Toolbar=true; action.MinimumSize=Size.Empty; action.SetBounds(left+index*(side+gap),(int)(12*unit),side,side);
                    index++;
                }
                wordmark.Location=new Point(2,(int)(10*unit));
                brand.Height=Math.Max(wordmark.Bottom,(int)(12*unit)+side)+(int)(10*unit);
                fold.Glyph=draft.CompactRail?"\uE718":"\uE77A";
                fold.AccessibleName=draft.CompactRail?"Закрепить панель":"Открепить панель";
                hints.SetToolTip(fold,fold.AccessibleName);
                themeButton.IconOnly=true;
                brand.Invalidate();fold.Invalidate();themeButton.Invalidate();
            };
            badge.Click+=delegate {draft.CompactRail=false;hovered=false;layoutRail();fold.Focus();};
            var hoverTimer=new Timer {Interval=40};
            hoverTimer.Tick+=delegate {
                if(!draft.CompactRail){hoverTimer.Stop();return;}
                bool inside=railPanel.RectangleToScreen(railPanel.ClientRectangle).Contains(Cursor.Position);
                if(hovered!=inside){hovered=inside;layoutRail();}
            };
            fold.Click+=delegate { draft.CompactRail=!draft.CompactRail; hovered=draft.CompactRail; hoverTimer.Enabled=draft.CompactRail;layoutRail(); };
            Shown+=delegate {hoverTimer.Enabled=draft.CompactRail;};
            Disposed+=delegate {hoverTimer.Dispose();slide.Dispose();};
            railPanel.Controls.Add(brand);
            themeButton.Click+=delegate { draft.DarkLauncher=!draft.DarkLauncher; ApplyColors(this); };
            Action refreshSeason=null;
            ComboBox previewChoice=null;
            var seasons = Page( "Сезоны");
            var scene = new PreviewPanel { Width=470, Height=192, BackColor=Color.FromArgb(26,36,49) };
            int season=draft.Season;
            int appliedSeason=current.Season;
            string[] names={"Зима","Весна","Лето","Осень"};
            var pending=new Label { AutoSize=true,Visible=false,Margin=new Padding(8,8,8,0) };
            var elapsed=System.Diagnostics.Stopwatch.StartNew();
            previewChoice=Choice(seasons,"Сезон",names,draft.Season,delegate(int v){
                season=draft.Season=v;
                pending.Text="На рабочем столе: "+names[appliedSeason]+"  →  "+names[v];
                pending.Visible=v!=appliedSeason;
                if(refreshSeason!=null)refreshSeason();
                scene.Invalidate();
            });
            var header=new TableLayoutPanel {ColumnCount=2,RowCount=1,Height=46,Margin=Padding.Empty};
            var seasonTitle=seasons.Controls[0];
            var previewLabel=seasons.Controls[seasons.Controls.IndexOf(previewChoice)-1];
            previewLabel.Dispose();
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,180));
            header.Controls.Add(seasonTitle,0,0);seasonTitle.Anchor=AnchorStyles.Left;
            header.Controls.Add(previewChoice,1,0);previewChoice.Dock=DockStyle.Fill;
            previewChoice.AccessibleName="Сезон";
            hints.SetToolTip(previewChoice,"Сезон");
            seasons.Controls.Add(header);seasons.Controls.SetChildIndex(header,0);
            seasons.Controls.Add(scene); seasons.Controls.SetChildIndex(scene,1);
            header.Width=scene.Width;
            scene.SizeChanged+=delegate {header.Width=scene.Width;};
            var autoBox=new SwitchToggle{ Text="Следовать за календарём", Checked=draft.SeasonAuto };
            hints.SetToolTip(autoBox,"Определять сезон автоматически по текущей дате");
            previewChoice.Enabled=!draft.SeasonAuto;
            autoBox.CheckedChanged+=delegate{
                draft.SeasonAuto=autoBox.Checked;
                previewChoice.Enabled=!autoBox.Checked;
                if(autoBox.Checked)previewChoice.SelectedIndex=Preferences.FromDate(DateTime.Now);
            };
            seasons.Controls.Add(autoBox);seasons.Controls.SetChildIndex(autoBox,2);
            float source=draft.WindPosition/100f;
            var origins=new float[76];
            var cycles=new int[76];
            for(int i=0;i<origins.Length;i++){origins[i]=(i*0.618034f)%1;cycles[i]=-1;}
            Action<int> moveSource=delegate(int x){
                source=WindPosition(scene.Width,x); draft.WindPosition=(int)Math.Round(100*source);
                scene.Invalidate();
            };
            scene.MouseDown+=delegate(object sender,MouseEventArgs e){
                if(e.Button==MouseButtons.Left && Math.Abs(e.Y-WindPoint(scene.ClientSize,WindPosition(scene.Width,e.X)).Y)<13){scene.Capture=true;moveSource(e.X);}
            };
            scene.MouseMove+=delegate(object sender,MouseEventArgs e){
                scene.Cursor=Math.Abs(e.Y-WindPoint(scene.ClientSize,WindPosition(scene.Width,e.X)).Y)<13 || scene.Capture?Cursors.SizeWE:Cursors.Default;
                if(scene.Capture && e.Button==MouseButtons.Left)moveSource(e.X);
            };
            scene.MouseUp+=delegate {scene.Capture=false;};
            hints.SetToolTip(scene,"Перетащите стрелку вдоль дуги, чтобы изменить направление ветра");
            seasons.ClientSizeChanged+=delegate { scene.Width=Math.Max(1,seasons.ClientSize.Width-seasons.Padding.Horizontal-scene.Margin.Horizontal-SystemInformation.VerticalScrollBarWidth-2); };
            scene.Paint += delegate(object sender, PaintEventArgs e){
                DrawSeason(e.Graphics,scene.ClientSize,season,elapsed.Elapsed.TotalSeconds,source,origins,cycles,draft);
                TextRenderer.DrawText(e.Graphics,new[]{"Зима","Весна","Лето","Осень"}[season],
                    FontSeason,new Rectangle(20,scene.Height-53,scene.Width-40,42),Color.White,
                    TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
            };
            var timer=new Timer { Interval=16 };
            timer.Tick += delegate { scene.Invalidate(); };
            scene.VisibleChanged += delegate { timer.Enabled=scene.Visible; };
            Shown += delegate { timer.Enabled=scene.Visible; };
            Disposed += delegate { timer.Dispose(); };
            var p=SeasonControls(seasons);
            FlowLayoutPanel p2 = Page( "Гирлянда");
			FlowLayoutPanel flowLayoutPanel = Page( "Работа");
			var screens = Page("Экраны");
			var leaves=SeasonControls(seasons);
            Slider(leaves,"Интенсивность листопада",0,200,draft.LeafIntensity,delegate(int v){draft.LeafIntensity=v;});
            Toggle(leaves,"Собирать листья у панели задач",draft.LeafPiles,delegate(bool value){draft.LeafPiles=value;});
            var springControls=SeasonControls(seasons);
            Slider(springControls,"Густота лепестков",0,200,draft.PetalDensity,delegate(int v){draft.PetalDensity=v;});
            var summerControls=SeasonControls(seasons);
            Slider(summerControls,"Количество светлячков",0,200,draft.FireflyDensity,delegate(int v){draft.FireflyDensity=v;});
            refreshSeason=delegate { springControls.Visible=season==1;summerControls.Visible=season==2;p.Visible=season==0; leaves.Visible=draft.Autumn;
                foreach(Button item in sidebar.Controls){
                    if(item.Tag==p2)item.Visible=season==0;
                    
                }
                ApplyColors(this);
            };
            var identify = new RoundedButton { Text="Определить экраны", AutoSize=true };
			identify.Click += delegate { DisplayTools.Identify(); };
			screens.Controls.Add(identify);
			var screenChoices=new FlowLayoutPanel {AutoSize=true,FlowDirection=FlowDirection.TopDown,WrapContents=false};
            screens.Controls.Add(screenChoices);
            var monitors=MonitorLayout.Read();
            var check=new RoundedButton {Text="Проверить экраны…", AutoSize=true,Enabled=report!=null};
            check.Click+=delegate {report();};
            var calibration=new RoundedButton {Text="Калибровать экраны",AutoSize=true,Enabled=calibrate!=null};
            var status=new Label {AutoSize=true,MaximumSize=new Size(465,0)};
            Note(screens,"Если эффекты сместились, калибровка заново определит границы экранов и очистит накопленные эффекты.");
            calibration.Click+=delegate {
                if(!calibrate()){status.Text="Не удалось определить экраны.";return;}
                monitors=MonitorLayout.Read();refreshSeason();
                status.Text="Калибровка завершена. Экранов: "+monitors.Count;
            };
            screens.Controls.Add(check);screens.Controls.Add(calibration);screens.Controls.Add(status);
            refreshSeason+=delegate {
                while(screenChoices.Controls.Count>0)screenChoices.Controls[0].Dispose();
                int number=0;
                foreach(var screen in monitors){
                    string id=screen.Id;
                    string title="Экран "+ ++number+" · "+id;
                    if(season!=0){
                        Toggle(screenChoices,title+" · Показывать "+(season==1?"лепестки":season==2?"светлячков":"листья"),draft.SnowOn(id),delegate(bool enabled){
                            if(enabled)draft.Modes.Remove(id); else draft.Modes[id]=4;
                        });
                    } else {
                        Choice(screenChoices,title,new[]{"Общие настройки","Снег и гирлянда","Только снег","Только гирлянда","Выключено"},draft.Mode(id),delegate(int mode){
                            if(mode==0)draft.Modes.Remove(id); else draft.Modes[id]=mode;
                        });
                    }
                }
                ApplyColors(screenChoices);
            };
            var preview=new PreviewPanel { Width=470, Height=164, AccessibleName="Предпросмотр гирлянды" };
            var sample=new Surface("preview",new Rectangle(18,40,434,100),false);
            var model=new World(1){Display=draft};
            preview.SizeChanged+=delegate {
                sample=new Surface("preview",new Rectangle(18,40,Math.Max(1,preview.Width-36),106),false);
            };
            preview.Paint+=delegate(object sender,PaintEventArgs e){
                if(preview.Width<1 || preview.Height<1)return;
                var g=e.Graphics;
                g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using(var sky=new System.Drawing.Drawing2D.LinearGradientBrush(preview.ClientRectangle,
                    Color.FromArgb(61,88,102),Color.FromArgb(23,38,48),90f))g.FillRectangle(sky,preview.ClientRectangle);
                var frame=sample.Bounds;
                using(var window=new SolidBrush(Color.FromArgb(35,49,60)))g.FillRectangle(window,frame);
                g.DrawLine(Pens.LightSlateGray,frame.Left,frame.Top,frame.Right,frame.Top);
                model.GarlandTheme=draft.Theme; model.LampScale=draft.LampSize/100f;
                model.LightLevel=draft.Brightness/100f; model.TwinkleSpeed=draft.Twinkle/100f;
                if(draft.Garland)Painter.DrawGarland(g,sample,elapsed.Elapsed.TotalSeconds,model);
            };
            var motion=new Timer { Interval=32 };
            double lastTick=0,nextNudge=0;
            motion.Tick+=delegate {
                double now=elapsed.Elapsed.TotalSeconds;
                if(now>=nextNudge){
                    sample.NudgeGarland(22*draft.Sway/100f,0,0);
                    nextNudge=now+2.4;
                }
                sample.AnimateGarland((float)Math.Min(0.05,now-lastTick));
                lastTick=now;preview.Invalidate();
            };
            Action updateMotion=delegate {
                motion.Enabled=preview.Visible && draft.Garland;
                lastTick=elapsed.Elapsed.TotalSeconds;nextNudge=lastTick;
                preview.Invalidate();
            };
            preview.VisibleChanged+=delegate {updateMotion();};
            Disposed+=delegate {motion.Dispose();};
            p2.Controls.Add(preview);
			Slider(p2,"Отступ от верхнего края",0,16,draft.CordOffset,delegate(int v){draft.CordOffset=v;preview.Invalidate();}," пикс.");
			Slider(p2,"Провисание",0,100,draft.SagPercent,delegate(int v){draft.SagPercent=v;preview.Invalidate();});
			int intensity = draft.Intensity;
			Action<int> set = delegate(int v)
			{
				draft.Intensity = v;
			};
			Slider(p, "Интенсивность снегопада", 0, 200, intensity, set);
			Slider(seasons, "Видимость всего эффекта", 10, 100, draft.Opacity, delegate(int v)
			{
				draft.Opacity = v;
			});
			Toggle(p, "Накапливать снег на окнах", draft.Windows, delegate(bool b)
			{
				draft.Windows = b;
			});
			Toggle(p, "Накапливать снег внизу экрана", draft.Ground, delegate(bool b)
			{
				draft.Ground = b;
			});
			Toggle(p, "Реагировать на мышь", draft.Interactive, delegate(bool b)
			{
				draft.Interactive = b;
			});
			Toggle(p, "Мягкое оседание крутых сугробов", draft.Settle, delegate(bool b)
			{
				draft.Settle = b;
			});
			Toggle(p, "Постепенное таяние сугробов", draft.Melt, delegate(bool b)
			{
				draft.Melt = b;
			});
			Note(p, "Отключение накопления убирает сугробы с выбранных поверхностей. Снеговики остаются. При интенсивности 0 новые снежинки не появляются.");
			Toggle(p2, "Показывать гирлянду", draft.Garland, delegate(bool b)
			{
				draft.Garland = b; updateMotion();
			});
			var palette=Choice(p2, "Цветовая тема", new string[3] { "Разноцветная", "Тёплый белый", "Ледяная" }, draft.Theme, delegate(int v)
			{
				draft.Theme = v; preview.Invalidate();
			});
			var garlandHeader=new TableLayoutPanel {ColumnCount=2,RowCount=1,Height=46,Margin=Padding.Empty};
            var garlandTitle=p2.Controls[0];
            p2.Controls[p2.Controls.IndexOf(palette)-1].Dispose();
            garlandHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            garlandHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,180));
            garlandHeader.Controls.Add(garlandTitle,0,0);garlandTitle.Anchor=AnchorStyles.Left;
            garlandHeader.Controls.Add(palette,1,0);palette.Dock=DockStyle.Fill;
            palette.AccessibleName="Цветовая тема гирлянды";
            hints.SetToolTip(palette,palette.AccessibleName);
            p2.Controls.Add(garlandHeader);p2.Controls.SetChildIndex(garlandHeader,0);
            Slider(p2, "Размер лампочек", 60, 150, draft.LampSize, delegate(int v)
			{
				draft.LampSize = v; preview.Invalidate();
			});
			Slider(p2, "Яркость", 10, 100, draft.Brightness, delegate(int v)
			{
				draft.Brightness = v; preview.Invalidate();
			});
			var speedRow=new FlowLayoutPanel {AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,
                Dock=DockStyle.None,FlowDirection=FlowDirection.TopDown,WrapContents=false,Margin=Padding.Empty};
            if(draft.Twinkle>0)draft.LastTwinkle=draft.Twinkle;
            Toggle(p2,"Постоянный свет",draft.Twinkle==0,delegate(bool steady){
                speedRow.Enabled=!steady;
                draft.Twinkle=steady?0:draft.LastTwinkle;
                preview.Invalidate();
            });
            Slider(speedRow,"Скорость мерцания",1,200,draft.LastTwinkle,delegate(int v){
                draft.LastTwinkle=v; draft.Twinkle=v; preview.Invalidate();
            });
            speedRow.Enabled=draft.Twinkle!=0;
            p2.Controls.Add(speedRow);
            preview.SizeChanged+=delegate { speedRow.Controls[1].Width=Math.Max(1,preview.Width-6); };
            speedRow.Controls[1].Width=Math.Max(1,preview.Width-6);
            Slider(p2, "Сила раскачивания", 0, 200, draft.Sway, delegate(int v)
			{
				draft.Sway = v; Array.Clear(sample.CordSway,0,16); Array.Clear(sample.CordSwaySpeed,0,16); updateMotion();
			});
			Choice(flowLayoutPanel, "Плавность и нагрузка", new string[3] { "Сбалансированный · до 60 кадров/с", "Экономичный · до 30 кадров/с", "Плавный · до 120 кадров/с" }, draft.Performance, delegate(int v)
			{
				draft.Performance = v;
			});
			Toggle(flowLayoutPanel, "Экономить заряд при работе от батареи", draft.AutoEconomy, delegate(bool b)
			{
				draft.AutoEconomy = b;
			});
			// Бета 2.1: расписание активности снега
			var hourNames = new string[24];
			for (int h = 0; h < 24; h++) hourNames[h] = h.ToString("00") + ":00";
			Note(flowLayoutPanel, "Расписание активности снега");
			Toggle(flowLayoutPanel, "Показывать снег только в заданное время", draft.SchedEnabled, delegate(bool b)
			{
				draft.SchedEnabled = b;
			});
			Choice(flowLayoutPanel, "Снег начинается с", hourNames, draft.SchedStartHour, delegate(int v)
			{
				draft.SchedStartHour = v;
			});
			Choice(flowLayoutPanel, "Снег заканчивается в (совпадает с началом — весь день)", hourNames, draft.SchedEndHour, delegate(int v)
			{
				draft.SchedEndHour = v;
			});
			Toggle(flowLayoutPanel, "Только по выходным", draft.SchedWeekendsOnly, delegate(bool b)
			{
				draft.SchedWeekendsOnly = b;
			});
			Note(flowLayoutPanel, "Расписание работает по местному времени компьютера. Поддерживается переход через полночь (например, с 20:00 до 08:00). Когда расписание выключено, снег работает круглосуточно.");
			startup.Text = "Запускать при входе в Windows";
			startup.Checked = RunAtLogin.Enabled;
			flowLayoutPanel.Controls.Add(startup);
			Note(flowLayoutPanel, "Автозапуск использует файл из текущей папки. Если переместите приложение, выключите и снова включите эту настройку.\n\nВо время сна и блокировки анимация приостанавливается. Полноэкранные приложения скрывают эффект на своём мониторе. Реальная частота кадров зависит от нагрузки.");
			FlowLayoutPanel flowLayoutPanel2 = new FlowLayoutPanel
			{
				Dock = DockStyle.Bottom,
				Height = 55,
				FlowDirection = FlowDirection.RightToLeft,
				Padding = new Padding(8)
			};
			Button button = new RoundedButton
			{
				Text = "Применить", MinimumSize=new Size(108,32),
				AutoSize = true
			};
			Button button2 = new RoundedButton
			{
				Text = "Отмена",
				AutoSize = true
			};
			bool resolved=false;
            button.Click+=delegate {
                if(commit(draft,startup.Checked)){resolved=true;Close();}
            };
            button2.Click+=delegate {resolved=true;Close();};
            FormClosing+=delegate(object sender,FormClosingEventArgs e){
                if(resolved || e.CloseReason!=CloseReason.UserClosing || draft.Season==appliedSeason)return;
                var answer=MessageBox.Show(this,"Применить сезон «"+names[draft.Season]+"» и изменения настроек?",
                    "На рабочем столе действует сезон «"+names[appliedSeason]+"»",MessageBoxButtons.YesNoCancel,MessageBoxIcon.Question);
                e.Cancel=answer==DialogResult.Cancel || (answer==DialogResult.Yes && !commit(draft,startup.Checked));
            };
            flowLayoutPanel2.Controls.Add(button);
			flowLayoutPanel2.Controls.Add(button2); flowLayoutPanel2.Controls.Add(pending);
			base.Controls.Add(flowLayoutPanel2);
			workspace.BringToFront(); railPanel.BringToFront(); layoutRail(); refreshSeason();
            SelectPage((Button)sidebar.Controls[0]);
			base.AcceptButton = button; ApplyColors(this);
			base.CancelButton = button2;
		}

		private static readonly Font FontSeason=new Font("Segoe UI",20,FontStyle.Bold);
        private static float WindPosition(int width,float x){
            return Math.Max(0,Math.Min(1,(x-8)/Math.Max(1,width-16)));
        }
        private static PointF WindPoint(Size size,float position){
            float offset=2*position-1;
            return new PointF(8+position*(size.Width-16),10+size.Height*0.21f*offset*offset);
        }
        private Bitmap backdrop;
        private int backdropSeason=-1;
        private static void DrawLandscape(Graphics g,Size size,int season){
            Color[] sky={Color.FromArgb(51,89,112),Color.FromArgb(100,96,123),Color.FromArgb(39,77,90),Color.FromArgb(122,78,68)};
            Color[] horizon={Color.FromArgb(162,196,202),Color.FromArgb(231,187,181),Color.FromArgb(180,186,124),Color.FromArgb(231,172,115)};
            using(var wash=new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(Point.Empty,size),sky[season],horizon[season],90f))
                g.FillRectangle(wash,0,0,size.Width,size.Height);
            using(var sun=new SolidBrush(Color.FromArgb(160,255,231,182)))
                g.FillEllipse(sun,size.Width*0.74f,size.Height*0.15f,36,36);
            for(int layer=0;layer<3;layer++){
                var ridge=new PointF[35];
                for(int j=0;j<33;j++){
                    float u=j/32f;
                    float v=(float)(0.48+0.13*layer+0.09*Math.Sin(u*8+layer*2)+0.035*Math.Sin(u*16-layer));
                    ridge[j]=new PointF(u*size.Width,v*size.Height);
                }
                ridge[33]=new PointF(size.Width,size.Height);ridge[34]=new PointF(0,size.Height);
                using(var land=new SolidBrush(Color.FromArgb(115+layer*65,28,51,54)))g.FillPolygon(land,ridge);
            }
            var arc=new PointF[49];
            for(int j=0;j<arc.Length;j++)arc[j]=WindPoint(size,j/48f);
            using(var guide=new Pen(Color.FromArgb(150,Color.White),1.3f))g.DrawLines(guide,arc);
        }
        private void DrawSeason(Graphics g, Size size, int season, double t,float source,float[] origins,int[] cycles,Preferences settings)
        {
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            if(size.Width<=0 || size.Height<=0)return;
            if(backdrop==null || backdrop.Size!=size || backdropSeason!=season){
                if(backdrop!=null)backdrop.Dispose();
                backdrop=new Bitmap(size.Width,size.Height);
                using(var background=Graphics.FromImage(backdrop)){
                    background.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    DrawLandscape(background,size,season);
                }
                backdropSeason=season;
            }
            g.DrawImageUnscaled(backdrop,0,0);
            PointF marker=WindPoint(size,source);
            var arrow=g.Save();
            g.TranslateTransform(marker.X,marker.Y);
            g.RotateTransform((float)(Math.Atan2(size.Height/2f-marker.Y,size.Width/2f-marker.X)*180/Math.PI));
            g.FillPolygon(Brushes.White,new[]{new PointF(9,0),new PointF(-5,-5),new PointF(-2,0),new PointF(-5,5)});
            g.Restore(arrow);
            int count=Math.Max(0,Math.Min(76,(season==0?settings.Intensity:season==1?settings.PetalDensity:season==2?settings.FireflyDensity:settings.LeafIntensity)*38/100));
            using(var particle=new SolidBrush(Color.White)){ for(int i=0;i<count;i++){
                double phase=t+i*2.37;
                double travel=i*(size.Height+18)/(double)count+t*(season==0?42:32);
                int cycle=(int)(travel/(size.Height+18));
                if(cycle!=cycles[i]){
                    if(cycles[i]>=0)origins[i]=source;
                    cycles[i]=cycle;
                }
                float progress=(float)(travel/(size.Height+18)-cycle);
                var origin=WindPoint(size,origins[i]);
                float y=origin.Y+progress*(size.Height+9-origin.Y);
                float along=(y-origin.Y)/Math.Max(1,size.Height*0.5f-origin.Y);
                float x=origin.X+along*(size.Width*0.5f-origin.X)
                    +progress*((float)Math.Sin(phase*0.7)*22+(float)Math.Sin(i*5.7)*size.Width*0.18f);
                if(season==2){
                    y+=progress*14*(float)Math.Sin(phase*0.38);
                    float r=1.7f+(float)Math.Sin(phase)*0.8f;
                    g.FillEllipse(Brushes.Khaki,x-r,y-r,r*2,r*2);
                } else if(season==0){
                    particle.Color=Color.FromArgb(settings.Opacity*255/100,Color.WhiteSmoke); g.FillEllipse(particle,x,y,2+i%3,2+i%3);
                } else if(season==3){
                    AutumnLeaf.Draw(g,x,y,i*2.37,t,i%4,false,false,settings.Opacity*255/100);
                } else {
                    var state=g.Save();
                    g.TranslateTransform(x,y);
                    g.RotateTransform((float)(Math.Sin(phase)*65));
                    var brush=season==1 ? Brushes.LightPink : (i%2==0?Brushes.Peru:Brushes.Goldenrod);
                    particle.Color=Color.FromArgb(settings.Opacity*255/100,((SolidBrush)brush).Color); g.FillEllipse(particle,-4,-2,season==1?7:11,4);
                    g.Restore(state);
                }
            }
        }

        }
        private static FlowLayoutPanel SeasonControls(FlowLayoutPanel parent){
            var panel=new FlowLayoutPanel { AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,
                FlowDirection=FlowDirection.TopDown,WrapContents=false,Margin=Padding.Empty };
            parent.Controls.Add(panel);
            return panel;
        }
        private FlowLayoutPanel Page(string name)
        {
            var panel=new SettingsPage { Dock=DockStyle.Fill, Visible=false, AutoScroll=true,
                FlowDirection=FlowDirection.TopDown, WrapContents=false, Padding=new Padding(18,14,12,12) };
            // Clamp is reversible: remember each child's wanted width so controls that were
            // squeezed during handle creation (tiny ClientSize on hidden pages) are restored
            // once the page becomes visible. Fixes QA bug #1 (combo cut to 128px).
            var wantedWidth=new System.Collections.Generic.Dictionary<Control,int>();
            panel.Layout+=delegate {
                int width=panel.ClientSize.Width-panel.Padding.Horizontal-SystemInformation.VerticalScrollBarWidth-2;
                if(width<=0)return;
                foreach(Control child in panel.Controls){
                    int limit=Math.Max(1,width-child.Margin.Horizontal);
                    if(child is Label) child.MaximumSize=new Size(Math.Min(490,limit),0);
                    else if(name=="Гирлянда" && (child is PreviewPanel || child is TrackBar || child is TableLayoutPanel))child.Width=limit;
                    else{
                        int wanted;
                        if(!wantedWidth.TryGetValue(child,out wanted))wanted=wantedWidth[child]=Math.Max(1,child.Width);
                        else if(wanted<child.Width)wanted=wantedWidth[child]=child.Width;
                        child.Width=Math.Min(wanted,limit);
                    }
                }
            };
            var host=new Panel {Dock=DockStyle.Fill,Visible=false};
            pages.Controls.Add(host);host.Controls.Add(panel);panel.Visible=true;
            var scrollRail=new PageScrollRail(panel);
            host.Controls.Add(scrollRail);
            // Overlay the native gutter without reserving a second gutter in the page.
            scrollRail.Dock=DockStyle.None;
            host.SizeChanged+=delegate {
                scrollRail.SetBounds(host.ClientSize.Width-scrollRail.Width,0,scrollRail.Width,host.ClientSize.Height);
                scrollRail.Sync();
            };
            scrollRail.SetBounds(host.ClientSize.Width-scrollRail.Width,0,scrollRail.Width,host.ClientSize.Height);
            scrollRail.BringToFront();
            panel.Controls.Add(new Label { Text=name, AutoSize=true, Tag="pagetitle", ForeColor=accentHint(), Font=new Font(Font.FontFamily,17,FontStyle.Bold), Margin=new Padding(0,4,0,16) });
            var button=new RoundedButton { Text=name, Tag=panel, Width=134, Height=40,
                TextAlign=ContentAlignment.MiddleLeft, Padding=new Padding(8,0,0,0), Margin=new Padding(0,1,0,1) };
                        switch(name){
                case "Сезоны": button.Glyph="\uE8B9"; break;
                case "Снег": button.Glyph="Snowflake"; break;
                case "Гирлянда": button.Glyph="\uEA80"; break;
                case "Работа": button.Glyph="\uE713"; break;
                case "Экраны": button.Glyph="\uE7F4"; break;
                case "Листья": button.Glyph="\uE8BE"; break;
            }
            button.AccessibleName=name;
            hints.SetToolTip(button,name);
            button.Click+=delegate { SelectPage(button); };
            sidebar.Controls.Add(button);
            return panel;
        }

        // Season-aware accent used by page titles and ApplyColors.
        private Color accentHint()
        {
            return Theme.Current(draft.DarkLauncher,draft.Autumn).Accent;
        }

        private void SelectPage(Button button)
        {
            selected=button;
            Control target=null;
            foreach(Control page in pages.Controls){
                bool on=page==((Control)button.Tag).Parent;
                if(on)target=page;
                page.Visible=on;
            }
            StartPageAnim(target);
            ApplyColors(this);
        }

        private void StartPageAnim(Control host)
        {
            // Короткий сдвиг контента сверху вниз при появлении страницы — лёгкий «Fluent-style» переход.
            if(!(host is Panel p) || !Visible)
            {
                pageAnim.Stop(); animHost=null; return;
            }
            var cur=p.Padding;
            animFromTop=cur.Top+14;
            animToTop=cur.Top;
            host.Padding=new Padding(cur.Left,animFromTop,cur.Right,cur.Bottom);
            animStartMs=Environment.TickCount;
            pageAnim.Stop();
            pageAnim.Start();
        }

        private void ApplyColors(Control control)
        {
            if(control is PreviewPanel) return;
            bool dark=draft.DarkLauncher;
            bool nav=control==sidebar || control.Parent==sidebar || control.Parent==railPanel || (control.Parent!=null && control.Parent.Parent==railPanel) || control==railPanel || control==themeButton;
            if(control==themeButton){
                themeButton.Text=dark?"Светлая тема":"Тёмная тема";
                themeButton.Glyph=dark?"\uE706":"\uE708";
                hints.SetToolTip(themeButton,themeButton.Text);
            }
            bool active=control==selected || control==AcceptButton;
            Theme.Palette theme=Theme.Current(dark,draft.Autumn);
            Color background=theme.Background;
            Color rail=theme.Rail;
            Color ink=theme.Ink;
            Color accent=accentHint();
            control.BackColor=active?accent:nav?rail:background;
            control.ForeColor=active?theme.OnAccent:ink;
            var title=control as Label; if(title!=null && Equals(title.Tag,"pagetitle"))title.ForeColor=accent;
            var button=control as RoundedButton;
            if(button!=null){
                if(!active && button.Parent!=sidebar)
                    button.BackColor=theme.Control;
                if(button.Parent==sidebar){
                    button.BackColor=rail;button.ForeColor=ink;
                    button.NavAccent=accent;
                    button.NavInk=dark?accent:theme.NavInk;
                    button.CurrentPage=active;
                }
                button.Edge=active?accent:button.Parent==sidebar?rail:theme.Edge;
                if(button.Toolbar){button.BackColor=rail; button.Edge=rail;} button.Invalidate();
            }
            var scroll=control as PageScrollRail; if(scroll!=null){scroll.Accent=accent;scroll.Invalidate();}
            var slider=control as LauncherSlider;
            if(slider!=null){
                slider.Accent=accent;
                slider.Rail=theme.SliderRail;
                slider.Invalidate();
            }
            var toggle=control as SwitchToggle;
            if(toggle!=null){
                toggle.Accent=accent;
                toggle.RailColor=theme.SliderRail;
                toggle.Invalidate();
            }
            var choice=control as LauncherChoice;
            if(choice!=null){
                choice.Accent=accent;
                choice.AccentText=theme.OnAccent;
                choice.BackColor=theme.Control;
                choice.Edge=theme.Edge;
                choice.Invalidate();
            }
            foreach(Control child in control.Controls) ApplyColors(child);
        }

        private static void Note(FlowLayoutPanel p, string text)
		{
			p.Controls.Add(new Label
			{
				Text = text,
				AutoSize = true,
				MaximumSize = new Size(490, 0),
				Margin = new Padding(0, 12, 0, 10)
			});
		}

		private static void Toggle(FlowLayoutPanel p, string text, bool value, Action<bool> set)
		{
			CheckBox c = new SwitchToggle
			{
				Text = text,
				Checked = value,
				Margin = new Padding(0, 6, 0, 6)
			};
			c.CheckedChanged += delegate
			{
				set(c.Checked);
			};
			p.Controls.Add(c);
		}

		private static ComboBox Choice(FlowLayoutPanel p, string title, string[] items, int value, Action<int> set)
		{
			Note(p, title);
			ComboBox c = new LauncherChoice
			{
				Width = 470,
				DropDownStyle = ComboBoxStyle.DropDownList
			};
			c.Items.AddRange(items);
			// Ширина по самому длинному пункту, чтобы длинные подписи не обрезались (QA 2.1)
			int widest = 0;
			foreach (string s in items) {
				int m = TextRenderer.MeasureText(s, c.Font).Width;
				if (m > widest) widest = m;
			}
			c.Width = Math.Max(470, Math.Min(widest + 52, 680));
			c.SelectedIndex = value;
			c.SelectedIndexChanged += delegate
			{
				set(c.SelectedIndex);
			};
			p.Controls.Add(c); return c;
		}

		private static void Slider(FlowLayoutPanel p, string title, int min, int max, int value, Action<int> set, string unit = "%")
		{
			Label label = new Label
			{
				AutoSize = true,
				Text = title + ": " + value + unit,
				Margin = new Padding(0, 8, 0, 0)
			};
			p.Controls.Add(label);
			TrackBar slider = new LauncherSlider
			{
				Minimum = min,
				Maximum = max,
				Value = Math.Max(min, Math.Min(max, value)),
				Width = 480,
				Height = 38,
				TickStyle = TickStyle.None,
				AccessibleName = title, SmallChange = 1,
				LargeChange = 10
			};
			slider.ValueChanged += delegate
			{
				label.Text = title + ": " + slider.Value + unit;
				set(slider.Value);
			};
			p.Controls.Add(slider);
		}
	}
}



