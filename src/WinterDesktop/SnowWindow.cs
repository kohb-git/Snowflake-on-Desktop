using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Security;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace WinterDesktop
{
	public sealed partial class SnowWindow : Form
	{
		private const int Transparent = 32;

		private const int ToolWindow = 128;

		private const int NoActivate = 134217728;

		private const int Layered = 524288;

		public readonly World world = new World(5721);

		private readonly Preferences preferences = Preferences.Load(Preferences.FilePath);

		private ToolStripMenuItem pauseItem;

		private ToolStripMenuItem exitItem;

		private Icon appIcon;

		private Native.WinEventProc locationCallback;

		public IntPtr locationHook;


		private System.Threading.Timer frameTimer;

		private int framePending;

		private volatile bool closing;

		public readonly Stopwatch clock = Stopwatch.StartNew();

		private readonly NotifyIcon tray = new NotifyIcon();

		private readonly uint processId = (uint)Process.GetCurrentProcess().Id;

		private LayerCanvas canvas;

		private readonly GarlandWindow garlandWindow = new GarlandWindow();
		public Rectangle desktop;

		private string screenLayout;

		private bool paused;

		private bool clockPeriod;

		private bool mousePassThrough = true;

		private double last;

		private PointF previous;

		internal int PresentedFrames;


		internal double RenderMilliseconds;

		/// <summary>Пауза по двойному щелчку в трее (для окна статистики).</summary>
		internal bool IsPaused { get { return paused; } }

		/// <summary>Полная приостановка, когда все экраны перекрыты окнами (для окна статистики).</summary>
		internal bool IsSuspended { get { return Suspended; } }

		private OptionsWindow options;

		private StatsForm statsWindow;

		// Авто-троттлинг: сглаживаем цену кадра и душим FPS, когда рендер стабильно тяжёлый.
		private double renderEma = -1.0;
		private int throttleLastFrames;
		private double throttleLastMs;
		private bool throttlePrimed;
		private long emaHighSince;
		private long emaLowSince;
		private bool throttled;

		private bool sessionLocked;

		private bool sleeping;

		private bool sessionRegistered;

		private int frameInterval = 16;

		private double lastPresent = -1.0;

		private int lastRenderedLayout = -1;

		private bool lastInactive;

		private readonly uint taskbarCreated = Native.RegisterWindowMessage("TaskbarCreated");

		public readonly Dictionary<IntPtr, Rectangle> frameInsets = new Dictionary<IntPtr, Rectangle>();

		public readonly Dictionary<IntPtr, Rectangle> lastNativeRects = new Dictionary<IntPtr, Rectangle>();

		private readonly Dictionary<uint, string> inputProcesses = new Dictionary<uint, string>();

		private bool Suspended
		{
			get
			{
				if (!sessionLocked)
				{
					return sleeping;
				}
				return true;
			}
		}

		private bool AllCovered
		{
			get
			{
				if (world.Screens.Count == 0)
				{
					return false;
				}
				foreach (ScreenArea screen in world.Screens)
				{
					bool flag = false;
					foreach (Rectangle fullScreenCover in world.FullScreenCovers)
					{
						if (fullScreenCover.Contains(screen.SnowArea))
						{
							flag = true;
							break;
						}
					}
					if (!flag)
					{
						return false;
					}
				}
				return true;
			}
		}

		protected override bool ShowWithoutActivation => true;

		protected override CreateParams CreateParams
		{
			get
			{
				CreateParams createParams = base.CreateParams;
				createParams.ExStyle |= 134742176;
				return createParams;
			}
		}

		private static readonly string[] SeasonNames={"Зима","Весна","Лето","Осень"};
        private static readonly string[] EventNames={"Машина в снегу","Вихрь лепестков","Танец светлячков","Уборка листьев"};
        private ToolStripMenuItem seasonMenu, eventItem;
        private DateTime calendarDay = DateTime.MinValue;

        private void ResolveCalendarSeason(){
            if (closing) return;
            calendarDay = DateTime.Today;
            int season = Preferences.FromDate(calendarDay);
            if (season == preferences.Season) return;
            preferences.Season = season;
            ApplyPreferences();
            Render();
        }

        private void UpdateTrayLabels(){
            string season=SeasonNames[preferences.Season]+(preferences.SeasonAuto?" · авто":"");
            seasonMenu.Text=season;
            eventItem.Text="Показать событие · "+EventNames[preferences.Season];
            pauseItem.Text=pauseUntil.HasValue ? "Продолжить сейчас (пауза до "+pauseUntil.Value.ToLocalTime().ToShortTimeString()+")"
                : paused ? "Продолжить анимацию" : "Приостановить анимацию";
            pauseItem.Checked=paused;
            tray.Text="Snowlit · "+season+(paused?" · пауза":"");
        }

        private void ApplyPreferences()
		{
			UpdateTrayLabels();
            world.Display = preferences;
            world.Warm.SetSeason(preferences.Season);
			world.GarlandEnabled = preferences.Garland;
			world.SetIntensity(preferences.Intensity);
			world.SetAccumulation(preferences.Ground, preferences.Windows);
			world.MeltSnow = preferences.Melt;
			world.NaturalSnow = preferences.Settle;
			world.GarlandTheme = preferences.Theme;
			world.LampScale = (float)preferences.LampSize / 100f;
			world.LightLevel = (float)preferences.Brightness / 100f;
			world.TwinkleSpeed = (float)preferences.Twinkle / 100f;
			world.SwayStrength = (float)preferences.Sway / 100f;
			if (preferences.Sway == 0)
			{
				foreach (Surface surface in world.Surfaces)
				{
					surface.GarlandSwing = (surface.GarlandVelocity = 0f);
					Array.Clear(surface.CordSway, 0, 16);
					Array.Clear(surface.CordSwaySpeed, 0, 16);
					Array.Clear(surface.CordSpeed, 0, 16);
				}
			}
			world.Release();
			base.Capture = false;
		}

		private void ShowScreenStatus()
		{
			RefreshWindows();
			var report=new StringBuilder("Snowlit 2.0 · Диагностика экранов");
			report.AppendLine().AppendLine();
			int n=0;
			foreach (var screen in world.Screens) {
				var bounds=screen.Bounds; bounds.Offset(desktop.Location);
				var work=screen.SnowArea; work.Offset(desktop.Location);
				report.AppendLine("Экран " + ++n + " · " + screen.Id);
				report.AppendLine("Границы: " + bounds + ". Рабочая область эффекта: " + work);
				report.AppendLine("Масштаб: " + (screen.Dpi>0 ? Math.Round(screen.Dpi*100.0/96)+"%" : "не определён"));
				bool enabled=preferences.SnowOn(screen.Id);
                int density=preferences.Autumn?preferences.LeafIntensity:preferences.Season==1?preferences.PetalDensity:
                    preferences.Season==2?preferences.FireflyDensity:preferences.Intensity;
                report.AppendLine("Сезон: "+SeasonNames[preferences.Season]+(preferences.SeasonAuto?" (авто)":"")+". Интенсивность: "+(enabled?density+"%":"выключено"));
                if(preferences.Season==0)report.AppendLine("Гирлянда: "+(preferences.LightsOn(screen.Id)?"включена":"выключена"));
                if(paused || Suspended || world.FullScreenCovers.Exists(r=>r.Contains(screen.SnowArea)))
                    report.AppendLine(paused?"Анимация приостановлена.":Suspended?"Сеанс заблокирован или компьютер спит.":
                        "Активное полноэкранное окно скрывает эффекты.");
                report.AppendLine();
			}
			DisplayTools.Report(report.ToString());
		}

		internal void OpenOptions()
		{
			if (options != null && !options.IsDisposed)
			{
				options.Activate();
				return;
			}
			options = new OptionsWindow(preferences, delegate(Preferences next, bool startup)
			{
				Preferences preferences = this.preferences.Copy();
				if (!next.Save(Preferences.FilePath))
				{
					MessageBox.Show(options, "Не удалось сохранить настройки.", "snowlit");
					return false;
				}
				try
				{
					if (startup || RunAtLogin.Enabled)
					{
						RunAtLogin.Set(startup);
					}
				}
				catch (Exception ex)
				{
					if (!(ex is IOException) && !(ex is UnauthorizedAccessException) && !(ex is SecurityException))
					{
						throw;
					}
					preferences.Save(Preferences.FilePath);
					MessageBox.Show(options, "Не удалось изменить автозапуск: " + ex.Message, "snowlit");
					return false;
				}
				this.preferences.CopyFrom(next);
				ApplyPreferences();
				Render();
				return true;
			}, ShowScreenStatus, delegate {
                if(!SetupScreens(true))return false; RefreshWindows(); Render(); return true;
            });
			options.Show();
		}

		public SnowWindow()
		{
			Text = "snowlit";
			base.FormBorderStyle = FormBorderStyle.None;
			base.ShowInTaskbar = false;
			base.StartPosition = FormStartPosition.Manual;
			base.TopMost = true;
			base.AutoScaleMode = AutoScaleMode.None;
			ContextMenuStrip contextMenuStrip = new ContextMenuStrip();
			pauseItem = new ToolStripMenuItem("Приостановить анимацию", null, delegate { TogglePause(); });
			contextMenuStrip.Items.Add(pauseItem);
			contextMenuStrip.Items.Add("Настройки и сезоны…", null, delegate
			{
				BeginInvoke((Action)delegate { if (!closing) OpenOptions(); });
			});
			var snow = seasonMenu = new ToolStripMenuItem();
			contextMenuStrip.Items.Add(snow);
			var presetsMenu = new ToolStripMenuItem("Пресеты");
			string[] presetNames = { "Минимализм", "Новый год", "Осень", "Снежная буря" };
			for (int i = 0; i < presetNames.Length; i++)
			{
				int id = i;
				presetsMenu.DropDownItems.Add(presetNames[i], null, delegate { ApplyPreset(id); });
			}
			contextMenuStrip.Items.Add(presetsMenu);
			snow.DropDownItems.Add("Пауза на 30 минут", null, delegate { PauseFor(30); });
			snow.DropDownItems.Add("Пауза на 2 часа", null, delegate { PauseFor(120); });
			snow.DropDownItems.Add(new ToolStripSeparator());
			var demo = eventItem = new ToolStripMenuItem();
			Func<Snowplow, bool> available = v => (preferences.Warm ? world.Warm.Available(v.Screen) : preferences.Autumn ? preferences.LeafPiles && world.Autumn.CanStart(v.Screen) : !v.Active) && preferences.SnowOn(v.Screen.Id) &&
				!world.FullScreenCovers.Exists(r => r.Contains(v.Screen.SnowArea));
			snow.DropDownOpening += delegate { demo.Enabled = !paused && !Suspended && world.Plows.Exists(available.Invoke); };
			demo.Click += delegate {
				Point at = Cursor.Position;
				at.Offset(-desktop.Left,-desktop.Top);
				var vehicle = world.Plows.Find(v => v.Screen.Bounds.Contains(at) && available(v)) ?? world.Plows.Find(available.Invoke);
				if (!paused && !Suspended && vehicle != null) { if(preferences.Warm)world.Warm.Start(vehicle.Screen); else if(preferences.Autumn)world.Autumn.Demonstrate(vehicle.Screen); else vehicle.Demonstrate(); Render(); }
			};
			snow.DropDownItems.Add(demo);
            var santa=new ToolStripMenuItem("Показать событие: Санта с подарками");
            snow.DropDownItems.Add(santa);
            snow.DropDownOpening+=delegate {
                santa.Visible=preferences.Season==0;
                santa.Enabled=santa.Visible && !paused && !Suspended && !world.Santa.Busy &&
                    world.Screens.Exists(s=>world.Santa.Available(world,s));
            };
            santa.Click+=delegate {
                Point at=Cursor.Position;
                at.Offset(-desktop.Left,-desktop.Top);
                if(preferences.Season!=0 || paused || Suspended)return;
                var target=world.Screens.Find(s=>s.Bounds.Contains(at) && world.Santa.Available(world,s))
                    ?? world.Screens.Find(s=>world.Santa.Available(world,s));
                world.Santa.Start(target);
                Render();
            };
			snow.DropDownItems.Add("Сбросить сцену", null, delegate
			{
				world.Clear();
				Render();
			});
			contextMenuStrip.Items.Add(new ToolStripSeparator());
			var statsItem = new ToolStripMenuItem("Статистика…", null, delegate { OpenStats(); });
			statsItem.DropDownOpening += delegate { statsItem.Checked = statsWindow != null && !statsWindow.IsDisposed; };
			contextMenuStrip.Items.Add(statsItem);
			var help = new ToolStripMenuItem("Справка и обновления");
			contextMenuStrip.Items.Add(help);
			help.DropDownItems.Add("Проверить обновления…", null, delegate
			{
				UpdateCheck.OpenLatest(this);
			});
			help.DropDownItems.Add("Примечания к стабильным выпускам", null, delegate
			{
				string url = "https://github.com/kohb-git/Snowflake-on-Desktop/releases";
				try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
				catch (Win32Exception) { MessageBox.Show(url, "snowlit"); }
			});
			help.DropDownItems.Add("Сообщить о баге…", null, delegate
			{
				// Бета 2.1: быстрый bug report на GitHub с предзаполненной шапкой (версия, ОС, сезон)
				string body = "### Что произошло?\n\n(опишите проблему)\n\n### Как повторить\n\n1. \n\n---\nSnowlit 2.0.2-beta · Windows " + Native.OsVersionString() + " · сезон: " + SeasonNames[preferences.Season];
				string url = "https://github.com/kohb-git/Snowflake-on-Desktop/issues/new?body=" + Uri.EscapeDataString(body);
				try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
				catch (Win32Exception) { MessageBox.Show(url, "snowlit"); }
			});
			help.DropDownItems.Add("Краткая справка", null, delegate
			{
				MessageBox.Show("Запуск: достаточно одного EXE. Установка и интернет не нужны.\n\nПравый щелчок по значку Snowlit в трее — меню.\nДвойной щелчок — пауза; Ctrl+Shift+Q — выход, если сочетание свободно.\n\nВ разделе «Сезоны» выберите зиму, весну, лето или осень и нажмите «Применить». Событие можно запустить из меню текущего сезона в трее. Эффекты на отдельных мониторах настраиваются в разделе «Экраны». Активное полноэкранное окно скрывает эффект на своём мониторе.\n\nДля обновления завершите старую версию через трей. Если включён автозапуск, нажмите «Применить» в настройках новой версии.\nНастройки сохраняются в %LOCALAPPDATA%\\QuietSnow. Перед удалением отключите автозапуск.", "snowlit · Справка", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
			});
			help.DropDownItems.Add("О приложении", null, delegate
			{
				MessageBox.Show("Snowlit 2.0 · бета\nЧетыре сезона на рабочем столе.\n\nДвойной щелчок по значку — пауза.\nCtrl+Shift+Q — выход.\nНастройки сохраняются кнопкой «Применить».\nРаботает без интернета и установки.", "snowlit", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
			});
			exitItem = new ToolStripMenuItem("Выход · Ctrl+Shift+Q", null, delegate
			{
				Close();
			});
			contextMenuStrip.Items.Add(exitItem);
			appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
			tray.Icon = appIcon;
			
			contextMenuStrip.Opening+=delegate {UpdateTrayLabels();};
            tray.ContextMenuStrip = contextMenuStrip;
			tray.DoubleClick += delegate
			{
				TogglePause();
			};
			tray.Visible = true;
			ApplyPreferences();
			base.MouseDown += Press;
			base.MouseMove += Drag;
			base.MouseUp += Release;
			base.MouseCaptureChanged += delegate
			{
				if (!base.Capture)
				{
					world.Release();
				}
			};
			SetupScreens();
		}

		private void SavePreferences()
		{
			if (!preferences.Save(Preferences.FilePath))
			{
				tray.ShowBalloonTip(4000, "snowlit", "Не удалось сохранить настройки. Они действуют до выхода.", ToolTipIcon.Warning);
			}
		}

		private DateTime? pauseUntil;
		private bool lastSchedOff;

		// Бета 2.1: встроенные пресеты оформления
		private void ApplyPreset(int id)
		{
			var p = preferences;
			string name;
			switch (id)
			{
				case 0: // Минимализм
					name = "Минимализм";
					p.Snowfall = 0; p.Intensity = 50; p.Garland = false; p.Performance = 1; p.Sway = 60; p.Twinkle = 100;
					break;
				case 1: // Новый год
					name = "Новый год";
					p.Snowfall = 1; p.Season = 0; p.Garland = true; p.Intensity = 130; p.Twinkle = 150; p.LampSize = 110; p.Brightness = 100;
					break;
				case 2: // Осень
					name = "Осень";
					p.Snowfall = 1; p.Season = 3; p.LeafPiles = true; p.LeafIntensity = 120; p.Garland = false; p.Intensity = 60;
					break;
				case 3: // Снежная буря
					name = "Снежная буря";
					p.Snowfall = 2; p.Intensity = 200; p.Sway = 180; p.WindPosition = 15; p.Garland = true; p.Twinkle = 120;
					break;
				default:
					return;
			}
			SavePreferences();
			ApplyPreferences();
			Render();
			Log.Info("пресет применён: " + name);
			tray.ShowBalloonTip(2500, "snowlit", "Пресет «" + name + "» применён", ToolTipIcon.Info);
		}

		private void PauseFor(int minutes)
		{
			if (!paused) TogglePause();
			pauseUntil=DateTime.UtcNow.AddMinutes(minutes);
			UpdateTrayLabels();
			Render();
		}
		private void TogglePause()
		{
			pauseUntil=null;
			lastInactive=false;
			paused = !paused;
			world.MotionEffectsEnabled = !paused && !Suspended;
			world.Release();
			base.Capture = false;
			UpdateTrayLabels();
			UpdateMouseAccess();
		}

		protected override void OnShown(EventArgs e)
		{
			base.OnShown(e);
			sessionRegistered = Native.WTSRegisterSessionNotification(base.Handle, 0);
			if (!Native.RegisterHotKey(base.Handle, 2, 16390u, 81u))
			{
				exitItem.Text = "Выход";
				exitItem.ToolTipText = "Ctrl+Shift+Q занято другим приложением.";
			}
			bool moveQueued = false;
			locationCallback = delegate(IntPtr hook, uint evt, IntPtr window, int obj, int child, uint thread, uint time)
			{
				if (!closing && !Suspended && !paused && obj == 0 && child == 0 && lastNativeRects.ContainsKey(window))
				{
					garlandWindow.Follow(this, window);
					WindowTracking.Mark(window);
					if (!moveQueued)
					{
						moveQueued = true;
						BeginInvoke((Action)delegate
						{
							moveQueued = false;
							if (!closing && !Suspended && !paused) WindowTracking.MoveRefresh(this);
						});
					}
				}
			};
			locationHook = Native.SetWinEventHook(32779u, 32779u, IntPtr.Zero, locationCallback, 0u, 0u, 2u);
			RefreshWindows();
			Render();
			Native.HonorTimerResolution();
			clockPeriod = Native.timeBeginPeriod(1u) == 0;
			last = clock.Elapsed.TotalSeconds;
			frameTimer = new System.Threading.Timer(delegate
			{
				if (closing || Interlocked.Exchange(ref framePending, 1) != 0)
				{
					return;
				}
				try
				{
					BeginInvoke((Action)delegate
					{
						try
						{
							if (!closing)
							{
								Frame();
							}
						}
						finally
						{
							Interlocked.Exchange(ref framePending, 0);
						}
					});
				}
				catch (InvalidOperationException)
				{
					Interlocked.Exchange(ref framePending, 0);
				}
			}, null, 0, 16);
		}

		private bool SetupScreens(bool force=false)
		{
			var list = MonitorLayout.Read();
			if (list.Count == 0) return false;
			Rectangle virtualScreen = MonitorLayout.Normalize(list);
			string text = virtualScreen.ToString();
			foreach (var screen in list) text += "|" + screen.Id + screen.Bounds + screen.Work + "/" + screen.Dpi;
			if (force || text != screenLayout || canvas == null)
			{
				LayerCanvas layerCanvas = new LayerCanvas(virtualScreen.Width, virtualScreen.Height);
				desktop = virtualScreen;
				base.Bounds = desktop;
				if (canvas != null)
				{
					canvas.Dispose();
				}
				canvas = layerCanvas;
				if (screenLayout != null)
				{
					world.Clear();
					world.Surfaces.Clear();
					world.Release();
					base.Capture = false;
					frameInsets.Clear();
					lastNativeRects.Clear();
				}
				screenLayout = text;
				world.SetScreens(list);
			}
            return true;
		}

		protected override void WndProc(ref Message m)
		{
			if (m.Msg == 786 && m.WParam.ToInt32() == 2)
			{
				Close();
				return;
			}
			if (taskbarCreated != 0 && m.Msg == taskbarCreated && !closing)
			{
				tray.Visible = false;
				tray.Visible = true;
			}
			if (m.Msg == 689)
			{
				if (m.WParam.ToInt32() == 7)
				{
					sessionLocked = true;
				}
				if (m.WParam.ToInt32() == 8)
				{
					sessionLocked = false;
				}
				last = clock.Elapsed.TotalSeconds;
				world.Release();
				base.Capture = false;
			}
			if (m.Msg == 536)
			{
				if (m.WParam.ToInt32() == 4)
				{
					sleeping = true;
					world.Release();
					base.Capture = false;
				}
				if (m.WParam.ToInt32() == 7 || m.WParam.ToInt32() == 18)
				{
					sleeping = false;
				}
				last = clock.Elapsed.TotalSeconds;
			}
			if (m.Msg == 33)
			{
				m.Result = new IntPtr(3);
				return;
			}
			if ((m.Msg == 126 || m.Msg == 736 || m.Msg == 26) && base.IsHandleCreated && !base.IsDisposed && !closing)
			{
				BeginInvoke((Action)delegate
				{
					if (!base.IsDisposed && !closing)
					{
						SetupScreens();
						RefreshWindows();
						Render();
					}
				});
			}
			base.WndProc(ref m);
		}

		private void UpdateMouseAccess()
		{
			Point position = Cursor.Position;
			position.Offset(-desktop.Left, -desktop.Top);
			if (base.Capture)
			{
				foreach (Rectangle fullScreenCover in world.FullScreenCovers)
				{
					if (fullScreenCover.Contains(position))
					{
						world.Release();
						base.Capture = false;
						break;
					}
				}
			}
			world.Pointer = position;
			world.PointerPresent = !paused && !Suspended && preferences.Interactive && world.InSnowArea(position);
			bool flag = preferences.Season!=0 || paused || Suspended || !preferences.Interactive || (!base.Capture && (!world.Screens.Exists(s=>s.SnowArea.Contains(position) && preferences.SnowOn(s.Id)) || !world.HitTest(position)));
			if (flag != mousePassThrough)
			{
				
				int windowLong = Native.GetWindowLong(base.Handle, -20);
				if (windowLong == 0) return; // This overlay always has nonzero extended styles.
				int requested = flag ? windowLong | Transparent : windowLong & ~Transparent;
				if (windowLong != requested && Native.SetWindowLong(base.Handle,-20,requested) == 0) return;
				mousePassThrough = flag;
				Native.SetWindowPos(base.Handle, new IntPtr(-1), 0, 0, 0, 0, 51u);
				Cursor = (flag ? Cursors.Default : Cursors.Hand);
			}
		}

		/// <summary>
		/// Если рендер кадра стабильно дороже ~24 мс в течение 5 секунд — поднимает интервал кадров
		/// до ~30+ мс, чтобы дать машине выдохнуть; при устойчивом облегчении (&lt;12 мс в течение 15 с) снимает ограничение.
		/// </summary>
		private int Throttle(int interval)
		{
			int frames = PresentedFrames;
			double ms = RenderMilliseconds;
			if (throttlePrimed)
			{
				int dFrames = frames - throttleLastFrames;
				if (dFrames > 0)
				{
					double avg = (ms - throttleLastMs) / dFrames;
					renderEma = renderEma < 0.0 ? avg : renderEma * 0.9 + avg * 0.1;
					int now = Environment.TickCount;
					if (renderEma > 24.0)
					{
						if (emaHighSince == 0) emaHighSince = now;
						else if (!throttled && interval < 33 && now - emaHighSince >= 5000)
						{
							throttled = true;
							emaLowSince = 0;
							Log.Info(string.Format("авто-троттлинг: рендер тяжёлый (EMA={0:F1} мс/кадр) — ограничиваю FPS до ~30", renderEma));
							return Math.Max(interval, 34);
						}
					}
					else
					{
						emaHighSince = 0;
					}
					if (throttled)
					{
						if (renderEma < 12.0)
						{
							if (emaLowSince == 0) emaLowSince = now;
							else if (now - emaLowSince >= 15000)
							{
								throttled = false;
								emaLowSince = 0;
								Log.Info(string.Format("авто-троттлинг: нагрузка упала (EMA={0:F1} мс/кадр) — ограничение снято", renderEma));
							}
						}
						else
						{
							emaLowSince = 0;
						}
					}
				}
			}
			throttlePrimed = true;
			throttleLastFrames = frames;
			throttleLastMs = ms;
			return interval;
		}

		private void OpenStats()
		{
			if (statsWindow != null && !statsWindow.IsDisposed)
			{
				statsWindow.Activate();
				return;
			}
			var form = new StatsForm(this);
			form.FormClosed += delegate { statsWindow = null; };
			statsWindow = form;
			Log.Info("открыто окно статистики");
			form.Show(this);
		}

		private void Frame()
		{
			if (pauseUntil.HasValue && DateTime.UtcNow >= pauseUntil.Value) TogglePause();
			bool schedOff = !preferences.SchedActiveNow();
			if (schedOff != lastSchedOff)
			{
				lastSchedOff = schedOff;
				Log.Info(schedOff ? "расписание: вне окна активности — снег остановлен" : "расписание: началось окно активности");
				if (schedOff) world.Clear();
				UpdateTrayLabels();
				Render();
			}
			// Бета 2.1: позиция курсора для реакции гирлянды
			{
				Point mouse = Cursor.Position;
				world.CursorPos = new PointF(mouse.X - desktop.Left, mouse.Y - desktop.Top);
			}
			if (preferences.SeasonAuto && DateTime.Today != calendarDay) BeginInvoke((Action)ResolveCalendarSeason);
			double totalSeconds = clock.Elapsed.TotalSeconds;
			double num = Math.Min(1.0 / 30.0, totalSeconds - last);
			last = totalSeconds;
			bool onBattery = SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline;
			int num2 = Throttle(FramePolicy.Interval(preferences.Performance, onBattery, preferences.AutoEconomy, Suspended, AllCovered, paused));
			if (frameInterval != num2)
			{
				frameInterval = num2;
				if (frameTimer != null)
				{
					frameTimer.Change(num2, num2);
				}
				if (num2 >= 33 && clockPeriod)
				{
					Native.timeEndPeriod(1u);
					clockPeriod = false;
				}
				else if (num2 < 33 && !clockPeriod)
				{
					clockPeriod = Native.timeBeginPeriod(1u) == 0;
				}
			}
			world.MotionEffectsEnabled = !paused && !Suspended && !schedOff;
			if (Suspended)
			{
				UpdateMouseAccess();
				return;
			}
			var foreground = Native.GetForegroundWindow();
			if (lastNativeRects.ContainsKey(foreground))
			{
				WindowTracking.Mark(foreground);
			}
			WindowTracking.FrameRefresh(this);
			UpdateMouseAccess();
			if (!paused && !schedOff && !AllCovered && num > 0.0)
			{
				int num3 = Math.Max(1, (int)Math.Ceiling(num * 120.0));
				float dt = (float)(num / (double)num3);
				for (int i = 0; i < num3; i++)
				{
					world.Step(dt);
				}
			}
			bool flag = paused || AllCovered || schedOff;
			if (!flag || !lastInactive || lastRenderedLayout != world.LayoutVersion)
			{
				Render();
			}
			lastInactive = flag;
		}

		public void Render()
		{
			if (!closing && canvas != null && base.IsHandleCreated)
			{
				if (pauseUntil.HasValue) {
					garlandWindow.FinishFrame(null);
					canvas.Present(Handle,desktop,0);
					return;
				}
				long timestamp = Stopwatch.GetTimestamp();
				var separate = garlandWindow.Prepare(this, (byte)(preferences.Opacity * 255 / 100));
				Painter.Draw(canvas.Graphics, world, separate);
				canvas.Present(base.Handle, desktop, (byte)(preferences.Opacity * 255 / 100));
				garlandWindow.FinishFrame(separate);
				lastPresent = clock.Elapsed.TotalSeconds;
				lastRenderedLayout = world.LayoutVersion;
				PresentedFrames++;
				RenderMilliseconds += (double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency;
			}
		}

		private void Press(object sender, MouseEventArgs e)
		{
			if (preferences.Season==0 && !paused && !Suspended && preferences.Interactive && e.Button == MouseButtons.Left && world.HitTest(e.Location))
			{
				world.Pick(e.Location);
				previous = e.Location;
				base.Capture = true;
				Render();
			}
		}

		private void Drag(object sender, MouseEventArgs e)
		{
			if (world.Held != null)
			{
				float num = (float)e.X - previous.X;
				float num2 = (float)e.Y - previous.Y;
				float num3 = (float)Math.Sqrt(num * num + num2 * num2);
				int num4 = Math.Max(1, (int)Math.Ceiling(num3 / 4f));
				for (int i = 1; i <= num4; i++)
				{
					world.Drag(new PointF(previous.X + num * (float)i / (float)num4, previous.Y + num2 * (float)i / (float)num4), num3 / (float)num4);
				}
				previous = e.Location;
				Render();
			}
		}

		private void Release(object sender, MouseEventArgs e)
		{
			world.Release();
			base.Capture = false;
			Render();
		}

		protected override void OnPaintBackground(PaintEventArgs e)
		{
		}

		protected override void OnPaint(PaintEventArgs e)
		{
		}

		protected override void OnFormClosed(FormClosedEventArgs e)
		{
			closing = true;
			// Бета 2.1: запись штатного выхода — QA может отличить его от нештатного завершения (taskkill/краш)
			Log.Info("штатный выход приложения");
			garlandWindow.Dispose();
			if (options != null)
			{
				options.Close();
			}
			if (sessionRegistered)
			{
				Native.WTSUnRegisterSessionNotification(base.Handle);
			}
			if (locationHook != IntPtr.Zero)
			{
				Native.UnhookWinEvent(locationHook);
			}
			if (frameTimer != null)
			{
				frameTimer.Dispose();
			}
			Native.UnregisterHotKey(base.Handle, 2);
			if (clockPeriod)
			{
				Native.timeEndPeriod(1u);
			}
			tray.Visible = false;
			if (tray.ContextMenuStrip != null)
			{
				tray.ContextMenuStrip.Dispose();
			}
			tray.Dispose();
			if (appIcon != null)
			{
				appIcon.Dispose();
			}
			if (canvas != null)
			{
				canvas.Dispose();
			}
			base.OnFormClosed(e);
		}
	}
}













