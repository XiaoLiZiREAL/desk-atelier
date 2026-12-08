using System;

namespace DeskMate
{
	internal static class WindowHideMotion
	{
		private struct Peek
		{
			internal readonly int At;

			internal readonly int In;

			internal readonly int Wait;

			internal readonly int Out;

			internal readonly int Lean;

			internal readonly int Look;

			internal readonly int Retreat;

			internal readonly int Shift;

			internal readonly double Edge;

			internal readonly bool Click;

			internal Peek(int at, int ins, int wait, int outs, double edge, int lean, int look, int retreat, int shift, bool click = false)
			{
				At = at;
				In = ins;
				Wait = wait;
				Out = outs;
				Edge = edge;
				Lean = lean;
				Look = look;
				Retreat = retreat;
				Shift = shift;
				Click = click;
			}
		}

		internal const int Anticipation = 920;

		internal const int SearchDuration = 15300;

		internal const int RevealDuration = 1255;

		internal static readonly int[] Notice = new int[4] { 220, 220, 300, 180 };

		internal static readonly int[] Reveal = new int[7] { 150, 135, 140, 170, 195, 245, 220 };

		private static readonly int[] KuronekoReveal = new int[7] { 225, 335, 355, 375, 345, 305, 260 };

		private static readonly int[] ChitogeReveal = new[]{190,170,220,240,315,315,255};
        private static readonly Peek[] ChitogePeeks={new Peek(1550,450,600,375,.43,26,27,29,700),new Peek(4540,530,1550,550,.67,30,31,34,850),new Peek(8500,550,2050,420,1,31,32,34,900,true)};
        internal static double BeachPeekRaise(double progress,int spriteHeight)
        {
            double p=Math.Max(0,Math.Min(1,(progress-.50)*2));
            return Ease(p)*spriteHeight*.032;
        }

        static readonly Peek[] SchoolUmaruPeeks={new Peek(1480,560,630,470,.39,26,27,29,500),new Peek(4260,480,1530,510,.70,30,31,29,600),new Peek(8200,510,1980,450,1,31,32,34,500,true)};
        static readonly Peek[] HomeUmaruPeeks={new Peek(970,270,420,280,.57,26,27,29,370),new Peek(3160,340,980,340,.83,30,31,34,650),new Peek(6350,360,2550,380,1,31,32,34,410,true)};
        private static readonly Peek[] BeachPeeks={
            new Peek(1200,510,520,410,.64,25,26,28,600),
            new Peek(3720,530,1170,550,.83,27,28,29,780),
            new Peek(7250,610,2050,495,1,30,31,34,900,true)};
		private static readonly int[] RemReveal = new int[7] { 140, 200, 260, 280, 390, 340, 240 };

		private static readonly int[] KurisuReveal = new int[7] { 220, 165, 160, 190, 365, 280, 355 };

		private static readonly int[] MutsumiReveal = new int[7] { 480, 280, 355, 275, 340, 290, 280 };

		private static readonly int[] StageReveal = new int[7] { 410, 240, 275, 330, 310, 330, 290 };

		private static readonly Peek[] RemPeeks = new Peek[2]
		{
			new Peek(1150, 670, 450, 415, 0.3, 26, 26, 29, 700),
			new Peek(4930, 1100, 3120, 580, 0.97, 31, 32, 34, 1400, true)
		};

		private static readonly Peek[] KurisuPeeks = new Peek[3]
		{
			new Peek(1650, 400, 235, 260, 0.3, 26, 26, 28, 800),
			new Peek(3420, 490, 660, 325, 0.72, 30, 27, 28, 900),
			new Peek(7160, 510, 2280, 430, 1.0, 31, 32, 34, 1410, true)
		};

		private static readonly Peek[] MutsumiPeeks = new Peek[2]
		{
			new Peek(2410, 1000, 580, 870, 0.28, 26, 26, 29, 900),
			new Peek(8320, 1280, 2720, 1010, 0.94, 31, 32, 35, 1810, true)
		};

		private static readonly Peek[] StagePeeks = new Peek[3]
		{
			new Peek(1600, 680, 300, 490, 0.32, 26, 26, 29, 600),
			new Peek(5320, 760, 560, 530, 0.68, 30, 27, 28, 700),
			new Peek(9030, 795, 2760, 650, 0.99, 31, 32, 34, 1670, true)
		};

		private static readonly int[] SlowPeeks = new int[3] { 1900, 5050, 8950 };

		private static readonly int[] QuickPeeks = new int[3] { 1600, 4250, 7870 };

		internal static int RevealHold(bool found, bool hitori)
		{
			if (!found || hitori)
			{
				return 1255;
			}
			return 2200;
		}

		internal static int RevealSlide(bool found, bool hitori)
		{
			if (!found)
			{
				return 810;
			}
			if (!hitori)
			{
				return 810;
			}
			return 690;
		}

		internal static bool Role(string id)
		{
            if(UmaruPack.IsArt(id))return true;
			switch (ChitogeWardrobe.RoleOf(id))
			{
			default:
				return id == "mutsumi-stage";
			case "kuroneko":
			case "hitori":
			case "rem":
			case "kurisu":
			case "chitoge":
			case "mutsumi":
				return true;
			}
		}

		internal static bool Roster(string role)
		{
			if (!UmaruPack.IsArt(role) && Role(role) && role != "kuroneko")
			{
				return role != "hitori";
			}
			return false;
		}

		internal static int RosterIndex(int page, int tile)
		{
			if (page != 0)
			{
				return 12 * (page + 1) + tile;
			}
			if (tile >= 4)
			{
				if (tile >= 11)
				{
					return 16;
				}
				return 13 + tile;
			}
			return tile;
		}

		private static int[] RevealFor(string id)
		{
			switch (ChitogeWardrobe.RoleOf(id))
			{
			case UmaruPack.OutsideArt: return new[]{215,190,265,320,260,220,245};
            case UmaruPack.HomeArt: return new[]{100,130,160,190,195,170,140};
            case "chitoge": return ChitogeReveal;
			case "rem":
				return RemReveal;
			case "kurisu":
				return KurisuReveal;
			case "mutsumi":
				return MutsumiReveal;
			case "mutsumi-stage":
				return StageReveal;
			case "hitori":
				return Reveal;
			default:
				return KuronekoReveal;
			}
		}

		internal static int RevealHold(bool found, string role)
		{
			if (!found)
			{
				return 1255;
			}
			int num = 0;
			int[] array = RevealFor(role);
			foreach (int num2 in array)
			{
				num += num2;
			}
			return num + (Roster(role) ? 185 : 0);
		}

		internal static int RevealSlide(bool found, string role)
		{
			if (!found)
			{
				return 810;
			}
			switch (ChitogeWardrobe.RoleOf(role))
			{
			case "hitori":
				return 690;
			case "rem":
				return 765;
			case "kurisu":
				return 560;
			case "mutsumi":
				return 1270;
			case "mutsumi-stage":
				return 1010;
			default:
				return 810;
			}
		}

		internal static string FoundLine(string role)
		{
			switch (ChitogeWardrobe.RoleOf(role))
			{
			case "kuroneko":
				return "哼，本来就是故意让你发现的。";
			case "hitori":
				return "诶、被找到了……";
			case "chitoge": return "什、什么嘛，你还挺会找的。";
			case "rem":
				return "原来你还在这儿呀。";
			case "kurisu":
				return "刚才那轮不算。";
			default:
				return null;
			}
		}

		internal static double Clamp(double x)
		{
			return Math.Max(0.0, Math.Min(1.0, x));
		}

		internal static double Ease(double x)
		{
			x = Clamp(x);
			return x * x * (3.0 - 2.0 * x);
		}

		internal static double Between(double a, double b, double v)
		{
			return a + (b - a) * v;
		}

		internal static int Frame(long elapsed, int offset, int[] holds)
		{
			if (elapsed < 0)
			{
				return offset;
			}
			for (int i = 0; i < holds.Length; i++)
			{
				if (elapsed < holds[i])
				{
					return offset + i;
				}
				elapsed -= holds[i];
			}
			return offset + holds.Length - 1;
		}

		private static int WalkPhase(double u)
		{
			if (!(u < 0.19))
			{
				if (!(u < 0.47))
				{
					if (!(u < 0.74))
					{
						return 3;
					}
					return 2;
				}
				return 1;
			}
			return 0;
		}

		private static double Stride(double u)
		{
			if (u < 0.19)
			{
				return 0.075 * Ease(u / 0.19);
			}
			if (u < 0.47)
			{
				return 0.075 + 0.495 * Ease((u - 0.19) / 0.28);
			}
			if (u < 0.74)
			{
				return 0.57 + 0.32 * Ease((u - 0.47) / 0.27);
			}
			return 0.89 + 0.11 * Ease((u - 0.74) / 0.26);
		}

		internal static HideBeat Walk(long elapsed, HideTravel travel)
		{
			if (elapsed < 0)
			{
				return new HideBeat(36, 0.0);
			}
			if (elapsed >= travel.Walking)
			{
				return new HideBeat(45, 1.0);
			}
			int num = (int)elapsed / travel.StepMillis;
			double num2 = (double)(elapsed % travel.StepMillis) / (double)travel.StepMillis;
			int num3 = WalkPhase(num2);
			int f = 36 + num % 2 * 4 + num3;
			if (num == travel.Steps - 1 && num2 >= 0.74)
			{
				f = 44;
			}
			return new HideBeat(f, ((double)num + Stride(num2)) / (double)travel.Steps);
		}

		internal static HideBeat Approach(long elapsed, HideTravel travel)
		{
			if (elapsed < 920)
			{
				return new HideBeat(Frame(elapsed, 0, Notice), 0.0);
			}
			long num = elapsed - 920;
			if (num < travel.Walking)
			{
				return Walk(num, travel);
			}
			long num2 = num - travel.Walking;
			return new HideBeat((num2 < 100) ? 45 : ((num2 < 250) ? 46 : 47), 1.0);
		}

		internal static HideBeat Search(long elapsed, bool hitori)
		{
			return Search(elapsed, hitori ? "hitori" : "kuroneko");
		}

		private static HideBeat RosterSearch(long elapsed, Peek[] cues)
		{
			for (int num = cues.Length - 1; num >= 0; num--)
			{
				Peek peek = cues[num];
				long num2 = elapsed - peek.At;
				if (num2 >= 0)
				{
					if (num2 < peek.In)
					{
						return new HideBeat((num2 >= peek.In / 4) ? peek.Lean : ((num == 0) ? 25 : 30), peek.Edge * Ease((double)num2 / (double)peek.In));
					}
					num2 -= peek.In;
					if (num2 < peek.Wait)
					{
						return new HideBeat((peek.Click && num2 >= peek.Shift) ? 33 : peek.Look, peek.Edge, peek.Click);
					}
					num2 -= peek.Wait;
					if (num2 < peek.Out)
					{
						return new HideBeat((num2 < peek.Out / 2) ? peek.Retreat : 29, peek.Edge * (1.0 - Ease((double)num2 / (double)peek.Out)));
					}
					return new HideBeat((num == cues.Length - 1) ? 35 : 24, 0.0);
				}
			}
			return new HideBeat(24, 0.0);
		}

		internal static HideBeat Search(long elapsed, string role)
		{
			bool flag = role == "hitori";
			switch (ChitogeWardrobe.RoleOf(role))
			{
			case UmaruPack.OutsideArt: return RosterSearch(elapsed,SchoolUmaruPeeks);
            case UmaruPack.HomeArt: return RosterSearch(elapsed,HomeUmaruPeeks);
            case "chitoge": return RosterSearch(elapsed,ChitogeWardrobe.IsBeach(role)?BeachPeeks:ChitogePeeks);
			case "rem":
				return RosterSearch(elapsed, RemPeeks);
			case "kurisu":
				return RosterSearch(elapsed, KurisuPeeks);
			case "mutsumi":
				return RosterSearch(elapsed, MutsumiPeeks);
			case "mutsumi-stage":
				return RosterSearch(elapsed, StagePeeks);
			default:
			{
				int[] array = (flag ? QuickPeeks : SlowPeeks);
				for (int num = array.Length - 1; num >= 0; num--)
				{
					long num2 = elapsed - array[num];
					if (num2 >= 0)
					{
						double num3;
						switch (num)
						{
						default:
							num3 = 1.0;
							break;
						case 1:
							num3 = (Roster(role) ? 0.66 : 0.88);
							break;
						case 0:
							num3 = (Roster(role) ? 0.27 : (flag ? 0.59 : 0.54));
							break;
						}
						double num4 = num3;
						int num5;
						switch (num)
						{
						default:
							num5 = 31;
							break;
						case 1:
							num5 = 27;
							break;
						case 0:
							num5 = 26;
							break;
						}
						int num6 = num5;
						int num7;
						switch (num)
						{
						default:
							num7 = 32;
							break;
						case 1:
							num7 = 27;
							break;
						case 0:
							num7 = 26;
							break;
						}
						int num8 = num7;
						int num9 = ((!flag) ? ((num == 2) ? 930 : 650) : ((num == 2) ? 730 : 490));
						int num10;
						switch (num)
						{
						default:
							num10 = (flag ? 1730 : 2260);
							break;
						case 1:
							num10 = (flag ? 470 : 730);
							break;
						case 0:
							num10 = (flag ? 270 : 410);
							break;
						}
						int num11 = num10;
						int num12 = (flag ? 390 : 560);
						if (num2 < num9)
						{
							double num13 = (double)num2 / (double)num9;
							return new HideBeat((!(num13 < 0.25)) ? num6 : ((num == 0) ? 25 : 30), num4 * Ease(num13));
						}
						num2 -= num9;
						if (num2 < num11)
						{
							return new HideBeat((num == 2 && num2 > 350) ? 33 : num8, num4, num == 2);
						}
						num2 -= num11;
						if (num2 < num12)
						{
							double num14 = (double)num2 / (double)num12;
							return new HideBeat((!(num14 < 0.55)) ? 29 : ((num == 2) ? 34 : 28), num4 * (1.0 - Ease(num14)));
						}
						return new HideBeat((num == 2) ? 35 : 24, 0.0);
					}
				}
				return new HideBeat(24, 0.0);
			}
			}
		}

		internal static HideBeat Exit(long elapsed, bool found, bool hitori = true)
		{
			return Exit(elapsed, found, hitori ? "hitori" : "kuroneko");
		}

		internal static HideBeat Exit(long elapsed, bool found, string role)
		{
			if (found)
			{
				if (Roster(role) && elapsed >= RevealHold(true, role) - 185)
				{
					return new HideBeat(16, 1.0);
				}
				return new HideBeat(Frame(elapsed, 17, RevealFor(role)), Ease((double)elapsed / (double)RevealSlide(found, role)));
			}
			return new HideBeat((elapsed < 130) ? 35 : ((elapsed < 280) ? 30 : ((elapsed < 480) ? 31 : ((elapsed < 680) ? 19 : ((elapsed < 860) ? 21 : ((elapsed < 1070) ? 22 : 23))))), Ease((double)elapsed / 810.0));
		}

		internal static bool Fit(int x, int y, int width, int height, PerchRect work)
		{
			if (x >= work.Left + 3 && y >= work.Top + 3 && (long)x + (long)width <= work.Right - 3)
			{
				return (long)y + (long)height <= work.Bottom - 3;
			}
			return false;
		}

		internal static double ClipX(double edge, double left, double dpi, double width)
		{
			return Math.Max(0.0, Math.Min(width, (edge - left) / Math.Max(0.1, dpi)));
		}
	}
}
