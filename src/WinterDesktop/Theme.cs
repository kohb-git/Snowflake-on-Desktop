using System.Drawing;

namespace WinterDesktop
{
	// Единый источник цветов лаунчера 2.0 ("лёд" вместо шалфейно-зелёного).
	// Светлая тема: холодный ледяной сине-серый для зимы/весны/лета и тёплый
	// кремовый для осени; тёмная тема: глубокий слейт-синий. Все UI-цвета
	// берутся отсюда, чтобы палитра оставалась согласованной.
	internal static class Theme
	{
		internal sealed class Palette
		{
			internal readonly Color Background; // фон страницы
			internal readonly Color Rail;       // боковая панель / rail
			internal readonly Color Ink;        // основной текст
			internal readonly Color Accent;     // акцент (активные элементы, заголовки)
			internal readonly Color OnAccent;   // текст поверх акцента
			internal readonly Color Control;    // фон неактивных кнопок/полей
			internal readonly Color Edge;       // рамки и разделители кнопок
			internal readonly Color SliderRail; // «рельс» слайдеров и переключателей
			internal readonly Color NavInk;     // текст hover-пунктов бокового меню
			internal readonly Color Muted;       // приглушённые подписи (статистика)
			internal readonly Color Separator;   // тонкие линии под wordmark

			internal Palette(Color background, Color rail, Color ink, Color accent,
				Color onAccent, Color control, Color edge, Color sliderRail,
				Color navInk, Color muted, Color separator)
			{
				Background = background; Rail = rail; Ink = ink; Accent = accent;
				OnAccent = onAccent; Control = control; Edge = edge;
				SliderRail = sliderRail; NavInk = navInk; Muted = muted; Separator = separator;
			}
		}

		// Светлая «лёд»: очень светлый холодный фон, глубокий стальной синий акцент.
		private static readonly Palette IceLight = new Palette(
			background: Color.FromArgb(234, 241, 247), // #EAF1F7 — ледяной белый
			rail:       Color.FromArgb(216, 228, 240), // #D8E4F0
			ink:        Color.FromArgb(30, 45, 60),    // глубокий слейт
			accent:     Color.FromArgb(37, 99, 158),   // #25639E — стальное ледяное синее
			onAccent:   Color.White,
			control:    Color.FromArgb(243, 247, 251),
			edge:       Color.FromArgb(160, 180, 200),
			sliderRail: Color.FromArgb(166, 186, 205),
			navInk:     Color.FromArgb(27, 74, 120),
			muted:      Color.FromArgb(96, 118, 140),
			separator:  Color.FromArgb(178, 196, 213));

		// Светлая «осень»: тёплый кремовый фон, акцент остаётся оранжевым.
		private static readonly Palette WarmLight = new Palette(
			background: Color.FromArgb(245, 237, 226), // #F5EDE2 — кремовый
			rail:       Color.FromArgb(231, 218, 201), // #E7DAC9
			ink:        Color.FromArgb(58, 42, 30),    // тёплый тёмно-коричневый
			accent:     Color.FromArgb(163, 82, 42),   // #A3522A — терракота
			onAccent:   Color.White,
			control:    Color.FromArgb(250, 244, 235),
			edge:       Color.FromArgb(206, 187, 165),
			sliderRail: Color.FromArgb(211, 191, 168),
			navInk:     Color.FromArgb(112, 58, 30),
			muted:      Color.FromArgb(140, 116, 94),
			separator:  Color.FromArgb(219, 202, 181));

		// Тёмная «ночь»: слейт-синий (без зелёного оттенка).
		private static readonly Palette SlateDark = new Palette(
			background: Color.FromArgb(27, 34, 46),     // #1B222E
			rail:       Color.FromArgb(20, 26, 36),     // #141A24
			ink:        Color.FromArgb(228, 235, 244),
			accent:     Color.FromArgb(139, 190, 235), // #8BBEEB — светлое ледяное синее
			onAccent:   Color.FromArgb(16, 24, 36),
			control:    Color.FromArgb(41, 51, 67),      // #293343
			edge:       Color.FromArgb(78, 92, 113),
			sliderRail: Color.FromArgb(84, 98, 118),
			navInk:     Color.FromArgb(139, 190, 235),
			muted:      Color.FromArgb(134, 152, 176),
			separator:  Color.FromArgb(56, 70, 90));

		internal static Palette Light(bool autumn)
		{
			return autumn ? WarmLight : IceLight;
		}

		internal static Palette Dark()
		{
			return SlateDark;
		}

		internal static Palette Current(bool dark, bool autumn)
		{
			return dark ? SlateDark : Light(autumn);
		}
	}
}