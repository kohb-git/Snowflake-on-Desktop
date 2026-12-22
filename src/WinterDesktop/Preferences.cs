using System;
using System.IO;
using System.Reflection;

namespace WinterDesktop
{
	internal sealed class Preferences
	{
		internal int Snowfall = 1;
		internal int CordOffset = 3;
		internal int SagPercent = 100;
		internal System.Collections.Generic.Dictionary<string,int> Modes = new System.Collections.Generic.Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
		internal int Mode(string id) { int m; return Modes.TryGetValue(id,out m) ? m : 0; }
		internal bool SnowOn(string id) { int m=Mode(id); return m != 3 && m != 4; }
		internal bool LightsOn(string id) { int m=Mode(id); return m == 0 ? Garland : m == 1 || m == 3; }

		internal int Season, PetalDensity=100, FireflyDensity=100;
        internal bool SeasonAuto;

        /// <summary>Maps a calendar date to the meteorological season index (0 winter … 3 autumn), northern hemisphere.</summary>
        internal static int FromDate(DateTime date)
        {
            switch (date.Month)
            {
                case 12: case 1: case 2: return 0;
                case 3: case 4: case 5: return 1;
                case 6: case 7: case 8: return 2;
                default: return 3;
            }
        }
        internal bool Autumn { get {return Season==3;} set {Season=value?3:0;} }
        internal bool Warm { get { return Season==1 || Season==2; } }
        internal int LeafIntensity=100;
        internal bool LeafPiles=true;
        internal bool DarkLauncher;
        internal bool CompactRail;
		internal bool Interactive = true;

		internal bool Garland = true;

		internal int Intensity = -1;

		internal int WindPosition=50;
        internal int Opacity = 100;

		internal int Performance;

		internal int Theme;

		internal int LampSize = 100;

		internal int Brightness = 100;

		internal int Twinkle = 100;
        internal int LastTwinkle = 100;

		internal int Sway = 100;

		internal bool Ground = true;

		internal bool Windows = true;

		internal bool Melt;

		internal bool Settle = true;

		internal bool AutoEconomy = true;

		// Бета 2.1: расписание активности снега
		internal bool SchedEnabled;
		internal int SchedStartHour = 20;
		internal int SchedEndHour = 8;
		internal bool SchedWeekendsOnly;

		/// <summary>True, если текущее время попадает в окно активности снега. Без расписания — всегда true; поддерживает переход через полночь; start==end — весь день.</summary>
		internal bool SchedActiveNow()
		{
			if (!SchedEnabled) return true;
			DateTime now = DateTime.Now;
			if (SchedWeekendsOnly && now.DayOfWeek != DayOfWeek.Saturday && now.DayOfWeek != DayOfWeek.Sunday) return false;
			int start = SchedStartHour, end = SchedEndHour;
			if (start == end) return true;
			int hour = now.Hour;
			return start < end ? hour >= start && hour < end : hour >= start || hour < end;
		}

		internal static string FilePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "QuietSnow", "settings.txt");

		/// <summary>True, если система оформлена в тёмной теме (AppsUseLightTheme=0). На других ОС — false.</summary>
		internal static bool SystemPrefersDark()
		{
			try
			{
				using (Microsoft.Win32.RegistryKey key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
				{
					object value = key == null ? null : key.GetValue("AppsUseLightTheme");
					if (value is int)
						return ((int)value) == 0;
				}
			}
			catch { }
			return false;
		}

		internal static Preferences Load(string path)
		{
			// При самом первом запуске (файла настроек ещё нет) подстраиваем тему лаунчера под систему.
			bool firstRun = !File.Exists(path);
			Preferences preferences = new Preferences();
			try
			{
				string[] array = File.ReadAllLines(path);
				foreach (string text in array)
				{
					if (text.StartsWith("snowfall=") && int.TryParse(text.Substring(9), out var result) && result >= 0 && result <= 2)
					{
						preferences.Snowfall = result;
					}
					if (text == "interactive=false")
					{
						preferences.Interactive = false;
					}
					if (text == "garland=false")
					{
						preferences.Garland = false;
					}
					preferences.ReadExtra(text);
				}
			}
			catch (IOException)
			{
			}
			catch (UnauthorizedAccessException)
			{
			}
			if (preferences.Intensity < 0)
			{
				preferences.Intensity = ((preferences.Snowfall == 0) ? 50 : ((preferences.Snowfall == 2) ? 170 : 100));
			}
			if (firstRun && SystemPrefersDark())
			{
				preferences.DarkLauncher = true;
			}
			return preferences;
		}

		internal bool Save(string path)
		{
			string text = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
			try
			{
				Directory.CreateDirectory(Path.GetDirectoryName(path));
				File.WriteAllText(text, "snowfall=" + Snowfall + Environment.NewLine + "interactive=" + (Interactive ? "true" : "false") + Environment.NewLine + "garland=" + (Garland ? "true" : "false") + ExtraText());
				if (File.Exists(path))
				{
					File.Replace(text, path, null);
				}
				else
				{
					File.Move(text, path);
				}
				return true;
			}
			catch (IOException)
			{
				return false;
			}
			catch (UnauthorizedAccessException)
			{
				return false;
			}
			finally
			{
				try
				{
					if (File.Exists(text))
					{
						File.Delete(text);
					}
				}
				catch (IOException)
				{
				}
				catch (UnauthorizedAccessException)
				{
				}
			}
		}

		internal Preferences Copy()
		{
			var copy = (Preferences)MemberwiseClone();
			copy.Modes = new System.Collections.Generic.Dictionary<string,int>(Modes, Modes.Comparer);
			return copy;
		}

		internal void CopyFrom(Preferences other)
		{
			FieldInfo[] fields = typeof(Preferences).GetFields(BindingFlags.Instance | BindingFlags.NonPublic);
			foreach (FieldInfo fieldInfo in fields)
			{
				fieldInfo.SetValue(this, fieldInfo.GetValue(other));
			}
		}

		internal void ReadExtra(string line)
		{
			string[] array = line.Split('=');
			if (array.Length != 2)
			{
				return;
			}
			if (int.TryParse(array[1], out var result))
			{
				switch (array[0])
				{
				case "leafIntensity": LeafIntensity=Math.Max(0,Math.Min(200,result)); break;
                case "cordOffset": CordOffset = Math.Max(0, Math.Min(16,result)); break;
				case "sagPercent": SagPercent = Math.Max(0, Math.Min(100,result)); break;
				case "season": if(result>=0 && result<=3)Season=result; break;
                case "petals": PetalDensity=Math.Max(0,Math.Min(200,result)); break;
                case "fireflies": FireflyDensity=Math.Max(0,Math.Min(200,result)); break;
                case "windPosition": WindPosition=Math.Max(0,Math.Min(100,result)); break;
                case "intensity":
					if (result >= 0 && result <= 200)
					{
						Intensity = result;
					}
					break;
				case "opacity":
					if (result >= 10 && result <= 100)
					{
						Opacity = result;
					}
					break;
				case "performance":
					if (result >= 0 && result <= 2)
					{
						Performance = result;
					}
					break;
				case "theme":
					if (result >= 0 && result <= 2)
					{
						Theme = result;
					}
					break;
				case "lampSize":
					if (result >= 60 && result <= 150)
					{
						LampSize = result;
					}
					break;
				case "brightness":
					if (result >= 10 && result <= 100)
					{
						Brightness = result;
					}
					break;
				case "lastTwinkle": LastTwinkle=Math.Max(1,Math.Min(200,result)); break;
                case "twinkle":
					if (result >= 0 && result <= 200)
					{
						Twinkle = result;
					}
					break;
				case "sway":
					if (result >= 0 && result <= 200)
					{
						Sway = result;
					}
					break;
				case "schedStart": SchedStartHour=Math.Max(0,Math.Min(23,result)); break;
				case "schedEnd": SchedEndHour=Math.Max(0,Math.Min(23,result)); break;
				}
			}
			if (array[0].StartsWith("screen.") && int.TryParse(array[1],out result) && result >= 1 && result <= 4) Modes[array[0].Substring(7)] = result;
			if (bool.TryParse(array[1], out var result2))
			{
				switch (array[0])
				{
				case "compactRail": CompactRail=result2; break;
                case "darkLauncher": DarkLauncher=result2; break;
                case "leafPiles": LeafPiles=result2; break;
                case "autumn": if(result2)Season=3; break;
                case "seasonAuto": SeasonAuto=result2; break;
				case "ground":
					Ground = result2;
					break;
				case "windows":
					Windows = result2;
					break;
				case "melt":
					Melt = result2;
					break;
				case "settle":
					Settle = result2;
					break;
				case "autoEconomy":
					AutoEconomy = result2;
					break;
				case "schedEnabled": SchedEnabled=result2; break;
				case "schedWeekendsOnly": SchedWeekendsOnly=result2; break;
				}
			}
		}

		internal string ExtraText()
		{
			var extra = new System.Text.StringBuilder();
			foreach (var pair in Modes) extra.Append("\nscreen.").Append(pair.Key).Append("=").Append(pair.Value);
			return extra.ToString() + "\nwindPosition="+WindPosition + "\ncompactRail="+CompactRail + "\nleafIntensity="+LeafIntensity+"\nleafPiles="+LeafPiles + "\ndarkLauncher=" + DarkLauncher + "\nseason="+Season+"\npetals="+PetalDensity+"\nfireflies="+FireflyDensity + "\ncordOffset=" + CordOffset + "\nsagPercent=" + SagPercent + "\nintensity=" + Intensity + "\nopacity=" + Opacity + "\nperformance=" + Performance + "\ntheme=" + Theme + "\nlampSize=" + LampSize + "\nbrightness=" + Brightness + "\nlastTwinkle=" + LastTwinkle + "\ntwinkle=" + Twinkle + "\nsway=" + Sway + "\nground=" + Ground + "\nwindows=" + Windows + "\nmelt=" + Melt + "\nsettle=" + Settle + "\nautoEconomy=" + AutoEconomy + "\nseasonAuto=" + SeasonAuto + "\nschedEnabled=" + SchedEnabled + "\nschedStart=" + SchedStartHour + "\nschedEnd=" + SchedEndHour + "\nschedWeekendsOnly=" + SchedWeekendsOnly;
		}
	}
}

