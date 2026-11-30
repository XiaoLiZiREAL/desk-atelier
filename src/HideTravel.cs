using System;

namespace DeskMate
{
	internal struct HideTravel
	{
		internal readonly int Steps;

		internal readonly int StepMillis;

		internal int Walking
		{
			get
			{
				return Steps * StepMillis;
			}
		}

		internal int Entry
		{
			get
			{
				return 920 + Walking + 520;
			}
		}

		internal int Return
		{
			get
			{
				return Walking + 135;
			}
		}

		internal HideTravel(double distance, double width, bool nervous)
			: this(distance, width, nervous ? "hitori" : "kuroneko")
		{
		}

		internal HideTravel(double distance, double width, string role)
		{
			bool flag = role == "hitori";
			double num;
			switch (role)
			{
			default:
				num = (flag ? 0.23 : 0.28);
				break;
			case "kurisu":
				num = 0.28;
				break;
			case "mutsumi-stage":
				num = 0.28;
				break;
			case "rem":
				num = 0.24;
				break;
			case "mutsumi":
				num = 0.2;
				break;
			}
			double num2 = num;
			Steps = Math.Max(1, Math.Min(12, (int)Math.Round(Math.Abs(distance) / Math.Max(1.0, width * num2))));
			int stepMillis;
			switch (role)
			{
			default:
				stepMillis = (flag ? 300 : 410);
				break;
			case "mutsumi-stage":
				stepMillis = 385;
				break;
			case "mutsumi":
				stepMillis = 435;
				break;
			case "kurisu":
				stepMillis = 335;
				break;
			case "rem":
				stepMillis = 405;
				break;
			}
			StepMillis = stepMillis;
		}
	}
}
